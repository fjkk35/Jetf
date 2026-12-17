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
        /// 分號；上傳補列資料為上傳檔袋號，查詢明細為分提單號。
        /// </summary>
        public string Hwb { get; set; }

        /// <summary>
        /// 一分號多件之分號；非一分號多件時為空白。
        /// </summary>
        public string MultiPieceHwb { get; set; }

        /// <summary>
        /// 用於比對的單號：一分號多件以一分號比對，否則以分號比對。
        /// </summary>
        public string ComparisonNumber
        {
            get { return string.IsNullOrEmpty(MultiPieceHwb) ? Hwb : MultiPieceHwb; }
        }

        /// <summary>
        /// 以逗號分隔的錯單類別。
        /// </summary>
        public string ErrorReasons { get; set; }
    }
}
