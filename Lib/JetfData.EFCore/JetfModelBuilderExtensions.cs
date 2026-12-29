using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace Service.Data
{
    /// <summary>
    /// jetf 與 DATA_CENTER 共同的資料表對應設定。
    /// </summary>
    internal static class JetfModelBuilderExtensions
    {
        /// <summary>
        /// 套用既有資料表需要的設定。須在各資料表設定完主鍵後呼叫。
        /// </summary>
        public static void ApplyExistingTableRules(this ModelBuilder modelBuilder)
        {
            foreach (var entity in modelBuilder.Model.GetEntityTypes().ToList())
            {
                // 有觸發程序的資料表不允許 EF Core 預設使用的 OUTPUT 子句，儲存時會失敗。
                entity.UseSqlOutputClause(false);

                // 標示 [Required] 的文字欄位若在資料庫中是 NULL，EF Core 會讓整個查詢失敗；改成和 EF6 一樣讀到 null。
                foreach (var property in entity.GetProperties().Where(property => property.ClrType == typeof(string) && !property.IsKey()))
                {
                    property.IsNullable = true;
                }
            }
        }
    }
}
