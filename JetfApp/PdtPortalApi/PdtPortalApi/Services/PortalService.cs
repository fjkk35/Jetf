using System.Globalization;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PdtPortalApi.Models.Dtos;
using PdtPortalApi.Models.Requests;
using PdtPortalApi.Options;
using Renci.SshNet;
using Service.Data;
using Service.EnumTax;
using Service.Services;
using Service.Services.ShipmentInboundCommon;

namespace PdtPortalApi.Services;

public sealed class PortalService(
    JetfDbContext jetfDbContext,
    DataCenterDbContext dataCenterDbContext,
    SjlWarehouseNoticeService sjlWarehouseNoticeService,
    IOptions<ShipmentInboundPhotoSftpOptions> shipmentInboundPhotoSftpOptions,
    ILogger<PortalService> logger) : IPortalService
{
    private const string LocationFieldName = "儲位";
    private static readonly object ProcessingShipmentInboundLock = new();
    private static readonly HashSet<string> ProcessingShipmentInboundTrackingNos = new(StringComparer.OrdinalIgnoreCase);
    private static readonly HashSet<string> ProcessingShipmentInboundSeqNos = new(StringComparer.OrdinalIgnoreCase);
    private readonly JetfDbContext _jetfDbContext = jetfDbContext;
    private readonly DataCenterDbContext _dataCenterDbContext = dataCenterDbContext;
    private readonly SjlWarehouseNoticeService _sjlWarehouseNoticeService = sjlWarehouseNoticeService;
    private readonly ShipmentInboundPhotoSftpOptions _shipmentInboundPhotoSftpOptions = shipmentInboundPhotoSftpOptions.Value;
    private readonly ILogger<PortalService> _logger = logger;

    /// <summary>
    /// 依帳號檢查使用者是否存在。
    /// </summary>
    /// <param name="account">登入帳號。</param>
    /// <returns>帳號與 PDT 作業地區，不含其他欄位；查無帳號時回傳 null。</returns>
    public async Task<UserMasterEntity?> LoginAsync(string account)
    {
        try
        {
            return await _jetfDbContext.UserMasters
                .AsNoTracking()
                .Where(entity => entity.UserId == account)
                .Select(entity => new UserMasterEntity
                {
                    UserId = entity.UserId,
                    PdtDataType = entity.PdtDataType
                })
                .FirstOrDefaultAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "查詢登入帳號失敗，Account: {Account}", account);
            throw;
        }
    }

    /// <summary>
    /// 取得貨件來源清單。
    /// </summary>
    /// <returns>貨件來源資料。</returns>
    public async Task<IReadOnlyList<ShipmentInboundSourceTypeDto>> GetShipmentInboundSourcesAsync()
    {
        try
        {
            return await _jetfDbContext.ShipmentInboundSourceTypes
                .AsNoTracking()
                .OrderBy(entity => entity.Id)
                .Select(entity => new ShipmentInboundSourceTypeDto
                {
                    Id = entity.Id,
                    SourceType = entity.SourceType
                })
                .ToListAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "查詢貨件來源清單失敗");
            throw;
        }
    }

    /// <summary>
    /// 檢查是否存在原始入庫資料。
    /// </summary>
    /// <param name="trackingNo">單號。</param>
    /// <param name="sourceType">貨件來源。</param>
    /// <returns>單號檢查結果。</returns>
    public async Task<TrackingCheckResult> CheckInboundDataAsync(
        string trackingNo,
        ShipmentInboundSourceType sourceType)
    {
        try
        {
            var normalizedTrackingNo = trackingNo.Trim();
            var expectedLength = GetExpectedTrackingNoLength(sourceType);
            var isTrackingNoLengthValid = !expectedLength.HasValue || normalizedTrackingNo.Length == expectedLength.Value;

            // 與建立入庫資料使用相同的區間規則，避免新遞託運資料被判為不明貨。
            var isSeaShenzhenTrackingNo = await IsSeaShenzhenTrackingNoAsync(normalizedTrackingNo);
            bool hasOriginalData;
            if (isSeaShenzhenTrackingNo)
            {
                hasOriginalData = await _jetfDbContext.SeaShenzhenOriginals
                    .AsNoTracking()
                    .AnyAsync(entity => entity.JetfSerial == normalizedTrackingNo);
            }
            else
            {
                var seaOrderExists = await _dataCenterDbContext.SeaOrderOriginals
                    .AsNoTracking()
                    .AnyAsync(entity => entity.JetfSerial == normalizedTrackingNo);

                var airOrderExists = await _dataCenterDbContext.OriginalLists
                    .AsNoTracking()
                    .AnyAsync(
                        entity => entity.TrackingNo == normalizedTrackingNo);

                if (airOrderExists == false)
                {
                    airOrderExists = await _dataCenterDbContext.OriginalLists
                        .AsNoTracking()
                        .AnyAsync(
                            entity => entity.DeliveryNo == normalizedTrackingNo);
                }

                hasOriginalData = seaOrderExists || airOrderExists;
            }

            var messages = new List<string>();
            if (!hasOriginalData)
            {
                messages.Add("不明貨");
            }
            if (!isTrackingNoLengthValid)
            {
                messages.Add($"貨件來源長度不符合:{expectedLength!.Value}碼");
            }

            return new TrackingCheckResult
            {
                IsValid = messages.Count == 0,
                Message = messages.Count == 0 ? "操作成功" : string.Join("、", messages)
            };
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "檢查原始入庫資料失敗，TrackingNo: {TrackingNo}, SourceType: {SourceType}",
                trackingNo,
                sourceType);
            throw;
        }
    }

    /// <summary>
    /// 建立入庫資料。
    /// </summary>
    /// <param name="request">入庫請求資料。</param>
    /// <returns>處理結果。</returns>
    public async Task<ServiceResult> CreateShipmentInboundAsync(CreateShipmentInboundRequest request)
    {
        var seqNo = request.SeqNo ?? string.Empty;
        var trackingNo = request.TrackingNo.Trim();
        if (string.IsNullOrEmpty(seqNo))
        {
            return ServiceResult.Fail(
                "SEQ_NO_REQUIRED",
                "流水編號必填",
                StatusCodes.Status400BadRequest);
        }

        // 資料庫卡住時 PDT 會先逾時並重送，須在查詢資料庫前保留到處理完成，否則兩筆都會通過重複檢查。
        var reserveFailure = TryReserveShipmentInbound(trackingNo, seqNo);
        if (reserveFailure is not null)
        {
            _logger.LogDebug(
                "入庫資料處理中收到重複請求 TrackingNo: {TrackingNo}, SeqNo: {SeqNo}, ErrorCode: {ErrorCode}",
                trackingNo,
                seqNo,
                reserveFailure.ErrorCode);
            return reserveFailure;
        }

        try
        {
            var entity = new ShipmentInboundEntity
            {
                InboundDate = request.InboundDate.LocalDateTime,
                TrackingNo = trackingNo,
                SeqNo = seqNo,
                LocationCode = request.LocationCode,
                SourceType = request.SourceType,
                ReturnTrackingNo = request.ReturnTrackingNo ?? string.Empty,
                Size = string.IsNullOrWhiteSpace(request.Size) ? "小" : request.Size.Trim(),
                UploadOpe = request.UploadOpe ?? string.Empty,

                // 託運資料與製單資料查無時存空字串，不明貨也相同。
                DataType = string.Empty,
                OriginalJetfSerial = string.Empty,
                MainNumber = string.Empty,
                OriginalTrackingNo = string.Empty,
                CustCode = string.Empty,
                TransNo = string.Empty,
                TransName = string.Empty,
                Importer = string.Empty,
                OrderImporterId = string.Empty,
                OrderImporter = string.Empty,
                OriginalImporterId = string.Empty,
                OriginalImporter = string.Empty,
                ImporterPhone = string.Empty,
                ImporterAddr = string.Empty
            };

            var isDuplicateSeqNo = await IsDuplicateShipmentInboundSeqNoAsync(seqNo);
            if (isDuplicateSeqNo)
            {
                // PDT 逾時但資料已寫入時，重送同一筆要回傳成功，App 才會跳下一個流水號。
                if (await IsSameShipmentInboundAsync(entity))
                {
                    _logger.LogDebug("重送已寫入的入庫資料 TrackingNo: {TrackingNo}, SeqNo: {SeqNo}", trackingNo, seqNo);
                    return ServiceResult.Success("入庫資料已寫入");
                }

                _logger.LogDebug("入庫流水編號重複 SeqNo: {SeqNo}", seqNo);
                return ServiceResult.Fail(
                    "DUPLICATE_SEQ_NO",
                    "流水編號已存在，請確認後再寫入",
                    StatusCodes.Status409Conflict);
            }

            var isDuplicate = await IsDuplicateShipmentInboundAsync(trackingNo);
            if (isDuplicate)
            {
                _logger.LogDebug("入庫資料重複 TrackingNo: {TrackingNo}", request.TrackingNo);
                return ServiceResult.Fail(
                    "DUPLICATE_TRACKING_NO",
                    "入庫資料重複，該單號已有符合條件的資料",
                    StatusCodes.Status409Conflict);
            }

            // 依單號區間選擇資料來源，各流程負責填入託運資料與費用。
            if (await IsSeaShenzhenTrackingNoAsync(trackingNo))
            {
                await EnrichSeaShenzhenShipmentInboundAsync(entity, trackingNo);
            }
            else
            {
                await EnrichShipmentInboundAsync(entity, trackingNo);
            }

            entity.CreatedTime = DateTime.Now;
            await using var transaction = await _jetfDbContext.Database.BeginTransactionAsync();
            await _jetfDbContext.ShipmentInbounds.AddAsync(entity);
            var affectedRows = await _jetfDbContext.SaveChangesAsync();
            if (affectedRows <= 0)
            {
                return ServiceResult.Fail("INSERT_FAILED", "入庫資料寫入失敗");
            }

            // 捷利的貨件要通知捷利入庫，與入庫資料一起成功或一起失敗。
            _sjlWarehouseNoticeService.AddInboundNotices(entity);
            await _jetfDbContext.SaveChangesAsync();
            await transaction.CommitAsync();

            return ServiceResult.Success("入庫資料寫入成功");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "寫入入庫資料失敗，TrackingNo: {TrackingNo}", request.TrackingNo);
            return ServiceResult.Fail(
                "INTERNAL_SERVER_ERROR",
                "入庫資料寫入時發生未預期錯誤",
                StatusCodes.Status500InternalServerError);
        }
        finally
        {
            ReleaseShipmentInbound(trackingNo, seqNo);
        }
    }

    /// <summary>
    /// 取得異常原因清單。
    /// </summary>
    /// <returns>異常原因資料。</returns>
    public async Task<IReadOnlyList<ShipmentInboundExceptionReasonDto>> GetShipmentInboundExceptionReasonsAsync()
    {
        try
        {
            return await _jetfDbContext.ShipmentInboundExceptionReasons
                .AsNoTracking()
                .OrderBy(entity => entity.Id)
                .Select(entity => new ShipmentInboundExceptionReasonDto
                {
                    Id = entity.Id,
                    Reason = entity.Reason
                })
                .ToListAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "查詢異常原因清單失敗");
            throw;
        }
    }

    /// <summary>
    /// 建立異常件資料。
    /// </summary>
    /// <param name="request">異常件請求資料。</param>
    /// <returns>處理結果。</returns>
    public async Task<ServiceResult> CreateShipmentInboundExceptionAsync(
        CreateShipmentInboundExceptionRequest request)
    {
        try
        {
            var seqNo = request.SeqNo.Trim();
            var matchingInbounds = await _jetfDbContext.ShipmentInbounds
                .AsNoTracking()
                .Where(entity => entity.SeqNo == seqNo && entity.OutboundTime == null)
                .Select(entity => new
                {
                    entity.Id
                })
                .ToListAsync();

            if (matchingInbounds.Count == 0)
            {
                return ServiceResult.Fail(
                    "SHIPMENT_INBOUND_NOT_FOUND",
                    "查無符合條件的入庫資料");
            }

            if (matchingInbounds.Count > 1)
            {
                return ServiceResult.Fail(
                    "MULTIPLE_SHIPMENT_INBOUND_FOUND",
                    "查到多筆符合條件的入庫資料，請確認流水號");
            }

            var photoPathResult = await SaveExceptionPhotoAsync(request.Photo);
            if (!photoPathResult.IsSuccess || string.IsNullOrWhiteSpace(photoPathResult.PhotoPath))
            {
                return ServiceResult.Fail(photoPathResult.ErrorCode, photoPathResult.Message, photoPathResult.Code);
            }

            var exceptionReasonExists = await _jetfDbContext.ShipmentInboundExceptionReasons
                .AsNoTracking()
                .AnyAsync(entity => entity.Id == request.ExceptionReasonId);
            if (!exceptionReasonExists)
            {
                return ServiceResult.Fail(
                    "SHIPMENT_INBOUND_EXCEPTION_REASON_NOT_FOUND",
                    "查無符合條件的異常原因");
            }

            var entity = new ShipmentInboundExceptionEntity
            {
                ShipmentInboundId = matchingInbounds[0].Id,
                SeqNo = request.SeqNo,
                ExceptionReasonId = request.ExceptionReasonId,
                FilePath = photoPathResult.PhotoPath,
                UploadOpe = request.UploadOpe.Trim(),
                CreatedTime = DateTime.Now
            };

            await _jetfDbContext.ShipmentInboundExceptions.AddAsync(entity);
            var affectedRows = await _jetfDbContext.SaveChangesAsync();

            return affectedRows > 0
                ? ServiceResult.Success("異常件上傳成功")
                : ServiceResult.Fail("INSERT_FAILED", "異常件上傳失敗");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "建立異常件資料失敗，SeqNo: {SeqNo}", request.SeqNo);
            return ServiceResult.Fail(
                "INTERNAL_SERVER_ERROR",
                "異常件上傳時發生未預期錯誤",
                StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// 更新單件儲位。
    /// </summary>
    /// <param name="request">儲位調撥請求。</param>
    /// <returns>處理結果。</returns>
    public async Task<ServiceResult> UpdateLocationCodeAsync(
        UpdateLocationCodeRequest request)
    {
        try
        {
            await using var transaction = await _jetfDbContext.Database.BeginTransactionAsync();
            var seqNo = request.SeqNo.Trim();
            var newLocationCode = NormalizeLocationCode(request.LocationCode);
            var editUser = request.EditUser.Trim();

            var matchingInbounds = await _jetfDbContext.ShipmentInbounds
                .AsNoTracking()
                .Where(entity => entity.SeqNo == seqNo && entity.OutboundTime == null)
                .Select(entity => new
                {
                    entity.Id,
                    entity.LocationCode
                })
                .ToListAsync();

            if (matchingInbounds.Count == 0)
            {
                return ServiceResult.Fail(
                    "SHIPMENT_INBOUND_NOT_FOUND",
                    "查無符合條件的入庫資料");
            }

            if (matchingInbounds.Count > 1)
            {
                return ServiceResult.Fail(
                    "MULTIPLE_SHIPMENT_INBOUND_FOUND",
                    "查到多筆符合條件的入庫資料，請確認流水號");
            }

            var inbound = matchingInbounds[0];
            var oldLocationCode = inbound.LocationCode?.Trim() ?? string.Empty;
            if (string.Equals(oldLocationCode, newLocationCode, StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult.Fail(
                    "LOCATION_CODE_UNCHANGED",
                    "新儲位與原儲位相同，無需更新");
            }

            var updatedRows = await _jetfDbContext.ShipmentInbounds
                .Where(entity => entity.Id == inbound.Id)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(entity => entity.LocationCode, newLocationCode));

            if (updatedRows <= 0)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("UPDATE_FAILED", "儲位調撥失敗");
            }

            await AddLocationEditHistoryAsync(inbound.Id, oldLocationCode, newLocationCode, editUser);

            var affectedRows = await _jetfDbContext.SaveChangesAsync();
            if (affectedRows <= 0)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("UPDATE_FAILED", "儲位調撥失敗");
            }

            await transaction.CommitAsync();
            return ServiceResult.Success($"儲位調撥成功\n流水號：{seqNo}\n新儲位：{newLocationCode}");
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "單件儲位調撥失敗，SeqNo: {SeqNo}", request.SeqNo);
            return ServiceResult.Fail(
                "INTERNAL_SERVER_ERROR",
                "單件儲位調撥時發生未預期錯誤",
                StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// 取得整板儲位調撥件數。
    /// </summary>
    /// <param name="request">件數查詢請求。</param>
    /// <returns>處理結果。</returns>
    public async Task<ServiceResult> GetBatchLocationUpdateCountAsync(
        GetBatchLocationUpdateCountRequest request)
    {
        try
        {
            var oldLocationCode = NormalizeLocationCode(request.OldLocationCode);
            var newLocationCode = NormalizeLocationCode(request.NewLocationCode);

            if (string.Equals(oldLocationCode, newLocationCode, StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult.Fail(
                    "SAME_LOCATION_CODE",
                    "原儲位不可與新儲位相同");
            }

            var updateCount = await _jetfDbContext.ShipmentInbounds
                .AsNoTracking()
                .CountAsync(
                    entity => entity.LocationCode == oldLocationCode && entity.OutboundTime == null);

            if (updateCount == 0)
            {
                return ServiceResult.Fail(
                    "SHIPMENT_INBOUND_NOT_FOUND",
                    "查無符合條件的入庫資料");
            }

            return ServiceResult.Success(
                $"確認要將原儲位 [{oldLocationCode}] 的資料調撥至新儲位 [{newLocationCode}] 嗎？\n更新筆數：[{updateCount}]");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "查詢整板儲位調撥件數失敗，OldLocationCode: {OldLocationCode}, NewLocationCode: {NewLocationCode}",
                request.OldLocationCode,
                request.NewLocationCode);
            return ServiceResult.Fail(
                "INTERNAL_SERVER_ERROR",
                "查詢整板儲位調撥件數時發生未預期錯誤",
                StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// 執行整板儲位調撥。
    /// </summary>
    /// <param name="request">整板調撥請求。</param>
    /// <returns>處理結果。</returns>
    public async Task<ServiceResult> BatchUpdateLocationCodeAsync(
        BatchUpdateLocationCodeRequest request)
    {
        try
        {
            await using var transaction = await _jetfDbContext.Database.BeginTransactionAsync();
            var oldLocationCode = NormalizeLocationCode(request.OldLocationCode);
            var newLocationCode = NormalizeLocationCode(request.NewLocationCode);
            var editUser = request.EditUser.Trim();

            if (string.Equals(oldLocationCode, newLocationCode, StringComparison.OrdinalIgnoreCase))
            {
                return ServiceResult.Fail(
                    "SAME_LOCATION_CODE",
                    "原儲位不可與新儲位相同");
            }

            var matchingInbounds = await _jetfDbContext.ShipmentInbounds
                .AsNoTracking()
                .Where(entity => entity.LocationCode == oldLocationCode && entity.OutboundTime == null)
                .Select(entity => new
                {
                    entity.Id,
                    entity.LocationCode
                })
                .ToListAsync();

            if (matchingInbounds.Count == 0)
            {
                return ServiceResult.Fail(
                    "SHIPMENT_INBOUND_NOT_FOUND",
                    "查無符合條件的入庫資料");
            }

            var inboundIds = matchingInbounds.Select(inbound => inbound.Id).ToList();
            var updatedRows = await _jetfDbContext.ShipmentInbounds
                .Where(entity => inboundIds.Contains(entity.Id))
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(entity => entity.LocationCode, newLocationCode));

            if (updatedRows != matchingInbounds.Count)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("UPDATE_FAILED", "整板儲位調撥失敗");
            }

            foreach (var inbound in matchingInbounds)
            {
                var originalLocationCode = inbound.LocationCode?.Trim() ?? string.Empty;
                await AddLocationEditHistoryAsync(inbound.Id, originalLocationCode, newLocationCode, editUser);
            }

            var affectedRows = await _jetfDbContext.SaveChangesAsync();
            if (affectedRows <= 0)
            {
                await transaction.RollbackAsync();
                return ServiceResult.Fail("UPDATE_FAILED", "整板儲位調撥失敗");
            }

            await transaction.CommitAsync();
            return ServiceResult.Success($"整板儲位調撥成功，已更新 {matchingInbounds.Count} 筆資料");
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "整板儲位調撥失敗，OldLocationCode: {OldLocationCode}, NewLocationCode: {NewLocationCode}",
                request.OldLocationCode,
                request.NewLocationCode);
            return ServiceResult.Fail(
                "INTERNAL_SERVER_ERROR",
                "整板儲位調撥時發生未預期錯誤",
                StatusCodes.Status500InternalServerError);
        }
    }

    /// <summary>
    /// 填入新遞深圳託運資料，並以 ToDlvCod 作為到付款。
    /// </summary>
    /// <param name="entity">待建立的入庫資料。</param>
    /// <param name="trackingNo">物流單號。</param>
    private async Task EnrichSeaShenzhenShipmentInboundAsync(ShipmentInboundEntity entity, string trackingNo)
    {
        var seaData = await GetSeaShenzhenDataAsync(trackingNo);
        var feeData = await GetSeaShenzhenFeeDataAsync(trackingNo);

        // 區間內單號固定歸屬新遞海運；查無原單時仍可帶入到付款。
        entity.DataType = "海運";
        entity.CustCode = "CN00132";
        entity.IsOrderOriginal = seaData is not null;
        entity.OriginalJetfSerial = seaData?.OriginalJetfSerial ?? string.Empty;
        entity.MainNumber = seaData?.MainNumber ?? string.Empty;
        entity.OriginalTrackingNo = seaData?.OriginalTrackingNo ?? string.Empty;
        entity.TransName = seaData?.TransName ?? string.Empty;
        entity.Importer = seaData?.Importer ?? string.Empty;
        entity.OriginalImporter = seaData?.Importer ?? string.Empty;
        entity.ImporterPhone = seaData?.ImporterPhone ?? string.Empty;
        entity.ImporterAddr = seaData?.ImporterAddr ?? string.Empty;
        entity.Cod = feeData?.Cod ?? 0;
        entity.Tax = 0;
        entity.Ccfee = 0;
        entity.Fee = 0;
    }

    /// <summary>
    /// 依序比對一般海運、空運託運資料，並填入製單資訊與費用。
    /// </summary>
    /// <param name="entity">待建立的入庫資料。</param>
    /// <param name="trackingNo">物流單號。</param>
    private async Task EnrichShipmentInboundAsync(ShipmentInboundEntity entity, string trackingNo)
    {
        var seaData = await GetSeaDataAsync(trackingNo);
        var airData = seaData is null ? await GetAirDataAsync(trackingNo) : null;
        var sourceCod = 0;

        entity.IsOrderOriginal = seaData is not null || airData is not null;
        if (seaData is not null)
        {
            var seaOrderEditData = await GetSeaOrderEditDataAsync(trackingNo);

            entity.DataType = "海運";
            entity.OriginalJetfSerial = seaData.OriginalJetfSerial;
            entity.MainNumber = seaData.MainNumber;
            entity.OriginalTrackingNo = seaData.OriginalTrackingNo;
            entity.CustCode = seaData.CustCode;
            entity.TransName = seaData.TransName;
            entity.Importer = seaData.Importer;
            entity.ImporterPhone = seaData.ImporterPhone;
            entity.ImporterAddr = seaData.ImporterAddr;
            entity.OrderImporterId = seaOrderEditData?.ImporterId ?? string.Empty;
            entity.OrderImporter = seaOrderEditData?.Importer ?? string.Empty;
            entity.OriginalImporterId = seaData.ImporterId;
            entity.OriginalImporter = seaData.Importer;
            sourceCod = seaData.Cc;
        }
        else if (airData is not null)
        {
            var airMakeListData = await GetAirMakeListDataAsync(airData.TrackingNo);

            entity.DataType = "空運";
            entity.OriginalJetfSerial = airData.OriginalJetfSerial;
            entity.MainNumber = airData.MainNumber;
            entity.OriginalTrackingNo = airData.OriginalTrackingNo;
            entity.CustCode = airData.CustCode;
            entity.TransNo = airData.TransNo;
            entity.Importer = airData.Importer;
            entity.ImporterPhone = airData.ImporterPhone;
            entity.ImporterAddr = airData.ImporterAddr;
            entity.OrderImporterId = airMakeListData?.ImporterId ?? string.Empty;
            entity.OrderImporter = airMakeListData?.Importer ?? string.Empty;
            entity.OriginalImporterId = airData.ImporterId;
            entity.OriginalImporter = airData.Importer;
            sourceCod = airData.Cc;
        }

        // 一般託運以費用表為優先，查無費用時使用原單的到付款。
        var feeData = string.IsNullOrWhiteSpace(entity.OriginalJetfSerial)
            ? null
            : await GetFeeDataAsync(entity.OriginalJetfSerial);
        entity.Tax = feeData?.Tax ?? 0;
        entity.Ccfee = feeData?.Ccfee ?? 0;
        entity.Cod = feeData?.Cod ?? sourceCod;
        entity.Fee = ShipmentInboundFeePolicy.CalculateInboundFee(entity.CustCode ?? string.Empty, feeData?.Tax, feeData?.Ccfee, null);
    }

    /// <summary>
    /// 判斷單號是否位於新遞深圳的任一設定區間，包含起訖單號。
    /// </summary>
    /// <param name="trackingNo">物流單號。</param>
    /// <returns>符合新遞深圳區間時回傳 true。</returns>
    private async Task<bool> IsSeaShenzhenTrackingNoAsync(string trackingNo)
    {
        if (!long.TryParse(trackingNo, out var number))
        {
            return false;
        }

        return await _jetfDbContext.SeaShenzhenTrackingNoRanges
            .AsNoTracking()
            .AnyAsync(entity => number >= entity.StartTrackingNo && number <= entity.EndTrackingNo);
    }

    /// <summary>
    /// 依物流單號查詢最新的新遞深圳託運資料。
    /// </summary>
    /// <param name="trackingNo">物流單號。</param>
    /// <returns>新遞深圳託運資料；查無資料時回傳 null。</returns>
    private async Task<SeaOrderOriginalDto?> GetSeaShenzhenDataAsync(string trackingNo)
    {
        return await _jetfDbContext.SeaShenzhenOriginals
            .AsNoTracking()
            .Where(entity => entity.JetfSerial == trackingNo)
            .OrderByDescending(entity => entity.DataDate)
            .ThenByDescending(entity => entity.Id)
            .Select(entity => new SeaOrderOriginalDto
            {
                TrackingNo = entity.JetfSerial ?? string.Empty,
                OriginalJetfSerial = entity.JetfSerial ?? string.Empty,
                MainNumber = entity.BlNo ?? string.Empty,
                OriginalTrackingNo = entity.TrackingNo ?? string.Empty,
                Importer = entity.Importer ?? string.Empty,
                ImporterAddr = entity.ImporterAddress ?? string.Empty,
                ImporterPhone = entity.ImporterPhone ?? string.Empty,
                TransName = entity.TransName ?? string.Empty
            })
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// 依物流單號查詢最新出倉資料的 ToDlvCod，作為新遞深圳的到付款。
    /// </summary>
    /// <param name="trackingNo">物流單號。</param>
    /// <returns>到付款資料；查無資料時回傳 null。</returns>
    private async Task<FeeMasterDto?> GetSeaShenzhenFeeDataAsync(string trackingNo)
    {
        return await _jetfDbContext.FeeMasterCods
            .AsNoTracking()
            .Where(entity => entity.DlvInv == trackingNo)
            .OrderByDescending(entity => entity.SignOutTime)
            .ThenByDescending(entity => entity.Id)
            .Select(entity => new FeeMasterDto
            {
                Cod = entity.ToDlvCod ?? 0
            })
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// 查詢海運原始資料。
    /// </summary>
    /// <param name="trackingNo">單號。</param>
    /// <returns>海運原始資料；若不存在則回傳 null。</returns>
    private async Task<SeaOrderOriginalDto?> GetSeaDataAsync(string trackingNo)
    {
        try
        {
            var seaData = await _dataCenterDbContext.SeaOrderOriginals
                .AsNoTracking()
                .Where(entity => entity.JetfSerial == trackingNo)
                .OrderByDescending(entity => entity.Gw)
                .Select(entity => new
                {
                    TrackingNo = entity.JetfSerial,
                    OriginalJetfSerial = entity.JetfSerial,
                    MainNumber = entity.MainNumber,
                    OriginalTrackingNo = entity.BlNo,
                    ImporterId = entity.ImporterId,
                    ImporterAddr = entity.ImporterAddress,
                    ImporterPhone = entity.ImporterPhone,
                    Importer = entity.Importer,
                    CustCode = entity.DespatchName,
                    TransName = entity.TransName,
                    Cc = entity.Cc
                })
                .FirstOrDefaultAsync();

            if (seaData is null)
            {
                return null;
            }

            return new SeaOrderOriginalDto
            {
                TrackingNo = seaData.TrackingNo ?? string.Empty,
                OriginalJetfSerial = seaData.OriginalJetfSerial ?? string.Empty,
                MainNumber = seaData.MainNumber ?? string.Empty,
                OriginalTrackingNo = seaData.OriginalTrackingNo ?? string.Empty,
                ImporterId = seaData.ImporterId ?? string.Empty,
                ImporterAddr = seaData.ImporterAddr ?? string.Empty,
                ImporterPhone = seaData.ImporterPhone ?? string.Empty,
                Importer = seaData.Importer ?? string.Empty,
                CustCode = seaData.CustCode ?? string.Empty,
                TransName = seaData.TransName ?? string.Empty,
                Cc = ConvertCcToCod(seaData.Cc)
            };
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "查詢海運原始資料失敗，TrackingNo: {TrackingNo}", trackingNo);
            throw;
        }
    }

    /// <summary>
    /// 查詢空運原始資料。
    /// </summary>
    /// <param name="trackingNo">單號。</param>
    /// <returns>空運原始資料；若不存在則回傳 null。</returns>
    private async Task<AirOrderOriginalDto?> GetAirDataAsync(string trackingNo)
    {
        try
        {
            var airData = await _dataCenterDbContext.OriginalLists
                .AsNoTracking()
                .Where(entity => entity.TrackingNo == trackingNo || entity.DeliveryNo == trackingNo)
                .Select(entity => new
                {
                    TrackingNo = entity.TrackingNo,
                    OriginalJetfSerial = entity.DeliveryNo,
                    MainNumber = entity.MainNumber,
                    OriginalTrackingNo = entity.TrackingNo,
                    ImporterId = entity.RecId,
                    Importer = entity.Recipient,
                    ImporterPhone = entity.RecPhone,
                    ImporterAddr = entity.RecAddress,
                    CustCode = entity.DespatchNo,
                    TransNo = entity.ClearanceWarehousing,
                    Cc = entity.Cc
                })
                .FirstOrDefaultAsync();

            if (airData is null)
            {
                airData = await _dataCenterDbContext.OriginalLists
                 .AsNoTracking()
                 .Where(entity => entity.DeliveryNo == trackingNo)
                 .Select(entity => new
                 {
                     TrackingNo = entity.TrackingNo,
                     OriginalJetfSerial = entity.DeliveryNo,
                     MainNumber = entity.MainNumber,
                     OriginalTrackingNo = entity.TrackingNo,
                     ImporterId = entity.RecId,
                     Importer = entity.Recipient,
                     ImporterPhone = entity.RecPhone,
                     ImporterAddr = entity.RecAddress,
                     CustCode = entity.DespatchNo,
                     TransNo = entity.ClearanceWarehousing,
                     Cc = entity.Cc
                 })
                 .FirstOrDefaultAsync();
            }

            if (airData is null)
            {
                return null;
            }

            return new AirOrderOriginalDto
            {
                TrackingNo = airData.TrackingNo ?? string.Empty,
                OriginalJetfSerial = airData.OriginalJetfSerial ?? string.Empty,
                MainNumber = airData.MainNumber ?? string.Empty,
                OriginalTrackingNo = airData.OriginalTrackingNo ?? string.Empty,
                ImporterId = airData.ImporterId ?? string.Empty,
                Importer = airData.Importer ?? string.Empty,
                ImporterPhone = airData.ImporterPhone ?? string.Empty,
                ImporterAddr = airData.ImporterAddr ?? string.Empty,
                CustCode = airData.CustCode ?? string.Empty,
                TransNo = airData.TransNo?.ToString() ?? string.Empty,
                Cc = ConvertCcToCod(airData.Cc)
            };
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "查詢空運原始資料失敗，TrackingNo: {TrackingNo}", trackingNo);
            throw;
        }
    }

    /// <summary>
    /// 依物流貨號查詢海運製單中的進口人資訊。
    /// </summary>
    /// <param name="trackingNo">物流貨號。</param>
    /// <returns>海運製單進口人資料；查無資料時回傳 null。</returns>
    private async Task<ShipmentImporterDataDto?> GetSeaOrderEditDataAsync(
        string trackingNo)
    {
        try
        {
            return await _dataCenterDbContext.SeaOrderEdits
                .AsNoTracking()
                .Where(entity => entity.JetfSerial == trackingNo)
                .OrderByDescending(entity => entity.RowId)
                .Select(entity => new ShipmentImporterDataDto
                {
                    ImporterId = entity.ImporterId ?? string.Empty,
                    Importer = entity.Importer ?? string.Empty
                })
                .FirstOrDefaultAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "查詢海運製單進口人資料失敗，TrackingNo: {TrackingNo}", trackingNo);
            throw;
        }
    }

    /// <summary>
    /// 依追蹤單號查詢空運製單中的收件人資訊。
    /// </summary>
    /// <param name="trackingNo">追蹤單號。</param>
    /// <returns>空運製單收件人資料；查無資料時回傳 null。</returns>
    private async Task<ShipmentImporterDataDto?> GetAirMakeListDataAsync(
        string trackingNo)
    {
        try
        {
            return await _dataCenterDbContext.MakeLists
                .AsNoTracking()
                .Where(entity => entity.TrackingNo == trackingNo)
                .Select(entity => new ShipmentImporterDataDto
                {
                    ImporterId = entity.RecId ?? string.Empty,
                    Importer = entity.Recipient ?? string.Empty
                })
                .FirstOrDefaultAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "查詢空運製單收件人資料失敗，TrackingNo: {TrackingNo}", trackingNo);
            throw;
        }
    }

    /// <summary>
    /// 查詢費用資料。
    /// </summary>
    /// <param name="dlvInv">費用資料的發票號碼。</param>
    /// <returns>費用資料；若不存在則回傳 null。</returns>
    private async Task<FeeMasterDto?> GetFeeDataAsync(string dlvInv)
    {
        try
        {
            return await _jetfDbContext.FeeMasters
                .AsNoTracking()
                .Where(entity => entity.Download == "1" && entity.IncludeTax == "N" && entity.DlvInv == dlvInv)
                .Select(entity => new FeeMasterDto
                {
                    Tax = (entity.Tax1 ?? 0) + (entity.Tax2 ?? 0) - (entity.CustomerCod ?? 0),
                    Ccfee = entity.Ccfee ?? 0,
                    Cod = entity.Cod ?? 0,
                    Fee = 30,
                })
                .FirstOrDefaultAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "查詢稅金資料失敗，dlvInv: {dlvInv}", dlvInv);
            throw;
        }
    }

    private static int ConvertCcToCod(decimal? value)
    {
        return value.HasValue ? (int)value.Value : 0;
    }

    private static int ConvertCcToCod(double? value)
    {
        return value.HasValue ? (int)value.Value : 0;
    }

    private static int ConvertCcToCod(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return 0;
        }

        return decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out var invariantValue)
            || decimal.TryParse(value.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out invariantValue)
            ? (int)invariantValue
            : 0;
    }

    /// <summary>
    /// 檢查入庫資料是否重複。
    /// </summary>
    /// <param name="trackingNo">單號。</param>
    /// <returns>符合重複條件時回傳 true，否則回傳 false。</returns>
    private async Task<bool> IsDuplicateShipmentInboundAsync(string trackingNo)
    {
        try
        {
            var duplicateThreshold = DateTime.Now.AddDays(-3);

            return await _jetfDbContext.ShipmentInbounds
                .AsNoTracking()
                .AnyAsync(
                    entity => entity.TrackingNo == trackingNo && (!entity.OutboundDate.HasValue || entity.OutboundDate >= duplicateThreshold ));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "檢查入庫重複資料失敗，TrackingNo: {TrackingNo}", trackingNo);
            throw;
        }
    }

    /// <summary>
    /// 保留單號與流水編號，直到 <see cref="ReleaseShipmentInbound"/> 放開為止，避免同一執行個體同時處理重複請求。
    /// </summary>
    /// <param name="trackingNo">單號。</param>
    /// <param name="seqNo">流水編號。</param>
    /// <returns>保留成功時回傳 null；單號或流水編號正在處理中時回傳失敗結果。</returns>
    private static ServiceResult? TryReserveShipmentInbound(string trackingNo, string seqNo)
    {
        lock (ProcessingShipmentInboundLock)
        {
            if (ProcessingShipmentInboundTrackingNos.Contains(trackingNo))
            {
                return ServiceResult.Fail(
                    "TRACKING_NO_PROCESSING",
                    "此單號正在處理中，請稍候再送出",
                    StatusCodes.Status409Conflict);
            }

            if (ProcessingShipmentInboundSeqNos.Contains(seqNo))
            {
                return ServiceResult.Fail(
                    "SEQ_NO_PROCESSING",
                    "此流水編號正在處理中，請稍候再送出",
                    StatusCodes.Status409Conflict);
            }

            ProcessingShipmentInboundTrackingNos.Add(trackingNo);
            ProcessingShipmentInboundSeqNos.Add(seqNo);
            return null;
        }
    }

    /// <summary>
    /// 放開已保留的單號與流水編號。
    /// </summary>
    /// <param name="trackingNo">單號。</param>
    /// <param name="seqNo">流水編號。</param>
    private static void ReleaseShipmentInbound(string trackingNo, string seqNo)
    {
        lock (ProcessingShipmentInboundLock)
        {
            ProcessingShipmentInboundTrackingNos.Remove(trackingNo);
            ProcessingShipmentInboundSeqNos.Remove(seqNo);
        }
    }

    /// <summary>
    /// 檢查是否已寫入內容完全相同且尚未出庫的入庫資料，用於判斷 PDT 逾時後的重送。
    /// </summary>
    /// <param name="inbound">本次請求的入庫資料。</param>
    /// <returns>除入庫時間外內容皆相同時回傳 true，否則回傳 false。</returns>
    private async Task<bool> IsSameShipmentInboundAsync(ShipmentInboundEntity inbound)
    {
        try
        {
            return await _jetfDbContext.ShipmentInbounds
                .AsNoTracking()
                .AnyAsync(entity =>
                    entity.SeqNo == inbound.SeqNo
                    && entity.TrackingNo == inbound.TrackingNo
                    && entity.LocationCode == inbound.LocationCode
                    && entity.SourceType == inbound.SourceType
                    && (entity.ReturnTrackingNo ?? string.Empty) == inbound.ReturnTrackingNo
                    && entity.Size == inbound.Size
                    && entity.UploadOpe == inbound.UploadOpe
                    && !entity.OutboundDate.HasValue);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "檢查重送入庫資料失敗，TrackingNo: {TrackingNo}, SeqNo: {SeqNo}",
                inbound.TrackingNo,
                inbound.SeqNo);
            throw;
        }
    }

    /// <summary>
    /// 檢查入庫流水編號是否重複。
    /// </summary>
    /// <param name="seqNo">流水編號。</param>
    /// <returns>存在相同流水編號時回傳 true，否則回傳 false。</returns>
    private async Task<bool> IsDuplicateShipmentInboundSeqNoAsync(string seqNo)
    {
        try
        {
            return await _jetfDbContext.ShipmentInbounds
                .AsNoTracking()
                .AnyAsync(
                    entity => entity.SeqNo == seqNo);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "檢查入庫流水編號重複失敗，SeqNo: {SeqNo}", seqNo);
            throw;
        }
    }

    private static int? GetExpectedTrackingNoLength(ShipmentInboundSourceType sourceType)
    {
        return sourceType switch
        {
            ShipmentInboundSourceType.Hct => 10,
            ShipmentInboundSourceType.TCat => 12,
            ShipmentInboundSourceType.SevenEleven => 8,
            ShipmentInboundSourceType.Hilife => 18,
            ShipmentInboundSourceType.OK => 11,
            ShipmentInboundSourceType.Family => 11,
            ShipmentInboundSourceType.Yto => 12,
            ShipmentInboundSourceType.Ktj => 11,
            ShipmentInboundSourceType.ShopeeSite => 14,
            _ => null
        };
    }

    private async Task AddLocationEditHistoryAsync(
        int shipmentInboundId,
        string oldLocationCode,
        string newLocationCode,
        string editUser)
    {
        await _jetfDbContext.ShipmentInboundEditHistories.AddAsync(
            new ShipmentInboundEditHistoryEntity
            {
                ShipmentInboundId = shipmentInboundId,
                FieldName = LocationFieldName,
                OldValue = oldLocationCode,
                NewValue = newLocationCode,
                EditTime = DateTime.Now,
                EditUser = editUser
            });
    }

    private static string NormalizeLocationCode(string locationCode)
    {
        return locationCode.Trim().ToUpperInvariant();
    }

    private async Task<PhotoSaveResult> SaveExceptionPhotoAsync(string photoBase64)
    {
        try
        {
            if (!HasValidPhotoSftpConfiguration())
            {
                _logger.LogError("異常件照片 SFTP 設定不完整");
                return PhotoSaveResult.Fail(
                    "PHOTO_SFTP_NOT_CONFIGURED",
                    "異常件照片上傳設定不完整",
                    StatusCodes.Status500InternalServerError);
            }

            var normalizedPhotoBase64 = NormalizePhotoBase64(photoBase64);
            if (string.IsNullOrWhiteSpace(normalizedPhotoBase64))
            {
                return PhotoSaveResult.Fail("INVALID_PHOTO", "照片為必填");
            }

            byte[] photoBytes;
            try
            {
                photoBytes = Convert.FromBase64String(normalizedPhotoBase64);
            }
            catch (FormatException exception)
            {
                _logger.LogWarning(exception, "異常件照片格式不正確");
                return PhotoSaveResult.Fail("INVALID_PHOTO", "照片格式不正確");
            }

            var now = DateTime.Now;
            var remoteDirectory = BuildExceptionPhotoRemoteDirectory(now);
            var remoteFilePath = $"{remoteDirectory}/{BuildExceptionPhotoFileName(now)}";

            await Task.Run(() =>
            {
                using var sftpClient = new SftpClient(
                    _shipmentInboundPhotoSftpOptions.Host,
                    _shipmentInboundPhotoSftpOptions.Port,
                    _shipmentInboundPhotoSftpOptions.Username,
                    _shipmentInboundPhotoSftpOptions.Password);

                sftpClient.Connect();
                EnsureRemoteDirectoryExists(sftpClient, remoteDirectory);

                using var photoStream = new MemoryStream(photoBytes, writable: false);
                sftpClient.UploadFile(photoStream, remoteFilePath);

                if (sftpClient.IsConnected)
                {
                    sftpClient.Disconnect();
                }
            });

            return PhotoSaveResult.Success(BuildExceptionPhotoUri(remoteFilePath));
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "儲存異常件照片失敗");
            return PhotoSaveResult.Fail(
                "PHOTO_SAVE_FAILED",
                "異常件照片儲存失敗",
                StatusCodes.Status500InternalServerError);
        }
    }

    private static string NormalizePhotoBase64(string photoBase64)
    {
        var trimmedPhoto = photoBase64.Trim();
        var commaIndex = trimmedPhoto.IndexOf(',');
        return commaIndex >= 0 ? trimmedPhoto[(commaIndex + 1)..] : trimmedPhoto;
    }

    private bool HasValidPhotoSftpConfiguration()
    {
        return !string.IsNullOrWhiteSpace(_shipmentInboundPhotoSftpOptions.Host)
            && _shipmentInboundPhotoSftpOptions.Port > 0
            && !string.IsNullOrWhiteSpace(_shipmentInboundPhotoSftpOptions.Username)
            && !string.IsNullOrWhiteSpace(_shipmentInboundPhotoSftpOptions.Password)
            && !string.IsNullOrWhiteSpace(_shipmentInboundPhotoSftpOptions.RootDirectory);
    }

    private string BuildExceptionPhotoRemoteDirectory(DateTime timestamp)
    {
        var normalizedRootDirectory = NormalizeRemotePath(_shipmentInboundPhotoSftpOptions.RootDirectory);
        return $"{normalizedRootDirectory}/{timestamp:yyyyMMdd}";
    }

    private string BuildExceptionPhotoUri(string remoteFilePath)
    {
        return $"sftp://{_shipmentInboundPhotoSftpOptions.Host}:{_shipmentInboundPhotoSftpOptions.Port}{NormalizeRemotePath(remoteFilePath)}";
    }

    private static string BuildExceptionPhotoFileName(DateTime timestamp)
    {
        return $"{timestamp.ToString("yyyyMMddHHmmssfff", CultureInfo.InvariantCulture)}_{Guid.NewGuid():N}.jpg";
    }

    private static string NormalizeRemotePath(string path)
    {
        var normalizedPath = path.Trim().Replace('\\', '/').Trim('/');
        return string.IsNullOrWhiteSpace(normalizedPath)
            ? "/"
            : $"/{normalizedPath}";
    }

    private static void EnsureRemoteDirectoryExists(SftpClient sftpClient, string remoteDirectory)
    {
        var normalizedDirectory = NormalizeRemotePath(remoteDirectory);
        var pathSegments = normalizedDirectory
            .Split('/', StringSplitOptions.RemoveEmptyEntries);

        var currentPath = string.Empty;
        foreach (var pathSegment in pathSegments)
        {
            currentPath = string.IsNullOrEmpty(currentPath)
                ? $"/{pathSegment}"
                : $"{currentPath}/{pathSegment}";

            if (!sftpClient.Exists(currentPath))
            {
                sftpClient.CreateDirectory(currentPath);
            }
        }
    }

    private sealed class PhotoSaveResult
    {
        public bool IsSuccess { get; init; }

        public string PhotoPath { get; init; } = string.Empty;

        public string ErrorCode { get; init; } = string.Empty;

        public string Message { get; init; } = string.Empty;

        public int Code { get; init; } = StatusCodes.Status200OK;

        public static PhotoSaveResult Success(string photoPath)
        {
            return new PhotoSaveResult
            {
                IsSuccess = true,
                PhotoPath = photoPath
            };
        }

        public static PhotoSaveResult Fail(
            string errorCode,
            string message,
            int code = StatusCodes.Status400BadRequest)
        {
            return new PhotoSaveResult
            {
                IsSuccess = false,
                ErrorCode = errorCode,
                Message = message,
                Code = code
            };
        }
    }
}
