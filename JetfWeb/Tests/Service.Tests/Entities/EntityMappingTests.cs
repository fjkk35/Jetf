using Service.Data;
using Service.Tests.Support;
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using Xunit;

namespace Service.Tests.Entities
{
    /// <summary>資料表與欄位對應。升級 EF 時用來確認對應沒有遺漏，不連線資料庫。</summary>
    public sealed class EntityMappingTests
    {
        [Fact]
        public void 資料表欄位主鍵與型別對應不變()
        {
            var tables = from type in typeof(ShipmentInboundEntity).Assembly.GetTypes()
                         let table = type.GetCustomAttribute<TableAttribute>()
                         where table != null
                         orderby type.FullName
                         let columns = type.GetProperties().OrderBy(property => property.Name, StringComparer.Ordinal).Select(Describe)
                         select $"{type.FullName} -> {table.Schema}.{table.Name}\n{string.Join("\n", columns)}";

            Snapshot.Match("entities.txt", string.Join("\n\n", tables), Folder());
        }

        private static string Describe(PropertyInfo property)
        {
            var column = property.GetCustomAttribute<ColumnAttribute>();
            var flags = property.GetCustomAttributes()
                .Select(attribute => attribute is KeyAttribute ? "主鍵"
                    : attribute is DatabaseGeneratedAttribute generated ? $"產生:{generated.DatabaseGeneratedOption}"
                    : attribute is NotMappedAttribute ? "不對應"
                    : attribute is RequiredAttribute ? "必填"
                    : attribute is MaxLengthAttribute max ? $"長度:{max.Length}"
                    : attribute is StringLengthAttribute length ? $"長度:{length.MaximumLength}"
                    : attribute is ForeignKeyAttribute foreign ? $"外鍵:{foreign.Name}" : null)
                .Where(flag => flag != null).OrderBy(flag => flag, StringComparer.Ordinal);
            var type = Nullable.GetUnderlyingType(property.PropertyType) is Type inner ? $"{inner.Name}?" : property.PropertyType.Name;
            return string.Join(" ", new[] { $"  {property.Name} = {column?.Name}", type, column?.TypeName, column?.Order >= 0 ? $"順序:{column.Order}" : null }.Concat(flags).Where(text => !string.IsNullOrEmpty(text)));
        }

        private static string Folder([CallerFilePath] string path = null) => Path.GetDirectoryName(path);
    }
}
