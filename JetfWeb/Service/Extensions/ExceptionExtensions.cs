using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using System;

namespace Service.Extensions
{
    /// <summary>把例外轉成可以顯示給使用者的訊息。</summary>
    public static class ExceptionExtensions
    {
        /// <summary>資料庫逾時顯示的訊息。</summary>
        public const string DatabaseBusyMessage = "資料庫忙碌，請稍後再試";

        /// <summary>SqlClient 逾時的錯誤代碼。</summary>
        private const int TimeoutNumber = -2;

        /// <summary>
        /// 資料庫逾時顯示固定的中文訊息；Entity Framework 儲存失敗的外層訊息只有「請參閱內部例外」，改用實際原因；其他維持原訊息。
        /// </summary>
        public static string GetUserMessage(this Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                if (current is SqlException { Number: TimeoutNumber }) return DatabaseBusyMessage;
            }

            return exception is DbUpdateException ? exception.GetBaseException().Message : exception.Message;
        }
    }
}
