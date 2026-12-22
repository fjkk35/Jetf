using Microsoft.SqlServer.TransactSql.ScriptDom;
using Service.Models.AiAssistant;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// 檢查 AI 助手要執行的 SQL：只允許一個 SELECT 陳述式，或 EXEC 一個允許清單中的唯讀預存程序；
    /// 不可寫入資料、不可跨伺服器、只能查允許的資料庫，也不可查含密碼或金鑰的資料表與營收資料，
    /// 並且只能查提問帳號有權限的功能用到的資料。
    /// 同時判斷輸出是否含個資欄位，含個資的結果不提供給 AI。
    /// 使用 SQL Server 官方語法解析器判斷，不以關鍵字比對。
    /// </summary>
    public static class AiSqlQueryValidator
    {
        /// <summary>
        /// 未指定資料庫時的預設資料庫，與網站連線字串的預設資料庫相同。
        /// </summary>
        private const string DefaultDatabase = "jetf";

        /// <summary>
        /// 含密碼、權杖或金鑰的資料表，不允許查詢內容。
        /// </summary>
        private static readonly IReadOnlyDictionary<string, HashSet<string>> BlockedTables =
            new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
            {
                ["jetf"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "USER_MASTER",
                    "TaxPortalUser",
                    "TaxPortalUserRefreshToken",
                    "LineConfig",
                    "LineGroup",
                    "LineMessageWebhook",
                    "TelegramBotConfig",
                    "PdtWebAPILog",
                    "AiAssistantConfig"
                },
                ["DATA_CENTER"] = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                {
                    "EMPLOYEE"
                }
            };

        /// <summary>
        /// 檢查 SQL 是否可以執行，並判斷輸出是否可能含有個資。
        /// </summary>
        /// <param name="sql">要執行的 SQL。</param>
        /// <param name="access">提問帳號可以使用的範圍。</param>
        public static AiSqlValidationResult Validate(string sql, AiKnowledgeAccess access)
        {
            if (access == null)
            {
                throw new ArgumentNullException(nameof(access));
            }

            if (string.IsNullOrWhiteSpace(sql))
            {
                return Reject("SQL 是空白的。");
            }

            // 伺服器為 SQL Server 2019，使用對應版本的語法解析器。
            var parser = new TSql150Parser(true);
            var fragment = parser.Parse(new StringReader(sql), out IList<ParseError> errors);
            if (errors.Count > 0)
            {
                return Reject($"SQL 語法錯誤：{string.Join("；", errors.Take(3).Select(error => $"第 {error.Line} 行：{error.Message}"))}");
            }

            var statements = ((TSqlScript)fragment).Batches.SelectMany(batch => batch.Statements).ToList();
            if (statements.Count != 1)
            {
                return Reject("一次只能執行一個 SELECT 陳述式，不可包含 GO、分號分隔的多個陳述式或 DECLARE、SET。");
            }

            if (statements[0] is ExecuteStatement execute)
            {
                return ValidateProcedure(execute, access);
            }

            if (!(statements[0] is SelectStatement select))
            {
                return Reject($"只允許執行 SELECT 查詢或 EXEC 唯讀預存程序（{AiReadOnlyProcedures.Names()}），不可新增、修改、刪除資料或變更資料庫結構。");
            }

            if (select.Into != null)
            {
                return Reject("不可使用 SELECT ... INTO，這會建立新的資料表。");
            }

            var visitor = new RestrictionVisitor(access);
            fragment.Accept(visitor);
            return new AiSqlValidationResult
            {
                Error = visitor.Error,
                ContainsPersonalData = visitor.PersonalColumns.Count > 0,
                PersonalColumns = visitor.PersonalColumns.ToList()
            };
        }

        /// <summary>
        /// 檢查 EXEC：只允許執行 <see cref="AiReadOnlyProcedures"/> 清單中的預存程序，參數只能是常數。
        /// </summary>
        private static AiSqlValidationResult ValidateProcedure(ExecuteStatement execute, AiKnowledgeAccess access)
        {
            var specification = execute.ExecuteSpecification;
            if (specification.ExecuteContext != null || specification.LinkedServer != null || specification.Variable != null)
            {
                return Reject("EXEC 不可使用 EXECUTE AS、連結伺服器或回傳值變數。");
            }

            if (!(specification.ExecutableEntity is ExecutableProcedureReference procedure)
                || procedure.AdHocDataSource != null
                || procedure.ProcedureReference?.ProcedureReference == null)
            {
                return Reject("EXEC 只能執行指定名稱的唯讀預存程序，不可執行動態 SQL 字串或變數。");
            }

            var name = procedure.ProcedureReference.ProcedureReference.Name;
            var database = name.DatabaseIdentifier?.Value ?? DefaultDatabase;
            var schema = name.SchemaIdentifier?.Value ?? "dbo";
            var procedureName = name.BaseIdentifier?.Value;
            if (name.ServerIdentifier != null
                || !string.Equals(database, AiReadOnlyProcedures.Database, StringComparison.OrdinalIgnoreCase)
                || !string.Equals(schema, "dbo", StringComparison.OrdinalIgnoreCase)
                || !AiReadOnlyProcedures.IsAllowed(procedureName))
            {
                return Reject($"只開放執行這些唯讀預存程序：{AiReadOnlyProcedures.Names()}。其他預存程序請改用 SELECT 查詢資料表。");
            }

            if (!access.IsObjectAllowed(AiReadOnlyProcedures.Database, procedureName))
            {
                return Reject(AiKnowledgeAccess.DeniedMessage(AiReadOnlyProcedures.Database, procedureName));
            }

            if (procedure.Parameters.Any(parameter => parameter.IsOutput || !(parameter.ParameterValue is Literal)))
            {
                return Reject("預存程序的參數只能是常數值，不可使用變數、運算式或 OUTPUT。");
            }

            var containsPersonalData = AiReadOnlyProcedures.ContainsPersonalData(procedureName);
            return new AiSqlValidationResult
            {
                ContainsPersonalData = containsPersonalData,
                PersonalColumns = containsPersonalData ? new List<string> { $"{procedureName} 的輸出" } : new List<string>()
            };
        }

        private static AiSqlValidationResult Reject(string error)
        {
            return new AiSqlValidationResult { Error = error };
        }

        /// <summary>
        /// 走訪整個語法樹，找出不允許的資料來源與運算式，並記錄 SELECT 清單中用到的個資欄位。
        /// </summary>
        private sealed class RestrictionVisitor : TSqlFragmentVisitor
        {
            /// <summary>
            /// 目前位於幾層 SELECT 清單運算式之內；大於 0 表示欄位值會出現在某個查詢的輸出中。
            /// 包含 CTE、子查詢的 SELECT 清單，避免透過別名或衍生資料表把個資帶出去。
            /// </summary>
            private int _selectListDepth;

            private readonly AiKnowledgeAccess _access;

            /// <summary>
            /// 目前為止已定義的 CTE 名稱。CTE 只能參考自己與前面定義的 CTE，因此依定義順序加入。
            /// </summary>
            private readonly HashSet<string> _cteNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            public RestrictionVisitor(AiKnowledgeAccess access)
            {
                _access = access;
            }

            public string Error { get; private set; }

            public SortedSet<string> PersonalColumns { get; } = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);

            public override void ExplicitVisit(SelectStatement node)
            {
                // 先走訪 WITH，後面的查詢才能分辨 CTE 與資料表。
                node.WithCtesAndXmlNamespaces?.Accept(this);
                base.ExplicitVisit(node);
            }

            public override void ExplicitVisit(CommonTableExpression node)
            {
                _cteNames.Add(node.ExpressionName.Value);
                base.ExplicitVisit(node);
            }

            public override void ExplicitVisit(FunctionCall node)
            {
                if (string.Equals(node.FunctionName?.Value, "OBJECT_DEFINITION", StringComparison.OrdinalIgnoreCase))
                {
                    Fail("不可使用 OBJECT_DEFINITION，請改用 get_object_definition 查看原始碼。");
                }

                base.ExplicitVisit(node);
            }

            public override void ExplicitVisit(SelectScalarExpression node)
            {
                _selectListDepth++;
                base.ExplicitVisit(node);
                _selectListDepth--;
            }

            public override void ExplicitVisit(SelectStarExpression node)
            {
                // SELECT * 無法事先知道會輸出哪些欄位，一律視為含個資。
                PersonalColumns.Add("*");
                base.ExplicitVisit(node);
            }

            public override void ExplicitVisit(ColumnReferenceExpression node)
            {
                if (_selectListDepth > 0)
                {
                    var column = node.MultiPartIdentifier?.Identifiers.LastOrDefault()?.Value;
                    if (AiPersonalData.IsPersonalColumn(column))
                    {
                        PersonalColumns.Add(column);
                    }
                }

                base.ExplicitVisit(node);
            }

            public override void ExplicitVisit(NamedTableReference node)
            {
                CheckObject(node.SchemaObject);
                base.ExplicitVisit(node);
            }

            public override void ExplicitVisit(SchemaObjectFunctionTableReference node)
            {
                CheckObject(node.SchemaObject);
                base.ExplicitVisit(node);
            }

            public override void ExplicitVisit(OpenRowsetTableReference node)
            {
                Fail("不可使用 OPENROWSET。");
            }

            public override void ExplicitVisit(BulkOpenRowset node)
            {
                Fail("不可使用 OPENROWSET。");
            }

            public override void ExplicitVisit(OpenQueryTableReference node)
            {
                Fail("不可使用 OPENQUERY。");
            }

            public override void ExplicitVisit(AdHocTableReference node)
            {
                Fail("不可使用 OPENDATASOURCE。");
            }

            public override void ExplicitVisit(NextValueForExpression node)
            {
                Fail("不可使用 NEXT VALUE FOR，這會異動序列值。");
            }

            private void CheckObject(SchemaObjectName name)
            {
                if (name == null)
                {
                    return;
                }

                if (name.ServerIdentifier != null)
                {
                    Fail("不可查詢其他伺服器（連結伺服器）。");
                    return;
                }

                var database = name.DatabaseIdentifier?.Value ?? DefaultDatabase;
                var allowed = AiSchemaService.NormalizeDatabase(database);
                if (allowed == null)
                {
                    Fail($"只能查詢 {string.Join("、", AiSchemaService.Databases)} 資料庫，不可查詢 {database}。");
                    return;
                }

                var table = name.BaseIdentifier?.Value;
                if (table != null && BlockedTables.TryGetValue(allowed, out var blocked) && blocked.Contains(table))
                {
                    Fail($"{allowed}.{table} 含有密碼或金鑰等敏感資料，不開放查詢。");
                    return;
                }

                if (AiRevenueData.IsRevenueObject(allowed, table))
                {
                    Fail(AiRevenueData.RejectMessage);
                    return;
                }

                var isCte = name.DatabaseIdentifier == null && name.SchemaIdentifier == null && table != null && _cteNames.Contains(table);
                if (!isCte && !_access.IsObjectAllowed(allowed, table))
                {
                    Fail(AiKnowledgeAccess.DeniedMessage(allowed, table));
                }
            }

            private void Fail(string message)
            {
                if (Error == null)
                {
                    Error = message;
                }
            }
        }
    }
}
