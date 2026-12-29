using Dapper;
using NLog;
using Service.Data;
using Service.Models;
using System;

namespace Service.Services
{
    /// <summary>
    /// 寫入貨況相關的查詢紀錄（LOG_CARGO_STATUS）。貨況查詢、稅金查詢、稅單與簽收單共用。
    /// </summary>
    public class CargoStatusLogService
    {
        /// <summary>查看貨況或稅金明細。</summary>
        public const string CargoSearch = "貨況查詢";

        /// <summary>查看稅單 PDF。</summary>
        public const string TaxPdf = "稅單查詢";

        /// <summary>查看簽收單圖片。</summary>
        public const string SignReceipt = "簽收單查詢";

        /// <summary>最多等待的秒數；資料表被鎖住時放棄紀錄，不讓使用者等待。</summary>
        private const int TimeoutSeconds = 3;

        private static readonly Logger Logger = LogManager.GetCurrentClassLogger();

        private readonly JetfConnectionFactory _connections;
        private readonly ICurrentUser _currentUser;

        /// <summary>
        /// 建立查詢紀錄服務。
        /// </summary>
        /// <param name="connections">資料庫連線；每次寫入使用獨立連線，不受呼叫端的交易或隔離層級影響。</param>
        /// <param name="currentUser">目前登入者資訊。</param>
        public CargoStatusLogService(JetfConnectionFactory connections, ICurrentUser currentUser)
        {
            _connections = connections;
            _currentUser = currentUser;
        }

        /// <summary>
        /// 以目前登入者寫入一筆查詢紀錄；寫入失敗只記錄錯誤，不影響使用者查詢。
        /// </summary>
        /// <param name="number">查詢的號碼：物流貨號或稅單編號。</param>
        /// <param name="remark">查詢種類，使用本類別的常數。</param>
        /// <param name="clientIp">查詢來源 IP。</param>
        public void Write(string number, string remark, string clientIp)
        {
            const string sql = @"
                INSERT [jetf].[dbo].[LOG_CARGO_STATUS]([DLV_INV],[SEARCH_TIME],[REMARK],[USER_ID],[USER_IP])
                VALUES(@Dlv_Inv, @Search_Time, @Remark, @User_Id, @User_Ip)";

            try
            {
                using (var connection = _connections.CreateConnection())
                {
                    connection.Execute(sql, CreateModel(number, remark, _currentUser.UserId, clientIp, DateTime.Now), commandTimeout: TimeoutSeconds);
                }
            }
            catch (Exception ex)
            {
                Logger.Error(ex, "新增貨況查詢記錄時發生錯誤");
            }
        }

        /// <summary>組出一筆紀錄，查詢時間固定為 yyyy-MM-dd HH:mm:ss。</summary>
        internal static LogCargoStatusModel CreateModel(string number, string remark, string userId, string clientIp, DateTime time)
        {
            return new LogCargoStatusModel
            {
                Dlv_Inv = number,
                Search_Time = time.ToString("yyyy-MM-dd HH:mm:ss"),
                Remark = remark,
                User_Id = userId,
                User_Ip = clientIp
            };
        }
    }
}
