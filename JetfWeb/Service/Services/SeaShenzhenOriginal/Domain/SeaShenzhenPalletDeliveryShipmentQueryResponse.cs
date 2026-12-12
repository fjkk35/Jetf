using System.Collections.Generic;

namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 貨件轉棧板配送查詢結果。
    /// </summary>
    public class SeaShenzhenPalletDeliveryShipmentQueryResponse
    {
        /// <summary>
        /// 查詢總筆數。
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// 當前頁列資料。
        /// </summary>
        public List<SeaShenzhenPalletDeliveryShipmentRow> Data { get; set; }
    }
}
