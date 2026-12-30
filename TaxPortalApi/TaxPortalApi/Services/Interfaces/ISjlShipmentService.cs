using TaxPortalApi.Models.SjlShipment;

namespace TaxPortalApi.Services.Interfaces;

/// <summary>
/// 捷利收退貨通知與貨件回倉處理服務。
/// </summary>
public interface ISjlShipmentService
{
    /// <summary>
    /// 新增新竹物流收退貨通知。
    /// </summary>
    /// <param name="request">收退貨資料。</param>
    Task CreateReturnNoticeAsync(SjlReturnNoticeRequest request);

    /// <summary>
    /// 將貨件回倉資料的處理方式更新為開新單號重出（新竹物流）。
    /// </summary>
    /// <param name="request">單號與重出資料。</param>
    /// <returns>更新後的倉租費。</returns>
    Task<SjlProcessResponse> ReissueAsync(SjlReissueRequest request);

    /// <summary>
    /// 將貨件回倉資料的處理方式更新為銷毀。
    /// </summary>
    /// <param name="request">單號與備註。</param>
    /// <returns>更新後的倉租費。</returns>
    Task<SjlProcessResponse> DestroyAsync(SjlDestroyRequest request);
}
