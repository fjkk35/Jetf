using Anthropic.Helpers.Beta;
using Anthropic.Models.Beta.Messages;
using NLog;
using Service.Models.AiAssistant;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// AI 助手可呼叫的工具：讀知識文件、搜尋資料庫結構、查看資料表結構、查看程式物件原始碼、執行 SELECT 查詢。
    /// 每次提問建立一組，並記錄呼叫過程供畫面顯示。
    /// </summary>
    public sealed class AiAssistantTools
    {
        private const int DefinitionMaxLength = 30000;

        private const int SummaryMaxLength = 300;
        private const string SelectQueryToolName = "run_select_query";
        private static readonly Logger Logger = LogManager.GetLogger(AiAssistantService.LoggerName);

        private readonly AiSchemaService _schema;
        private readonly AiSqlQueryService _query;
        private readonly AiKnowledgeAccess _access;
        private readonly string _userId;
        private readonly AiPersonalDataMasker _masker;
        private readonly List<AiToolCallRecord> _calls = new List<AiToolCallRecord>();
        private readonly List<AiResultTable> _tables = new List<AiResultTable>();
        private readonly object _callsLock = new object();

        /// <summary>
        /// 建立一組工具。
        /// </summary>
        /// <param name="schema">資料庫結構查詢服務。</param>
        /// <param name="query">SELECT 查詢執行服務。</param>
        /// <param name="access">提問帳號可以使用的範圍。</param>
        /// <param name="userId">提問的使用者帳號，用於查詢稽核記錄。</param>
        /// <param name="masker">本次提問的個資遮罩，執行 SQL 前把代號換回實際值。</param>
        public AiAssistantTools(
            AiSchemaService schema,
            AiSqlQueryService query,
            AiKnowledgeAccess access,
            string userId,
            AiPersonalDataMasker masker)
        {
            _schema = schema ?? throw new ArgumentNullException(nameof(schema));
            _query = query ?? throw new ArgumentNullException(nameof(query));
            _access = access ?? throw new ArgumentNullException(nameof(access));
            _userId = userId;
            _masker = masker ?? throw new ArgumentNullException(nameof(masker));
        }

        /// <summary>
        /// 目前為止呼叫過的工具，依呼叫順序排列。摘要中的個資代號已換回原文，供畫面顯示。
        /// </summary>
        public List<AiToolCallRecord> Calls
        {
            get
            {
                lock (_callsLock)
                {
                    return _calls.ToList();
                }
            }
        }

        /// <summary>
        /// 含個資的查詢結果，直接顯示給使用者，未提供給 AI。
        /// </summary>
        public List<AiResultTable> Tables
        {
            get
            {
                lock (_callsLock)
                {
                    return _tables.ToList();
                }
            }
        }

        /// <summary>
        /// 建立交給 SDK 工具執行器的工具清單。
        /// </summary>
        public IReadOnlyList<IBetaRunnableTool> Create()
        {
            var databaseProperty = JsonSerializer.SerializeToElement(new
            {
                type = "string",
                @enum = AiSchemaService.Databases,
                description = "資料庫名稱"
            });

            var procedures = AiReadOnlyProcedures.Describe(name => _access.IsObjectAllowed(AiReadOnlyProcedures.Database, name));
            var procedureNote = procedures.Length == 0
                ? "預存程序一律拒絕。"
                : $"也可以單獨執行下列唯讀預存程序，參數只能是常數，例如 EXEC [jetf].[dbo].[預存程序名稱] @參數 = N'值'；其他預存程序一律拒絕：\n{procedures}";

            var tools = new List<IBetaRunnableTool>();
            if (_access.Documents.Count > 0)
            {
                // 參數限定為可讀的文件名稱；清單是空的時候不能建立這個工具。
                tools.Add(CreateTool(
                    "read_knowledge_doc",
                    "讀取一份知識文件的完整內容。文件整理了系統功能的資料規則、處理流程、相關資料表與常見問題。回答功能規則前先讀相關文件。",
                    new Dictionary<string, JsonElement>
                    {
                        ["name"] = JsonSerializer.SerializeToElement(new
                        {
                            type = "string",
                            @enum = _access.Documents.Select(document => document.Name).ToArray(),
                            description = "文件名稱"
                        })
                    },
                    new[] { "name" },
                    ReadKnowledgeDocAsync));
            }

            tools.AddRange(new[]
            {
                CreateTool(
                    "search_schema",
                    "以關鍵字搜尋資料表、檢視與欄位，比對名稱與中文說明。回傳符合的資料表與欄位清單（最多 60 筆）。只會搜尋 dbo 結構描述。",
                    new Dictionary<string, JsonElement>
                    {
                        ["keyword"] = JsonSerializer.SerializeToElement(new
                        {
                            type = "string",
                            description = "關鍵字，例如 FEE_MASTER、TAX、稅基、清關。一次一個詞效果最好。"
                        }),
                        ["database"] = databaseProperty
                    },
                    new[] { "keyword" },
                    SearchSchemaAsync),
                CreateTool(
                    "get_table_schema",
                    "取得一張資料表或檢視的完整結構：欄位名稱、型別、是否可為 NULL、主鍵、說明、索引與約略筆數。",
                    new Dictionary<string, JsonElement>
                    {
                        ["database"] = databaseProperty,
                        ["table"] = JsonSerializer.SerializeToElement(new
                        {
                            type = "string",
                            description = "資料表或檢視名稱，不含資料庫與結構描述，例如 FEE_MASTER"
                        })
                    },
                    new[] { "database", "table" },
                    GetTableSchemaAsync),
                CreateTool(
                    "get_object_definition",
                    "取得檢視、預存程序、函式或觸發程序的 T-SQL 原始碼，用來確認資料是怎麼產生或更新的。",
                    new Dictionary<string, JsonElement>
                    {
                        ["database"] = databaseProperty,
                        ["name"] = JsonSerializer.SerializeToElement(new
                        {
                            type = "string",
                            description = "物件名稱，不含資料庫與結構描述，例如 USP_Update_CainiaoTaxEdit"
                        })
                    },
                    new[] { "database", "name" },
                    GetObjectDefinitionAsync),
                CreateTool(
                    SelectQueryToolName,
                    $"執行一個 T-SQL SELECT 查詢並回傳結果（最多 {AiSqlQueryService.MaxRows} 筆，逾時 30 秒）。只接受單一 SELECT 陳述式；INSERT、UPDATE、DELETE、DDL、SELECT INTO、多個陳述式都會被拒絕。資料表請用 [資料庫].[dbo].[資料表] 完整名稱。大型資料表先用 get_table_schema 確認索引，條件要能用到索引並加上 TOP。只能查詢此帳號有權限的功能用到的資料表。\n{procedureNote}",
                    new Dictionary<string, JsonElement>
                    {
                        ["sql"] = JsonSerializer.SerializeToElement(new
                        {
                            type = "string",
                            description = "要執行的 SELECT 查詢"
                        })
                    },
                    new[] { "sql" },
                    RunSelectQueryAsync)
            });
            return tools;
        }

        private BetaRunnableTool CreateTool(
            string name,
            string description,
            Dictionary<string, JsonElement> properties,
            string[] required,
            Func<BetaToolUseBlock, CancellationToken, Task<string>> run)
        {
            return new BetaRunnableTool
            {
                Name = name,
                Definition = new BetaTool
                {
                    Name = name,
                    Description = description,
                    InputSchema = new InputSchema
                    {
                        Properties = properties,
                        Required = required
                    }
                },
                Run = async (toolUse, cancellationToken) =>
                {
                    var record = new AiToolCallRecord { Name = name, Summary = _masker.Unmask(DescribeInput(toolUse)) };
                    var stopwatch = Stopwatch.StartNew();
                    Logger.Info($"Tool_Request - [{_userId}] {name} | 參數={_masker.Unmask(FormatInputForLog(toolUse))}");
                    try
                    {
                        var text = await run(toolUse, cancellationToken).ConfigureAwait(false);
                        record.IsSuccess = true;
                        Logger.Info($"Tool_Response - [{_userId}] {name} | 成功 | cost: {stopwatch.ElapsedMilliseconds}ms | 結果={text?.Length ?? 0} 字");
                        BetaToolResultBlockParamContent result = text;
                        return result;
                    }
                    catch (BetaToolError ex)
                    {
                        Logger.Warn($"Tool_Response - [{_userId}] {name} | 失敗 | cost: {stopwatch.ElapsedMilliseconds}ms | 錯誤={_masker.Unmask(ex.Message)}");
                        throw;
                    }
                    catch (OperationCanceledException)
                    {
                        Logger.Info($"Tool_Response - [{_userId}] {name} | 取消 | cost: {stopwatch.ElapsedMilliseconds}ms");
                        throw;
                    }
                    catch (Exception ex)
                    {
                        // 工具錯誤回傳給 Claude，由它決定換個方式查詢或告知使用者。
                        Logger.Warn($"Tool_Response - [{_userId}] {name} | 失敗 | cost: {stopwatch.ElapsedMilliseconds}ms | 錯誤={ex.Message}");
                        throw new BetaToolError($"工具執行失敗：{ex.Message}", ex);
                    }
                    finally
                    {
                        lock (_callsLock)
                        {
                            _calls.Add(record);
                        }
                    }
                }
            };
        }

        private Task<string> ReadKnowledgeDocAsync(BetaToolUseBlock toolUse, CancellationToken cancellationToken)
        {
            var name = RequireString(toolUse, "name");
            var document = _access.Documents.FirstOrDefault(item => string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase));
            if (document == null)
            {
                throw new BetaToolError($"找不到知識文件「{name}」，或此帳號沒有權限。可用文件：{string.Join("、", _access.Documents.Select(item => item.Name))}");
            }

            return Task.FromResult(document.Content);
        }

        private async Task<string> SearchSchemaAsync(BetaToolUseBlock toolUse, CancellationToken cancellationToken)
        {
            var keyword = RequireString(toolUse, "keyword");
            var database = GetString(toolUse, "database");
            var rows = await _schema.SearchAsync(
                keyword,
                database,
                (databaseName, table) => !AiRevenueData.IsRevenueObject(databaseName, table) && _access.IsObjectAllowed(databaseName, table),
                cancellationToken).ConfigureAwait(false);
            if (rows.Count == 0)
            {
                return $"在此帳號有權限的範圍內，找不到符合「{keyword}」的資料表或欄位。可以換成英文欄位名稱的一部分或其他中文詞再試。";
            }

            var builder = new StringBuilder();
            builder.AppendLine($"符合「{keyword}」的結果（{rows.Count} 筆）：");
            foreach (var row in rows)
            {
                var target = string.IsNullOrEmpty(row.ColumnName)
                    ? $"{row.DatabaseName}.{row.TableName}（{row.ObjectType}）"
                    : $"{row.DatabaseName}.{row.TableName}.{row.ColumnName}";
                builder.AppendLine(string.IsNullOrWhiteSpace(row.Description) ? $"- {target}" : $"- {target}：{row.Description}");
            }

            return builder.ToString();
        }

        private async Task<string> GetTableSchemaAsync(BetaToolUseBlock toolUse, CancellationToken cancellationToken)
        {
            var database = RequireString(toolUse, "database");
            var table = RequireString(toolUse, "table");
            if (AiRevenueData.IsRevenueObject(database, table))
            {
                throw new BetaToolError(AiRevenueData.RejectMessage);
            }

            EnsureAllowed(database, table);
            var schema = await _schema.GetTableSchemaAsync(database, table, cancellationToken).ConfigureAwait(false);
            if (schema == null)
            {
                throw new BetaToolError($"{database} 中找不到資料表或檢視「{table}」。可以先用 search_schema 搜尋正確名稱。");
            }

            return FormatSchema(schema);
        }

        private async Task<string> GetObjectDefinitionAsync(BetaToolUseBlock toolUse, CancellationToken cancellationToken)
        {
            var database = RequireString(toolUse, "database");
            var name = RequireString(toolUse, "name");
            if (AiRevenueData.IsRevenueObject(database, name))
            {
                throw new BetaToolError(AiRevenueData.RejectMessage);
            }

            EnsureAllowed(database, name);
            var definition = await _schema.GetObjectDefinitionAsync(database, name, cancellationToken).ConfigureAwait(false);
            if (definition == null)
            {
                throw new BetaToolError($"{database} 中找不到程式物件「{name}」，或沒有權限讀取原始碼。");
            }

            if (AiRevenueData.ReferencesRevenueData(definition))
            {
                throw new BetaToolError(AiRevenueData.RejectMessage);
            }

            return definition.Length <= DefinitionMaxLength
                ? definition
                : $"{definition.Substring(0, DefinitionMaxLength)}\n-- （原始碼過長，只顯示前 {DefinitionMaxLength} 字）";
        }

        private async Task<string> RunSelectQueryAsync(BetaToolUseBlock toolUse, CancellationToken cancellationToken)
        {
            // AI 只看得到個資代號，執行前換回實際值。
            var sql = _masker.ResolveForSql(RequireString(toolUse, "sql"));
            AiQueryResult result;
            try
            {
                result = await _query.ExecuteAsync(sql, _access, _userId, cancellationToken).ConfigureAwait(false);
            }
            catch (InvalidOperationException ex)
            {
                // 檢查不通過或 SQL 錯誤：把原因交給 Claude 修正查詢；錯誤訊息可能帶有查詢值，先遮罩。
                throw new BetaToolError(_masker.Mask(ex.Message), ex);
            }

            var truncatedNote = result.IsTruncated ? $"（結果超過上限，只取前 {result.Rows.Count} 筆，實際筆數更多）" : string.Empty;
            if (result.ContainsPersonalData)
            {
                // 含個資的資料不交給 AI，直接放進回應給畫面顯示。
                lock (_callsLock)
                {
                    _tables.Add(new AiResultTable
                    {
                        // AI 沒有用中文別名時，改用欄位說明當標題；使用者看不懂英文欄位名稱。
                        Columns = result.Columns.Select(ToDisplayColumnName).ToList(),
                        Rows = result.Rows,
                        IsTruncated = result.IsTruncated
                    });
                }

                return $"查詢成功：{result.Rows.Count} 筆{truncatedNote}，欄位：{string.Join("、", result.Columns)}。結果含個資欄位（{string.Join("、", result.PersonalColumns)}），資料已直接以表格顯示給使用者，你看不到內容。不要猜測或描述資料內容，簡短說明查詢條件與表格欄位即可；需要統計數字時，改用不輸出個資欄位的彙總查詢。";
            }

            var builder = new StringBuilder();
            builder.AppendLine($"查詢結果：{result.Rows.Count} 筆，耗時 {result.ElapsedMilliseconds} ms{truncatedNote}");
            builder.AppendLine(string.Join("\t", result.Columns));
            foreach (var row in result.Rows)
            {
                builder.AppendLine(string.Join("\t", row));
            }

            // 非個資欄位（例如備註）仍可能夾帶手機、電話、身分證字號，送出前再遮罩一次。
            return _masker.Mask(builder.ToString());
        }

        /// <summary>
        /// 確認物件屬於帳號有權限的功能，否則拒絕。
        /// </summary>
        private void EnsureAllowed(string database, string name)
        {
            if (!_access.IsObjectAllowed(database, name))
            {
                throw new BetaToolError(AiKnowledgeAccess.DeniedMessage(database, name));
            }
        }

        private static string ToDisplayColumnName(string column)
        {
            if (string.IsNullOrEmpty(column) || column.Any(ch => ch > 127))
            {
                return column;
            }

            return AiEntityDocumentation.FindColumnSummary(column) ?? column;
        }

        private static string FormatSchema(AiTableSchema schema)
        {
            var builder = new StringBuilder();
            builder.AppendLine($"[{schema.DatabaseName}].[dbo].[{schema.TableName}]（{schema.ObjectType}）");
            if (!string.IsNullOrWhiteSpace(schema.Description))
            {
                builder.AppendLine($"說明：{schema.Description}");
            }

            if (schema.ApproximateRowCount.HasValue)
            {
                builder.AppendLine($"約略筆數：{schema.ApproximateRowCount.Value.ToString("N0", CultureInfo.InvariantCulture)}");
            }

            builder.AppendLine();
            builder.AppendLine("欄位（名稱 型別 [NOT NULL] [PK] [IDENTITY]：說明）：");
            foreach (var column in schema.Columns)
            {
                var flags = new List<string> { FormatType(column) };
                if (!column.IsNullable)
                {
                    flags.Add("NOT NULL");
                }

                if (column.IsPrimaryKey)
                {
                    flags.Add("PK");
                }

                if (column.IsIdentity)
                {
                    flags.Add("IDENTITY");
                }

                var line = $"- {column.ColumnName} {string.Join(" ", flags)}";
                builder.AppendLine(string.IsNullOrWhiteSpace(column.Description) ? line : $"{line}：{column.Description}");
            }

            if (schema.Indexes.Count > 0)
            {
                builder.AppendLine();
                builder.AppendLine("索引：");
                foreach (var index in schema.Indexes.GroupBy(item => item.IndexName))
                {
                    var first = index.First();
                    var attributes = new List<string> { first.IndexType };
                    if (first.IsPrimaryKey)
                    {
                        attributes.Add("主鍵");
                    }
                    else if (first.IsUnique)
                    {
                        attributes.Add("唯一");
                    }

                    var keys = index.Where(item => !item.IsIncluded).OrderBy(item => item.KeyOrdinal).Select(item => item.ColumnName);
                    var includes = index.Where(item => item.IsIncluded).Select(item => item.ColumnName).ToList();
                    var line = $"- {index.Key}（{string.Join("，", attributes)}）：{string.Join(", ", keys)}";
                    builder.AppendLine(includes.Count == 0 ? line : $"{line}；INCLUDE：{string.Join(", ", includes)}");
                }
            }
            else if (schema.ObjectType == "TABLE")
            {
                builder.AppendLine();
                builder.AppendLine("索引：無");
            }

            return builder.ToString();
        }

        private static string FormatType(AiSchemaColumn column)
        {
            switch (column.DataType)
            {
                case "nvarchar":
                case "nchar":
                    return column.MaxLength == -1 ? $"{column.DataType}(max)" : $"{column.DataType}({column.MaxLength / 2})";
                case "varchar":
                case "char":
                case "varbinary":
                case "binary":
                    return column.MaxLength == -1 ? $"{column.DataType}(max)" : $"{column.DataType}({column.MaxLength})";
                case "decimal":
                case "numeric":
                    return $"{column.DataType}({column.Precision},{column.Scale})";
                default:
                    return column.DataType;
            }
        }

        /// <summary>
        /// 把工具參數完整轉成記錄檔用的文字，例如 sql=select ...；不像畫面摘要會截斷。
        /// </summary>
        private static string FormatInputForLog(BetaToolUseBlock toolUse)
        {
            return string.Join(" | ", toolUse.Input.Select(item =>
                $"{item.Key}={(item.Value.ValueKind == JsonValueKind.String ? item.Value.GetString() : item.Value.GetRawText())}"));
        }

        private static string DescribeInput(BetaToolUseBlock toolUse)
        {
            var values = toolUse.Input
                .Where(item => item.Value.ValueKind == JsonValueKind.String)
                .Select(item => item.Value.GetString())
                .Where(value => !string.IsNullOrWhiteSpace(value));
            var summary = string.Join(" / ", values);
            return summary.Length <= SummaryMaxLength ? summary : $"{summary.Substring(0, SummaryMaxLength)}…";
        }

        private static string GetString(BetaToolUseBlock toolUse, string key)
        {
            return toolUse.Input.TryGetValue(key, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()?.Trim()
                : null;
        }

        private static string RequireString(BetaToolUseBlock toolUse, string key)
        {
            var value = GetString(toolUse, key);
            if (string.IsNullOrEmpty(value))
            {
                throw new BetaToolError($"缺少參數 {key}");
            }

            return value;
        }
    }
}
