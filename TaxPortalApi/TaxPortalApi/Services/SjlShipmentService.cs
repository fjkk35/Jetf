using System.Globalization;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Service.Data;
using Service.EnumTax;
using Service.Extensions;
using Service.Services.ShipmentInboundCommon;
using TaxPortalApi.Infrastructure.Exceptions;
using TaxPortalApi.Models.SjlShipment;
using TaxPortalApi.Services.Interfaces;

namespace TaxPortalApi.Services;

/// <summary>
/// 捷利收退貨通知與貨件回倉處理服務。
/// 更新條件與金額規則比照 JetfWeb 的 ShipmentInboundProcessService.UpdateProcessType，但不受客服編輯鎖定限制。
/// </summary>
public sealed class SjlShipmentService(
    JetfDbContext jetfDbContext,
    TimeProvider timeProvider) : ISjlShipmentService
{
    /// <summary>
    /// 寫入處理人員與編輯紀錄的帳號，用來辨識由捷利 API 更新的資料。
    /// </summary>
    private const string EditUser = "SJL_API";

    private const string ShipmentNotFoundMessage = "找不到入庫資料";

    private const string DuplicateReturnNoticeMessage = "資料重複，此退貨物流貨號已通知過";

    /// <summary>
    /// 同一貨件有其他捷利更新正在進行時的等待上限。
    /// </summary>
    private static readonly TimeSpan ShipmentLockTimeout = TimeSpan.FromSeconds(10);

    /// <summary>
    /// 開放捷利更新的空運客戶代號，對應客戶主檔 SYS_CUST 的 OLD_CODE。
    /// </summary>
    private static readonly HashSet<string> AirCustCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "00002", // 上海捷利
        "00019", // 廣東捷利
        "00064", // 菜鳥(捷利海轉空)
        "00017"  // 韓國捷利
    };

    /// <summary>
    /// 開放捷利更新的海運客戶代號，對應客戶主檔 SYS_CUST 的 CUST_CODE。
    /// </summary>
    private static readonly HashSet<string> SeaCustCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "CN00027", // 上海捷利
        "CN00032", // 廣東捷利
        "CN00060", // 捷利
        "CN00063"  // 捷利菜鳥
    };

    /// <summary>
    /// 新增新竹物流收退貨通知。
    /// </summary>
    /// <param name="request">收退貨資料。</param>
    /// <exception cref="ApiException">退貨物流貨號已通知過。</exception>
    public async Task CreateReturnNoticeAsync(SjlReturnNoticeRequest request)
    {
        var returnTrackingNo = request.ReturnTrackingNo.Trim();
        if (await jetfDbContext.SjlReturnNotices.AnyAsync(item => item.ReturnTrackingNo == returnTrackingNo))
        {
            throw new ApiException(StatusCodes.Status409Conflict, DuplicateReturnNoticeMessage);
        }

        jetfDbContext.SjlReturnNotices.Add(new SjlReturnNoticeEntity
        {
            DispatchUnit = request.DispatchUnit.Trim(),
            OriginalTrackingNo = request.OriginalTrackingNo.Trim(),
            ReturnerName = request.ReturnerName.Trim(),
            ReturnerPhone = request.ReturnerPhone.Trim(),
            ReturnerAddr = request.ReturnerAddr.Trim(),
            ReceiverName = request.ReceiverName.Trim(),
            ReceiverPhone = request.ReceiverPhone.Trim(),
            ReceiverAddr = request.ReceiverAddr.Trim(),
            BillingCustCode = request.BillingCustCode.Trim(),
            BillingStation = request.BillingStation.Trim(),
            ReturnerStationNo = request.ReturnerStationNo.Trim(),
            ReturnTrackingNo = returnTrackingNo,
            PickupDate = request.PickupDate,
            Pieces = request.Pieces,
            CreatedTime = timeProvider.GetLocalNow().DateTime
        });

        try
        {
            await jetfDbContext.SaveChangesAsync();
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // 同時送出相同貨號時，由資料表的唯一限制擋下。
            throw new ApiException(StatusCodes.Status409Conflict, DuplicateReturnNoticeMessage);
        }
    }

    /// <summary>
    /// 將貨件回倉資料的處理方式更新為開新單號重出（新竹物流）。
    /// </summary>
    /// <param name="request">單號與重出資料。</param>
    /// <returns>更新後的倉租費。</returns>
    public Task<SjlProcessResponse> ReissueAsync(SjlReissueRequest request)
    {
        var freightPayerNo = (ShipmentInboundFreightPayerNo)request.FreightPayerNo!.Value;

        return UpdateProcessAsync(request.TrackingNo, request.Remark, shipment =>
        {
            shipment.ProcessType = ShipmentInboundProcessType.NewTrackingNo;
            shipment.ProcessTransNo = (byte)ShipmentInboundProcessTransNo.Hct;
            shipment.ProcessImporter = request.ReceiverName.Trim();
            shipment.ProcessImporterPhone = request.ReceiverPhone.Trim();
            shipment.ProcessImporterAddr = request.ReceiverAddr.Trim();
            shipment.FreightPayerNo = (byte)freightPayerNo;
            shipment.FreightFee = freightPayerNo == ShipmentInboundFreightPayerNo.Consignee
                ? ShipmentInboundFeePolicy.ConsigneeFreightFee
                : 0;
            shipment.Tax = request.Tax!.Value;
            shipment.Ccfee = request.Ccfee!.Value;
            shipment.Cod = request.Cod!.Value;
        });
    }

    /// <summary>
    /// 將貨件回倉資料的處理方式更新為銷毀，並清除重出資料。
    /// </summary>
    /// <param name="request">單號與備註。</param>
    /// <returns>更新後的倉租費。</returns>
    public Task<SjlProcessResponse> DestroyAsync(SjlDestroyRequest request)
    {
        return UpdateProcessAsync(request.TrackingNo, request.Remark, shipment =>
        {
            shipment.ProcessType = ShipmentInboundProcessType.Destroy;
            shipment.ProcessTransNo = null;
            shipment.ProcessImporter = null;
            shipment.ProcessImporterPhone = null;
            shipment.ProcessImporterAddr = null;
            shipment.FreightPayerNo = null;
            shipment.FreightFee = 0;
        });
    }

    /// <summary>
    /// 鎖定並檢查貨件後套用處理方式，重算手續費與倉租費並記錄有異動的欄位。
    /// </summary>
    /// <param name="trackingNo">單號。</param>
    /// <param name="remark">備註，null 表示保留原值。</param>
    /// <param name="applyProcess">套用處理方式專屬欄位。</param>
    /// <returns>更新後的倉租費。</returns>
    private async Task<SjlProcessResponse> UpdateProcessAsync(string trackingNo, string? remark, Action<ShipmentInboundEntity> applyProcess)
    {
        await using var transaction = await jetfDbContext.Database.BeginTransactionAsync();
        var now = timeProvider.GetLocalNow().DateTime;
        var shipment = await GetUpdatableShipmentAsync(trackingNo.Trim());
        var oldValues = GetHistoryValues(shipment);

        applyProcess(shipment);

        // 兩種處理方式都不使用門市與自提欄位，金額沒有值時存 0，和畫面儲存時相同。
        shipment.StoreCode = null;
        shipment.StoreName = null;
        shipment.CarNo = null;
        shipment.PickupTime = null;
        shipment.Tax ??= 0;
        shipment.Ccfee ??= 0;
        shipment.Cod ??= 0;
        shipment.Fee = ShipmentInboundFeePolicy.CalculateProcessFee(
            shipment.CustCode, shipment.ProcessType, shipment.ProcessTransNo, shipment.FreightPayerNo,
            shipment.FreightFee, shipment.Tax, shipment.Ccfee);
        var storageFee = ShipmentInboundFeePolicy.CalculateStorageFee(shipment.InboundDate, shipment.Size, now);
        shipment.StorageFee = storageFee ?? 0;
        if (remark is not null)
        {
            shipment.Remark = string.IsNullOrWhiteSpace(remark) ? null : remark.Trim();
        }

        shipment.ProcessTime = now;
        shipment.ProcessOpe = EditUser;

        foreach (var (oldValue, newValue) in oldValues.Zip(GetHistoryValues(shipment)))
        {
            if (oldValue.Value == newValue.Value)
            {
                continue;
            }

            jetfDbContext.ShipmentInboundEditHistories.Add(new ShipmentInboundEditHistoryEntity
            {
                ShipmentInboundId = shipment.Id,
                FieldName = newValue.FieldName,
                OldValue = oldValue.Value,
                NewValue = newValue.Value,
                EditTime = now,
                EditUser = EditUser
            });
        }

        try
        {
            await jetfDbContext.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            // 檢查後到儲存前被 JetfWeb 出庫或刪除。
            var outboundDate = await jetfDbContext.ShipmentInbounds
                .Where(item => item.Id == shipment.Id)
                .Select(item => item.OutboundDate)
                .FirstOrDefaultAsync();
            throw outboundDate.HasValue
                ? CreateOutboundException(outboundDate.Value)
                : new ApiException(StatusCodes.Status404NotFound, ShipmentNotFoundMessage);
        }
        catch (DbUpdateException exception) when (exception.InnerException is SqlException { Number: 2628 or 8152 })
        {
            throw new ApiException(StatusCodes.Status400BadRequest, "欄位內容超過長度上限");
        }

        await transaction.CommitAsync();
        return new SjlProcessResponse { StorageFee = storageFee };
    }

    /// <summary>
    /// 依單號取得可更新的捷利貨件，並以應用程式鎖讓同一貨件的捷利更新依序執行。
    /// 應用程式鎖不影響 JetfWeb；客服正在編輯時仍可更新，編輯鎖定保留給客服，不在這裡清除。
    /// </summary>
    /// <param name="trackingNo">單號。</param>
    /// <returns>取得鎖之後讀取的貨件資料。</returns>
    /// <exception cref="ApiException">查無資料、已出庫、有多筆未出庫資料或等待鎖逾時。</exception>
    private async Task<ShipmentInboundEntity> GetUpdatableShipmentAsync(string trackingNo)
    {
        // 非捷利的貨件和尚未入庫一律回覆找不到，不透露其他客戶的貨件是否存在。
        // 同單號出庫後可能再次入庫，優先取未出庫的資料。
        var candidates = (await jetfDbContext.ShipmentInbounds
                .AsNoTracking()
                .Where(item => item.TrackingNo == trackingNo)
                .Select(item => new { item.Id, item.DataType, item.CustCode, item.OutboundDate })
                .ToListAsync())
            .Where(item => IsSjlCustomer(item.DataType, item.CustCode))
            .OrderBy(item => item.OutboundDate.HasValue)
            .ThenByDescending(item => item.OutboundDate)
            .ToList();
        if (candidates.Count == 0)
        {
            throw new ApiException(StatusCodes.Status404NotFound, ShipmentNotFoundMessage);
        }

        if (candidates.Count(item => !item.OutboundDate.HasValue) > 1)
        {
            throw new ApiException(StatusCodes.Status409Conflict, "此單號有多筆未出庫資料，請聯絡客服處理");
        }

        var id = candidates[0].Id;
        if (!await jetfDbContext.Database.TryAcquireAppLockAsync($"ShipmentInbound:{id}", ShipmentLockTimeout))
        {
            throw new ApiException(StatusCodes.Status409Conflict, "此單號正在處理中，請稍後再試");
        }

        var shipment = await jetfDbContext.ShipmentInbounds.SingleOrDefaultAsync(item => item.Id == id)
            ?? throw new ApiException(StatusCodes.Status404NotFound, ShipmentNotFoundMessage);

        if (shipment.OutboundDate.HasValue)
        {
            throw CreateOutboundException(shipment.OutboundDate.Value);
        }

        return shipment;
    }

    private static ApiException CreateOutboundException(DateTime outboundDate) =>
        new(StatusCodes.Status409Conflict, $"重出日期 {outboundDate:yyyy/MM/dd}，無法更新資料");

    /// <summary>
    /// 判斷貨件是否屬於開放捷利更新的客戶。空運與海運的客戶代號分開比對。
    /// </summary>
    /// <param name="dataType">進口方式。</param>
    /// <param name="custCode">貨件的客戶代號。</param>
    /// <returns>屬於開放客戶時回傳 true；不明貨件回傳 false。</returns>
    private static bool IsSjlCustomer(string? dataType, string? custCode)
    {
        var code = custCode?.Trim() ?? string.Empty;
        return dataType switch
        {
            "空運" => AirCustCodes.Contains(code),
            "海運" => SeaCustCodes.Contains(code),
            _ => false
        };
    }

    /// <summary>
    /// 取得需要記錄異動的欄位與顯示文字，欄位名稱比照貨件回倉處理與預先登記轉檔的編輯紀錄。
    /// </summary>
    /// <param name="shipment">貨件資料。</param>
    /// <returns>固定順序的欄位名稱與文字，沒有值時為空字串。</returns>
    private static (string FieldName, string Value)[] GetHistoryValues(ShipmentInboundEntity shipment) =>
    [
        ("處理方式", shipment.ProcessType?.ToDescription() ?? string.Empty),
        ("重出派件公司", ((ShipmentInboundProcessTransNo?)shipment.ProcessTransNo)?.ToDescription() ?? string.Empty),
        ("收件人", shipment.ProcessImporter ?? string.Empty),
        ("電話", shipment.ProcessImporterPhone ?? string.Empty),
        ("宅配地址", shipment.ProcessImporterAddr ?? string.Empty),
        ("門市店號", shipment.StoreCode ?? string.Empty),
        ("門市名稱", shipment.StoreName ?? string.Empty),
        ("運費支付方", ((ShipmentInboundFreightPayerNo?)shipment.FreightPayerNo)?.ToDescription() ?? string.Empty),
        ("運費", ToText(shipment.FreightFee)),
        ("稅金", ToText(shipment.Tax)),
        ("報關費", ToText(shipment.Ccfee)),
        ("到付款", ToText(shipment.Cod)),
        ("手續費", ToText(shipment.Fee)),
        ("倉租費", ToText(shipment.StorageFee)),
        ("車牌號碼", shipment.CarNo ?? string.Empty),
        ("預計自取日期", shipment.PickupTime?.ToString("yyyy/MM/dd", CultureInfo.InvariantCulture) ?? string.Empty),
        ("備註", shipment.Remark ?? string.Empty)
    ];

    private static string ToText(int? value) => value?.ToString(CultureInfo.InvariantCulture) ?? string.Empty;
}
