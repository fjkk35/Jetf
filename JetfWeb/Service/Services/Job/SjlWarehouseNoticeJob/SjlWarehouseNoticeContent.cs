using Newtonsoft.Json;
using Service.Data;
using Service.EnumTax;
using Service.Services.Job.SjlWarehouseNoticeJob.Domain;
using Service.Services.ShipmentInboundCommon;
using System;
using System.Globalization;
using System.Linq;

namespace Service.Services.Job.SjlWarehouseNoticeJob
{
    /// <summary>
    /// 依捷利的規定檢查通知，並以通知的欄位組成傳送內容。每次傳送前執行，更正欄位後重送會使用新的值。
    /// </summary>
    internal static class SjlWarehouseNoticeContent
    {
        /// <summary>捷利的單號長度上限。</summary>
        private const int TrackingNoMaxLength = 50;

        /// <summary>捷利的出庫狀態：重出給收件人。</summary>
        private const string ShippedStatus = "出貨";

        /// <summary>捷利的出庫狀態：銷毀。</summary>
        private const string DestroyedStatus = "銷毀";

        /// <summary>捷利接受的尺寸。</summary>
        private static readonly string[] PackageSizes = { "大", "中", "小" };

        /// <summary>沒有值的欄位不送出。</summary>
        private static readonly JsonSerializerSettings JsonSettings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore };

        /// <summary>
        /// 檢查通知是否可以傳送。
        /// </summary>
        /// <param name="notice">要傳送的通知。</param>
        /// <returns>無法傳送的原因；可以傳送時為 null。</returns>
        internal static string Validate(SjlWarehouseNoticeEntity notice)
        {
            if (string.IsNullOrWhiteSpace(notice.TrackingNo))
            {
                return "沒有原物流貨號";
            }

            if (string.IsNullOrWhiteSpace(notice.ReturnTrackingNo))
            {
                return "沒有退貨單號";
            }

            var trackingNos = new[] { notice.TrackingNo, notice.ReturnTrackingNo, notice.OutboundTrackingNo };
            if (trackingNos.Any(trackingNo => trackingNo?.Length > TrackingNoMaxLength))
            {
                return $"貨號超過 {TrackingNoMaxLength} 個字元";
            }

            var outboundStatus = GetOutboundStatus(notice);
            switch (notice.NoticeType)
            {
                case SjlWarehouseNoticeType.Inbound:
                    return PackageSizes.Contains(notice.Size) ? null : "尺寸不是大、中、小";
                case SjlWarehouseNoticeType.Outbound when outboundStatus == ShippedStatus:
                    return string.IsNullOrWhiteSpace(notice.OutboundTrackingNo) ? "出貨沒有重出單號" : null;
                case SjlWarehouseNoticeType.Outbound:
                    return outboundStatus == DestroyedStatus ? null : "倉庫狀態不是已出庫或已銷毀，捷利沒有對應的出庫狀態";
                case SjlWarehouseNoticeType.CancelOutbound:
                    return outboundStatus == DestroyedStatus ? "捷利 API 不能取消銷毀，請人工通知捷利" : null;
                default:
                    return null;
            }
        }

        /// <summary>
        /// 依通知種類組成對應 API 的傳送內容。
        /// </summary>
        /// <param name="notice">要傳送的通知。</param>
        /// <returns>JSON 文字。</returns>
        /// <exception cref="ArgumentOutOfRangeException">不支援的通知種類。</exception>
        internal static string ToJson(SjlWarehouseNoticeEntity notice)
        {
            // 三支 API 共同的欄位。
            var request = new SjlWarehouseNoticeRequest
            {
                InboundDate = FormatDate(notice.InboundDate),
                OriginalTrackingNo = notice.TrackingNo,
                ReturnTrackingNo = notice.ReturnTrackingNo,
                OperatedAt = $"{notice.OperatedAt.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture)}+08:00"
            };

            switch (notice.NoticeType)
            {
                case SjlWarehouseNoticeType.Inbound:
                    request.PackageSize = notice.Size;
                    break;

                case SjlWarehouseNoticeType.Outbound:
                    request.OutboundDate = FormatDate(notice.OutboundDate);
                    request.OutboundStatus = GetOutboundStatus(notice);
                    if (request.OutboundStatus == ShippedStatus)
                    {
                        // 銷毀沒有重出單號，只有出貨要送。
                        request.ReissueTrackingNo = notice.OutboundTrackingNo;
                    }
                    break;

                case SjlWarehouseNoticeType.CancelOutbound:
                    request.ReissueTrackingNo = notice.OutboundTrackingNo;
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(notice), notice.NoticeType, "不支援的通知種類");
            }

            return JsonConvert.SerializeObject(request, JsonSettings);
        }

        /// <summary>
        /// 將倉庫處理狀態轉成捷利的出庫狀態。
        /// </summary>
        /// <param name="notice">通知。</param>
        /// <returns>出貨或銷毀；捷利沒有對應的狀態時為 null。</returns>
        private static string GetOutboundStatus(SjlWarehouseNoticeEntity notice)
        {
            switch (notice.WarehouseProcessType)
            {
                case (byte)WarehouseProcessType.OutBound:
                    return ShippedStatus;
                case (byte)WarehouseProcessType.Disposed:
                    return DestroyedStatus;
                default:
                    return null;
            }
        }

        /// <summary>
        /// 轉成捷利的日期格式 yyyy-MM-dd。
        /// </summary>
        /// <param name="value">日期。</param>
        /// <returns>日期文字；沒有日期時為 null。</returns>
        private static string FormatDate(DateTime? value) => value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
