using System;

namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 轉棧板配送輸入紀錄查詢列資料。
    /// </summary>
    public class SeaShenzhenPalletDeliveryQueryRow
    {
        /// <summary>
        /// 主鍵。
        /// </summary>
        public int Id { get; set; }

        /// <summary>
        /// 派送單號。
        /// </summary>
        public string JetfSerial { get; set; }

        /// <summary>
        /// 新竹物流棧板費。
        /// </summary>
        public int HctPalletFee { get; set; }

        /// <summary>
        /// 新遞同意棧板費。
        /// </summary>
        public int ShenzhenAgreedPalletFee { get; set; }

        /// <summary>
        /// 新竹代收金額。
        /// </summary>
        public int Cod { get; set; }

        /// <summary>
        /// 輸入時間。
        /// </summary>
        public DateTime CreatedTime { get; set; }

        /// <summary>
        /// 輸入時間的顯示文字；由 CreatedTime 計算，查詢投影時不需指定，可直接在 SQL 端投影。
        /// </summary>
        public string CreatedTimeText => CreatedTime.ToString("yyyy-MM-dd HH:mm:ss");

        /// <summary>
        /// 輸入人員。
        /// </summary>
        public string CreatedUser { get; set; }

        /// <summary>
        /// 最後修改時間，未修改過為 null。
        /// </summary>
        public DateTime? UpdatedTime { get; set; }

        /// <summary>
        /// 修改時間的顯示文字；由 UpdatedTime 計算，未修改過為 null。
        /// </summary>
        public string UpdatedTimeText => UpdatedTime?.ToString("yyyy-MM-dd HH:mm:ss");

        /// <summary>
        /// 最後修改人員，未修改過為 null。
        /// </summary>
        public string UpdatedUser { get; set; }
    }
}
