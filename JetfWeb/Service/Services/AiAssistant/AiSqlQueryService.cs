using NLog;
using Service.Models.AiAssistant;
using System;
using System.Data;
using Microsoft.Data.SqlClient;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// 執行 AI 助手產生的 SELECT 查詢或唯讀預存程序。
    /// 執行前先通過 <see cref="AiSqlQueryValidator"/> 檢查，並且一律在交易中執行後回滾，
    /// 即使檢查有遺漏也不會留下任何異動。每次執行都會記錄使用者與 SQL。
    /// </summary>
    public class AiSqlQueryService
    {
        /// <summary>
        /// 回傳給 AI 的最多筆數。
        /// </summary>
        public const int MaxRows = 20;

        private const int CommandTimeoutSeconds = 30;
        private const int MaxCellLength = 200;
        private const int MaxResultCharacters = 40000;
        private static readonly Logger Logger = LogManager.GetLogger(AiAssistantService.LoggerName);

        private readonly AiAssistantOptions _options;

        /// <summary>
        /// 建立查詢執行服務。
        /// </summary>
        /// <param name="options">AI 助手設定，包含查詢用的連線字串。</param>
        public AiSqlQueryService(AiAssistantOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
        }

        /// <summary>
        /// 執行 SELECT 查詢並回傳前幾筆結果。SQL 未通過檢查時擲出 <see cref="InvalidOperationException"/>。
        /// </summary>
        /// <param name="sql">要執行的 SELECT 查詢。</param>
        /// <param name="access">提問帳號可以使用的範圍。</param>
        /// <param name="userId">提問的使用者帳號，用於稽核記錄。</param>
        /// <param name="cancellationToken">取消權杖。</param>
        public async Task<AiQueryResult> ExecuteAsync(string sql, AiKnowledgeAccess access, string userId, CancellationToken cancellationToken)
        {
            var validation = AiSqlQueryValidator.Validate(sql, access);
            if (validation.Error != null)
            {
                Logger.Warn($"SQL_Result - [{userId}] 拒絕 | 原因={validation.Error}");
                throw new InvalidOperationException(validation.Error);
            }

            var result = new AiQueryResult
            {
                ContainsPersonalData = validation.ContainsPersonalData,
                PersonalColumns = validation.PersonalColumns
            };
            var stopwatch = Stopwatch.StartNew();
            try
            {
                using (var connection = new SqlConnection(_options.QueryConnectionString))
                {
                    await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

                    // 讀取未認可資料，避免查詢鎖住正在作業的業務資料表。
                    using (var transaction = connection.BeginTransaction(IsolationLevel.ReadUncommitted))
                    using (var command = new SqlCommand(sql, connection, transaction) { CommandTimeout = CommandTimeoutSeconds })
                    {
                        await ReadRowsAsync(command, result, cancellationToken).ConfigureAwait(false);
                        transaction.Rollback();
                    }
                }
            }
            catch (SqlException ex) when (ex.Number == -2)
            {
                Logger.Warn($"SQL_Result - [{userId}] 逾時 | cost: {stopwatch.ElapsedMilliseconds}ms");
                throw new InvalidOperationException($"查詢超過 {CommandTimeoutSeconds} 秒逾時，請加上能用到索引的條件或縮小範圍。", ex);
            }
            catch (SqlException ex)
            {
                Logger.Warn($"SQL_Result - [{userId}] 錯誤 | cost: {stopwatch.ElapsedMilliseconds}ms | 錯誤={ex.Message}");
                throw new InvalidOperationException($"SQL 執行錯誤：{ex.Message}", ex);
            }

            // 依實際輸出的欄位名稱再檢查一次個資，涵蓋預存程序與檢查時無法得知的輸出欄位。
            var outputPersonalColumns = result.Columns.Where(AiPersonalData.IsPersonalColumn).ToList();
            if (outputPersonalColumns.Count > 0)
            {
                result.ContainsPersonalData = true;
                result.PersonalColumns = result.PersonalColumns.Union(outputPersonalColumns, StringComparer.OrdinalIgnoreCase).ToList();
            }

            result.ElapsedMilliseconds = stopwatch.ElapsedMilliseconds;
            Logger.Info($"SQL_Result - [{userId}] 成功 | cost: {result.ElapsedMilliseconds}ms | 筆數={result.Rows.Count} | 截斷={result.IsTruncated} | 含個資={result.ContainsPersonalData}");
            return result;
        }

        private static async Task ReadRowsAsync(SqlCommand command, AiQueryResult result, CancellationToken cancellationToken)
        {
            var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleResult, cancellationToken).ConfigureAwait(false);
            try
            {
                result.Columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
                var characters = 0;
                while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    if (result.Rows.Count >= MaxRows || characters >= MaxResultCharacters)
                    {
                        result.IsTruncated = true;
                        // 不再讀取剩下的資料列，避免大量結果拖慢回應。
                        command.Cancel();
                        break;
                    }

                    var row = new string[reader.FieldCount];
                    for (var i = 0; i < reader.FieldCount; i++)
                    {
                        row[i] = FormatValue(reader.GetValue(i));
                        characters += row[i].Length + 1;
                    }

                    result.Rows.Add(row);
                }
            }
            finally
            {
                try
                {
                    reader.Dispose();
                }
                catch (SqlException)
                {
                    // 取消查詢後關閉讀取器會收到「使用者取消作業」，已取得的資料不受影響。
                }
            }
        }

        private static string FormatValue(object value)
        {
            switch (value)
            {
                case null:
                case DBNull _:
                    return "NULL";
                case DateTime dateTime:
                    return dateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                case byte[] bytes:
                    return $"(binary {bytes.Length} bytes)";
                case IFormattable formattable:
                    return formattable.ToString(null, CultureInfo.InvariantCulture);
                default:
                    var text = new StringBuilder(Convert.ToString(value, CultureInfo.InvariantCulture))
                        .Replace('\t', ' ')
                        .Replace('\r', ' ')
                        .Replace('\n', ' ')
                        .ToString();
                    return text.Length <= MaxCellLength ? text : $"{text.Substring(0, MaxCellLength)}…";
            }
        }
    }
}
