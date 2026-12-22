using System;

namespace Service.Services.ShipmentInboundRecord.Domain
{
    /// <summary>
    /// 新竹物流單筆貨況
    /// </summary>
    public class HctTrackingStatus
    {
        /// <summary>
        /// 作業時間，格式無法辨識時為 null
        /// </summary>
        public DateTime? WorkTime { get; set; }

        /// <summary>
        /// 狀態分類，HCT 實際回傳的文字（例如順利送達）與文件對應表（配達）不同，程式判斷請使用 StatusCode
        /// </summary>
        public string Category { get; set; }

        /// <summary>
        /// 貨物狀況說明
        /// </summary>
        public string Status { get; set; }

        /// <summary>
        /// 貨況代碼，對應 <see cref="Service.EnumTax.HctTrackingStatusCode"/> 的成員名稱
        /// </summary>
        public string StatusCode { get; set; }
    }
}
