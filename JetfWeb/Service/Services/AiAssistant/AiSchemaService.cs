using Dapper;
using Service.Data;
using Service.Models.AiAssistant;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Service.Services.AiAssistant
{
    /// <summary>
    /// 提供 AI 助手查詢資料庫結構（資料表、欄位、索引、程式物件原始碼）的唯讀服務。
    /// 只讀取系統目錄檢視，不讀取任何業務資料。
    /// </summary>
    public class AiSchemaService
    {
        /// <summary>
        /// 允許查詢的資料庫。資料庫名稱會直接組進 SQL，因此只能使用這份清單中的值。
        /// </summary>
        public static readonly IReadOnlyList<string> Databases = new[] { "jetf", "DATA_CENTER" };

        private const int CommandTimeoutSeconds = 30;
        private const int SearchLimit = 60;

        /// <summary>
        /// 資料庫端先多取一些，過濾掉帳號沒有權限的資料表後再取前 <see cref="SearchLimit"/> 筆。
        /// </summary>
        private const int SearchFetchLimit = 1000;

        private readonly JetfConnectionFactory _connectionFactory;

        /// <summary>
        /// 建立資料庫結構查詢服務。
        /// </summary>
        /// <param name="connectionFactory">JETF 資料庫連線工廠。</param>
        public AiSchemaService(JetfConnectionFactory connectionFactory)
        {
            _connectionFactory = connectionFactory ?? throw new ArgumentNullException(nameof(connectionFactory));
        }

        /// <summary>
        /// 將使用者輸入的資料庫名稱對應到允許清單中的正式名稱；不在清單中時回傳 null。
        /// </summary>
        public static string NormalizeDatabase(string databaseName)
        {
            return Databases.FirstOrDefault(name => string.Equals(name, databaseName?.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// 依關鍵字搜尋資料表、檢視與欄位，比對名稱與說明。
        /// </summary>
        /// <param name="keyword">關鍵字。</param>
        /// <param name="databaseName">限定的資料庫；空白時搜尋全部允許的資料庫。</param>
        /// <param name="isAllowed">判斷資料表（資料庫名稱、資料表名稱）是否可以出現在結果中。</param>
        /// <param name="cancellationToken">取消權杖。</param>
        public async Task<List<AiSchemaTableMatch>> SearchAsync(string keyword, string databaseName, Func<string, string, bool> isAllowed, CancellationToken cancellationToken)
        {
            var databases = string.IsNullOrWhiteSpace(databaseName)
                ? Databases
                : new[] { NormalizeDatabase(databaseName) ?? throw new ArgumentException($"不支援的資料庫：{databaseName}") };

            var result = new List<AiSchemaTableMatch>();
            using (var connection = _connectionFactory.CreateConnection())
            {
                foreach (var database in databases)
                {
                    var command = new CommandDefinition(
                        BuildSearchSql(database),
                        new { pattern = $"%{EscapeLike(keyword)}%", limit = SearchFetchLimit },
                        commandTimeout: CommandTimeoutSeconds,
                        cancellationToken: cancellationToken);
                    result.AddRange(await connection.QueryAsync<AiSchemaTableMatch>(command).ConfigureAwait(false));
                }
            }

            ApplyEntitySummaries(result);
            result.AddRange(SearchEntitySummaries(keyword, databases, result));
            return result
                .Where(row => isAllowed(row.DatabaseName, row.TableName))
                .OrderBy(row => row.DatabaseName)
                .ThenBy(row => row.TableName)
                .ThenBy(row => row.ColumnName)
                .Take(SearchLimit)
                .ToList();
        }

        /// <summary>
        /// 取得資料表或檢視的欄位、索引與約略筆數；找不到時回傳 null。
        /// </summary>
        /// <param name="databaseName">資料庫名稱。</param>
        /// <param name="tableName">資料表或檢視名稱（dbo 結構描述）。</param>
        /// <param name="cancellationToken">取消權杖。</param>
        public async Task<AiTableSchema> GetTableSchemaAsync(string databaseName, string tableName, CancellationToken cancellationToken)
        {
            var database = NormalizeDatabase(databaseName) ?? throw new ArgumentException($"不支援的資料庫：{databaseName}");
            using (var connection = _connectionFactory.CreateConnection())
            {
                var command = new CommandDefinition(
                    BuildTableSchemaSql(database),
                    new { name = tableName },
                    commandTimeout: CommandTimeoutSeconds,
                    cancellationToken: cancellationToken);
                using (var reader = await connection.QueryMultipleAsync(command).ConfigureAwait(false))
                {
                    var header = (await reader.ReadAsync<AiSchemaTableHeader>().ConfigureAwait(false)).FirstOrDefault();
                    var columns = (await reader.ReadAsync<AiSchemaColumn>().ConfigureAwait(false)).ToList();
                    var indexes = (await reader.ReadAsync<AiSchemaIndexColumn>().ConfigureAwait(false)).ToList();
                    if (header == null)
                    {
                        return null;
                    }

                    var schema = new AiTableSchema
                    {
                        DatabaseName = database,
                        TableName = header.TableName,
                        ObjectType = header.ObjectType,
                        Description = header.Description,
                        ApproximateRowCount = header.ObjectType == "TABLE" ? header.RowCount : null,
                        Columns = columns,
                        Indexes = indexes
                    };
                    ApplyEntitySummaries(schema);
                    return schema;
                }
            }
        }

        /// <summary>
        /// 取得檢視、預存程序、函式或觸發程序的原始碼；找不到時回傳 null。
        /// </summary>
        /// <param name="databaseName">資料庫名稱。</param>
        /// <param name="objectName">物件名稱（dbo 結構描述）。</param>
        /// <param name="cancellationToken">取消權杖。</param>
        public async Task<string> GetObjectDefinitionAsync(string databaseName, string objectName, CancellationToken cancellationToken)
        {
            var database = NormalizeDatabase(databaseName) ?? throw new ArgumentException($"不支援的資料庫：{databaseName}");
            var sql = $@"
select m.definition
from [{database}].sys.sql_modules m
join [{database}].sys.objects o on o.object_id = m.object_id
join [{database}].sys.schemas s on s.schema_id = o.schema_id
where s.name = N'dbo' and o.name = @name";

            using (var connection = _connectionFactory.CreateConnection())
            {
                var command = new CommandDefinition(
                    sql,
                    new { name = objectName },
                    commandTimeout: CommandTimeoutSeconds,
                    cancellationToken: cancellationToken);
                return await connection.QueryFirstOrDefaultAsync<string>(command).ConfigureAwait(false);
            }
        }

        private static string BuildSearchSql(string database)
        {
            return $@"
select top (@limit) *
from (
    select
        N'{database}' as DatabaseName,
        case o.type when 'U' then 'TABLE' else 'VIEW' end as ObjectType,
        o.name as TableName,
        cast(null as nvarchar(128)) as ColumnName,
        cast(ep.value as nvarchar(4000)) as Description
    from [{database}].sys.objects o
    join [{database}].sys.schemas s on s.schema_id = o.schema_id
    left join [{database}].sys.extended_properties ep
        on ep.class = 1 and ep.major_id = o.object_id and ep.minor_id = 0 and ep.name = N'MS_Description'
    where o.type in ('U', 'V') and s.name = N'dbo'
      and (o.name like @pattern escape '\' or cast(ep.value as nvarchar(4000)) like @pattern escape '\')
    union all
    select
        N'{database}',
        case o.type when 'U' then 'TABLE' else 'VIEW' end,
        o.name,
        c.name,
        cast(ep.value as nvarchar(4000))
    from [{database}].sys.columns c
    join [{database}].sys.objects o on o.object_id = c.object_id
    join [{database}].sys.schemas s on s.schema_id = o.schema_id
    left join [{database}].sys.extended_properties ep
        on ep.class = 1 and ep.major_id = c.object_id and ep.minor_id = c.column_id and ep.name = N'MS_Description'
    where o.type in ('U', 'V') and s.name = N'dbo'
      and (c.name like @pattern escape '\' or cast(ep.value as nvarchar(4000)) like @pattern escape '\')
) x
order by TableName, ColumnName";
        }

        private static string BuildTableSchemaSql(string database)
        {
            return $@"
declare @id int = (
    select o.object_id
    from [{database}].sys.objects o
    join [{database}].sys.schemas s on s.schema_id = o.schema_id
    where s.name = N'dbo' and o.name = @name and o.type in ('U', 'V'));

select
    o.name as TableName,
    case o.type when 'U' then 'TABLE' else 'VIEW' end as ObjectType,
    cast(ep.value as nvarchar(4000)) as Description,
    (select sum(p.rows) from [{database}].sys.partitions p where p.object_id = o.object_id and p.index_id in (0, 1)) as [RowCount]
from [{database}].sys.objects o
left join [{database}].sys.extended_properties ep
    on ep.class = 1 and ep.major_id = o.object_id and ep.minor_id = 0 and ep.name = N'MS_Description'
where o.object_id = @id;

select
    c.name as ColumnName,
    t.name as DataType,
    c.max_length as MaxLength,
    c.precision as [Precision],
    c.scale as Scale,
    c.is_nullable as IsNullable,
    c.is_identity as IsIdentity,
    cast(case when exists (
        select 1
        from [{database}].sys.indexes i
        join [{database}].sys.index_columns ic on ic.object_id = i.object_id and ic.index_id = i.index_id
        where i.object_id = c.object_id and i.is_primary_key = 1 and ic.column_id = c.column_id) then 1 else 0 end as bit) as IsPrimaryKey,
    cast(ep.value as nvarchar(4000)) as Description
from [{database}].sys.columns c
join [{database}].sys.types t on t.user_type_id = c.user_type_id
left join [{database}].sys.extended_properties ep
    on ep.class = 1 and ep.major_id = c.object_id and ep.minor_id = c.column_id and ep.name = N'MS_Description'
where c.object_id = @id
order by c.column_id;

select
    i.name as IndexName,
    i.type_desc as IndexType,
    i.is_primary_key as IsPrimaryKey,
    i.is_unique as IsUnique,
    c.name as ColumnName,
    ic.key_ordinal as KeyOrdinal,
    ic.is_included_column as IsIncluded
from [{database}].sys.indexes i
join [{database}].sys.index_columns ic on ic.object_id = i.object_id and ic.index_id = i.index_id
join [{database}].sys.columns c on c.object_id = ic.object_id and c.column_id = ic.column_id
where i.object_id = @id and i.type > 0
order by i.index_id, ic.is_included_column, ic.key_ordinal;";
        }

        /// <summary>
        /// 資料庫沒有說明時，改用實體類別註解補上。
        /// </summary>
        private static void ApplyEntitySummaries(IEnumerable<AiSchemaTableMatch> rows)
        {
            foreach (var row in rows.Where(item => string.IsNullOrWhiteSpace(item.Description)))
            {
                var entity = AiEntityDocumentation.Find(row.DatabaseName, row.TableName);
                if (entity == null)
                {
                    continue;
                }

                row.Description = string.IsNullOrEmpty(row.ColumnName)
                    ? entity.Summary
                    : entity.ColumnSummaries.TryGetValue(row.ColumnName, out var summary) ? summary : null;
            }
        }

        private static void ApplyEntitySummaries(AiTableSchema schema)
        {
            var entity = AiEntityDocumentation.Find(schema.DatabaseName, schema.TableName);
            if (entity == null)
            {
                return;
            }

            if (string.IsNullOrWhiteSpace(schema.Description))
            {
                schema.Description = entity.Summary;
            }

            foreach (var column in schema.Columns.Where(item => string.IsNullOrWhiteSpace(item.Description)))
            {
                if (entity.ColumnSummaries.TryGetValue(column.ColumnName, out var summary))
                {
                    column.Description = summary;
                }
            }
        }

        /// <summary>
        /// 資料庫中沒有說明時，關鍵字可能只出現在實體類別註解，例如中文欄位意義。
        /// </summary>
        private static IEnumerable<AiSchemaTableMatch> SearchEntitySummaries(
            string keyword,
            IEnumerable<string> databases,
            IReadOnlyCollection<AiSchemaTableMatch> existing)
        {
            var databaseSet = new HashSet<string>(databases, StringComparer.OrdinalIgnoreCase);
            var existingKeys = new HashSet<string>(
                existing.Select(row => BuildMatchKey(row.DatabaseName, row.TableName, row.ColumnName)),
                StringComparer.OrdinalIgnoreCase);

            foreach (var table in AiEntityDocumentation.All.Where(item => databaseSet.Contains(item.DatabaseName)))
            {
                if (Contains(table.Summary, keyword) &&
                    existingKeys.Add(BuildMatchKey(table.DatabaseName, table.TableName, null)))
                {
                    yield return new AiSchemaTableMatch
                    {
                        DatabaseName = table.DatabaseName,
                        ObjectType = "TABLE",
                        TableName = table.TableName,
                        Description = table.Summary
                    };
                }

                foreach (var column in table.ColumnSummaries.Where(item => Contains(item.Value, keyword)))
                {
                    if (existingKeys.Add(BuildMatchKey(table.DatabaseName, table.TableName, column.Key)))
                    {
                        yield return new AiSchemaTableMatch
                        {
                            DatabaseName = table.DatabaseName,
                            ObjectType = "TABLE",
                            TableName = table.TableName,
                            ColumnName = column.Key,
                            Description = column.Value
                        };
                    }
                }
            }
        }

        private static bool Contains(string text, string keyword)
        {
            return !string.IsNullOrEmpty(text) && text.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static string BuildMatchKey(string databaseName, string tableName, string columnName)
        {
            return $"{databaseName}\t{tableName}\t{columnName}";
        }

        private static string EscapeLike(string value)
        {
            return (value ?? string.Empty)
                .Replace(@"\", @"\\")
                .Replace("%", @"\%")
                .Replace("_", @"\_")
                .Replace("[", @"\[");
        }
    }
}
