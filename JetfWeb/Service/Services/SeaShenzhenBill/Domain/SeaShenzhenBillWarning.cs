namespace Service.Services.SeaShenzhenBill.Domain
{
    /// <summary>
    /// 帳單已產生，但需要使用者確認的一筆請款明細。
    /// </summary>
    public sealed class SeaShenzhenBillWarning
    {
        /// <summary>
        /// 明細表號。
        /// </summary>
        public string JetfSerial { get; set; }

        /// <summary>
        /// 需要確認的原因。
        /// </summary>
        public string Reason { get; set; }
    }
}
