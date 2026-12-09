namespace Service.Services.AirMainComparison.Domain
{
    /// <summary>
    /// 待與 A03、B6F 上傳資料比對的未收單分號。
    /// </summary>
    public class AirMainUnreceivedHwbCandidate
    {
        /// <summary>
        /// 主號。
        /// </summary>
        public string Mwb { get; set; }

        /// <summary>
        /// 用於比對的分號。
        /// </summary>
        public string Hwb { get; set; }

        /// <summary>
        /// 以逗號分隔的錯單類別。
        /// </summary>
        public string ErrorReasons { get; set; }
    }
}
