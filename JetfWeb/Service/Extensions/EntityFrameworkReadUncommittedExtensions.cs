using System;
using System.Data;
using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

namespace Service.Data
{
    /// <summary>
    /// 提供 EF Core 不等待其他作業鎖定的查詢方式。
    /// </summary>
    public static class EntityFrameworkReadUncommittedExtensions
    {
        /// <summary>
        /// 執行期間的查詢可讀取未認可的資料，不會被其他作業的寫入擋住。只用於查看資料的畫面，不可用於計算金額或寫入前的檢查。
        /// </summary>
        /// <param name="context">使用 SQL Server 的資料庫上下文。若連線原本已開啟，結束後會保持開啟。</param>
        /// <param name="query">只查詢、不寫入的工作。</param>
        /// <returns>查詢結果。</returns>
        public static T RunReadUncommitted<T>(this DbContext context, Func<T> query)
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (context.Database.CurrentTransaction != null)
            {
                throw new InvalidOperationException("交易期間不可改為讀取未認可的資料。");
            }

            return RunReadUncommitted(context.Database.GetDbConnection(), query);
        }

        /// <summary>
        /// 隔離層級設定在連線上，執行期間須保持同一條連線開啟，結束時一定要還原：
        /// 連線放回共用池後不保證會重設，下一個使用的功能可能因此讀到未認可的資料。
        /// </summary>
        internal static T RunReadUncommitted<T>(DbConnection connection, Func<T> query)
        {
            if (query == null)
            {
                throw new ArgumentNullException(nameof(query));
            }

            var shouldClose = connection.State == ConnectionState.Closed;
            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                SetIsolationLevel(connection, "READ UNCOMMITTED");
                return query();
            }
            finally
            {
                try
                {
                    Restore(connection);
                }
                finally
                {
                    if (shouldClose)
                    {
                        connection.Close();
                    }
                }
            }
        }

        private static void Restore(DbConnection connection)
        {
            // 已中斷的連線不會再被使用，不需要還原。
            if (connection.State != ConnectionState.Open)
            {
                return;
            }

            try
            {
                SetIsolationLevel(connection, "READ COMMITTED");
            }
            catch
            {
                // 無法還原的連線不可放回共用池。
                if (connection is SqlConnection sqlConnection)
                {
                    SqlConnection.ClearPool(sqlConnection);
                }

                throw;
            }
        }

        private static void SetIsolationLevel(DbConnection connection, string level)
        {
            using (var command = connection.CreateCommand())
            {
                command.CommandText = $"SET TRANSACTION ISOLATION LEVEL {level}";
                command.ExecuteNonQuery();
            }
        }
    }
}
