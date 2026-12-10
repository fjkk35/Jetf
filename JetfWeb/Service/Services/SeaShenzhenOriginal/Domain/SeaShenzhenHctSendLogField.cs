namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 傳送新竹物流資料的單一欄位。
    /// </summary>
    public class SeaShenzhenHctSendLogField
    {
        /// <summary>
        /// HCT 欄位名稱。
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 欄位中文說明。
        /// </summary>
        public string Label { get; set; }

        /// <summary>
        /// 欄位值。
        /// </summary>
        public string Value { get; set; }
    }
}
