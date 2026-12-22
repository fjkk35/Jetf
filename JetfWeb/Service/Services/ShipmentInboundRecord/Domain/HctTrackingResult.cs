using System.Collections.Generic;

namespace Service.Services.ShipmentInboundRecord.Domain
{
    /// <summary>
    /// 新竹物流單一貨號的貨況查詢結果
    /// </summary>
    public class HctTrackingResult
    {
        /// <summary>
        /// 貨號
        /// </summary>
        public string TrackingNo { get; set; }

        /// <summary>
        /// 貨況清單，依新竹物流回傳的順序排列，查無貨況時為空清單
        /// </summary>
        public List<HctTrackingStatus> Statuses { get; set; } = new List<HctTrackingStatus>();
    }
}
