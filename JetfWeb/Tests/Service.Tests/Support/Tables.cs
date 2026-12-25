using System;
using System.Data;
using System.Linq;

namespace Service.Tests.Support
{
    /// <summary>建立報表方法需要的 DataTable。</summary>
    internal static class Tables
    {
        /// <summary>依「欄位:型別」清單建立資料表；型別為 string、int、decimal、date，省略時為 string。</summary>
        public static DataTable Create(string columns, params object[][] rows)
        {
            var table = new DataTable();
            foreach (var column in columns.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Select(text => text.Split(':')))
                table.Columns.Add(column[0], ToType(column.Length > 1 ? column[1] : "string"));
            foreach (var row in rows)
                table.Rows.Add(row.Select(value => value ?? DBNull.Value).ToArray());
            return table;
        }

        /// <summary>以範例值填滿指定筆數，再由 configure 調整每列。</summary>
        public static DataTable Sample(string columns, int count, Action<DataRow, int> configure = null)
        {
            var table = Create(columns);
            for (var seed = 1; seed <= count; seed++)
            {
                var row = table.NewRow();
                foreach (DataColumn column in table.Columns)
                    row[column] = Support.Sample.Of(column.DataType, seed, column.ColumnName);
                configure?.Invoke(row, seed);
                table.Rows.Add(row);
            }
            return table;
        }

        private static Type ToType(string name) =>
            name == "int" ? typeof(int) : name == "decimal" ? typeof(decimal) : name == "date" ? typeof(DateTime) : typeof(string);
    }
}
