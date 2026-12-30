using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TaxPortalApi.Infrastructure.Security;
using TaxPortalApi.Models.Common;
using TaxPortalApi.Models.SjlShipment;
using TaxPortalApi.Services.Interfaces;

namespace TaxPortalApi.Controllers;

/// <summary>
/// 捷利貨件回倉
/// </summary>
/// <remarks>
/// 使用 HMAC-SHA256 簽章驗證，不需 JWT，簽章規則見 <see cref="SjlSignatureFilter"/>。
/// </remarks>
[ApiController]
[AllowAnonymous]
[TypeFilter<SjlSignatureFilter>]
[Route("api/[controller]")]
[Consumes("application/json")]
[Produces("application/json")]
[ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
[ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
[ProducesResponseType(typeof(ApiResponse), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
[ProducesResponseType(typeof(ApiResponse), StatusCodes.Status500InternalServerError)]
[ProducesResponseType(typeof(ApiResponse), StatusCodes.Status503ServiceUnavailable)]
public sealed class SjlShipmentController(ISjlShipmentService sjlShipmentService) : ControllerBase
{
    /// <summary>
    /// 通知新竹物流收退貨。
    /// </summary>
    /// <remarks>
    /// 簽章原文為 {X-Timestamp}\n/api/SjlShipment/return-notice\n{原始 Request Body}。
    /// 同一退貨物流貨號只能通知一次，重複時回傳 409「資料重複」且不寫入。
    /// </remarks>
    /// <param name="request">收退貨資料。</param>
    /// <returns>處理結果。</returns>
    [HttpPost("return-notice")]
    public async Task<ActionResult<ApiResponse>> CreateReturnNotice([FromBody] SjlReturnNoticeRequest request)
    {
        await sjlShipmentService.CreateReturnNoticeAsync(request);
        return Ok(ApiResponse.Ok());
    }

    /// <summary>
    /// 開新單號重出（新竹物流）。
    /// </summary>
    /// <remarks>
    /// 簽章原文為 {X-Timestamp}\n/api/SjlShipment/reissue\n{原始 Request Body}。
    /// 直接更新貨件回倉處理資料；尚未入庫或不是捷利的貨件回傳 404，已出庫時回傳 409。客服正在編輯時仍會更新。重出運費、手續費與倉租費由系統計算。
    /// </remarks>
    /// <param name="request">單號與重出資料。</param>
    /// <returns>更新後的倉租費。</returns>
    [HttpPost("reissue")]
    [ProducesResponseType(typeof(ApiResponse<SjlProcessResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SjlProcessResponse>>> Reissue([FromBody] SjlReissueRequest request)
    {
        var result = await sjlShipmentService.ReissueAsync(request);
        return Ok(ApiResponse<SjlProcessResponse>.Ok(result));
    }

    /// <summary>
    /// 銷毀。
    /// </summary>
    /// <remarks>
    /// 簽章原文為 {X-Timestamp}\n/api/SjlShipment/destroy\n{原始 Request Body}。
    /// 直接更新貨件回倉處理資料；尚未入庫或不是捷利的貨件回傳 404，已出庫時回傳 409。客服正在編輯時仍會更新。
    /// </remarks>
    /// <param name="request">單號與備註。</param>
    /// <returns>更新後的倉租費。</returns>
    [HttpPost("destroy")]
    [ProducesResponseType(typeof(ApiResponse<SjlProcessResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<SjlProcessResponse>>> Destroy([FromBody] SjlDestroyRequest request)
    {
        var result = await sjlShipmentService.DestroyAsync(request);
        return Ok(ApiResponse<SjlProcessResponse>.Ok(result));
    }
}
