namespace Service.Services.SeaShenzhenBill.Domain
{
    /// <summary>
    /// 計算新遞帳單需要的新遞託運資料。
    /// </summary>
    public sealed class SeaShenzhenBillShipment
    {
        /// <summary>
        /// 託運單號。
        /// </summary>
        public string JetfSerial { get; set; }

        /// <summary>
        /// 新遞提供的重量。
        /// </summary>
        public decimal Gw { get; set; }

        /// <summary>
        /// 新遞提供的材積。
        /// </summary>
        public decimal? Volume { get; set; }
    }
}
