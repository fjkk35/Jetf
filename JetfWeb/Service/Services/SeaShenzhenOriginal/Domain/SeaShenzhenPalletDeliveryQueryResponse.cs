using System.Collections.Generic;

namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 轉棧板配送輸入紀錄查詢結果。
    /// </summary>
    public class SeaShenzhenPalletDeliveryQueryResponse
    {
        /// <summary>
        /// 查詢總筆數。
        /// </summary>
        public int TotalCount { get; set; }

        /// <summary>
        /// 當前頁列資料。
        /// </summary>
        public List<SeaShenzhenPalletDeliveryQueryRow> Data { get; set; }
    }
}
