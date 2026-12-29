using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Service.Data;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Reflection;
using Xunit;

namespace JetfData.Tests
{
    /// <summary>EF Core 對應到的資料表、欄位與主鍵要和資料表類別的標示相同。不連線資料庫。</summary>
    public sealed class ModelMappingTests
    {
        private const string Connection = "Server=unit-test.invalid;Database=jetf;Integrated Security=true;Connect Timeout=1";

        private static readonly JetfDbContext Jetf = new(new DbContextOptionsBuilder<JetfDbContext>().UseSqlServer(Connection).Options);
        private static readonly DataCenterDbContext DataCenter = new(new DbContextOptionsBuilder<DataCenterDbContext>().UseSqlServer(Connection).Options);

        public static IEnumerable<object[]> Entities() => new DbContext[] { Jetf, DataCenter }
            .SelectMany(context => context.Model.GetEntityTypes())
            .Select(entity => new object[] { entity.ClrType });

        private static IEntityType Find(Type type) => Jetf.Model.FindEntityType(type) ?? DataCenter.Model.FindEntityType(type);

        [Theory]
        [MemberData(nameof(Entities))]
        public void 資料表欄位與主鍵和類別標示相同(Type type)
        {
            var entity = Find(type);
            var table = type.GetCustomAttribute<TableAttribute>();
            Assert.Equal($"{table.Schema}.{table.Name}", $"{entity.GetSchema()}.{entity.GetTableName()}");

            // 有 setter、沒有標示 NotMapped，而且不是關聯的屬性都要對應到欄位，不能多也不能少。
            var properties = type.GetProperties().Where(property => property.CanWrite
                && property.GetCustomAttribute<NotMappedAttribute>() == null && entity.FindNavigation(property.Name) == null).ToList();
            Assert.Equal(
                properties.Select(property => $"{property.Name}={property.GetCustomAttribute<ColumnAttribute>()?.Name ?? property.Name}").Order(StringComparer.Ordinal),
                entity.GetProperties().Select(property => $"{property.Name}={property.GetColumnName()}").Order(StringComparer.Ordinal));

            var keys = properties.Where(property => property.GetCustomAttribute<KeyAttribute>() != null)
                .OrderBy(property => property.GetCustomAttribute<ColumnAttribute>()?.Order ?? 0).Select(property => property.Name);
            Assert.Equal(keys, entity.FindPrimaryKey()?.Properties.Select(property => property.Name) ?? []);
        }

        [Fact]
        public void 海運稅金上傳資料的文字欄位可讀取空值()
        {
            var entity = Find(typeof(SeaTaxUploadEntity));

            Assert.Null(entity.FindPrimaryKey());
            Assert.All(entity.GetProperties().Where(property => property.ClrType == typeof(string)), property => Assert.True(property.IsNullable, property.Name));
        }

        [Fact]
        public void 每個DbSet都有對應的資料表()
        {
            foreach (var context in new DbContext[] { Jetf, DataCenter })
            {
                var sets = context.GetType().GetProperties()
                    .Where(property => property.PropertyType.IsGenericType && property.PropertyType.GetGenericTypeDefinition() == typeof(DbSet<>))
                    .Select(property => property.PropertyType.GetGenericArguments()[0].Name).Order();
                Assert.Equal(sets, context.Model.GetEntityTypes().Select(entity => entity.ClrType.Name).Order());
            }
        }

        [Fact]
        public void 小數精確度與EF6預設相同()
        {
            var decimals = new DbContext[] { Jetf, DataCenter }.SelectMany(context => context.Model.GetEntityTypes())
                .SelectMany(entity => entity.GetProperties())
                .Where(property => (Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType) == typeof(decimal)).ToList();

            Assert.NotEmpty(decimals);
            Assert.All(decimals, property => Assert.Equal("decimal(18,2)", property.GetColumnType()));
        }

        [Fact]
        public void 只有TaxPortalApi更新貨件回倉時檢查出庫日期()
        {
            using var taxPortal = new TaxPortalJetfDbContext(new DbContextOptionsBuilder<TaxPortalJetfDbContext>().UseSqlServer(Connection).Options);

            Assert.Empty(ConcurrencyTokens(Jetf));
            Assert.Equal([nameof(ShipmentInboundEntity.OutboundDate)], ConcurrencyTokens(taxPortal));
        }

        private static IEnumerable<string> ConcurrencyTokens(JetfDbContext context) =>
            context.Model.FindEntityType(typeof(ShipmentInboundEntity)).GetProperties().Where(property => property.IsConcurrencyToken).Select(property => property.Name);

        [Fact]
        public void 儲存時不使用觸發程序不允許的OUTPUT子句() =>
            Assert.All(new DbContext[] { Jetf, DataCenter }.SelectMany(context => context.Model.GetEntityTypes()), entity => Assert.False(entity.IsSqlOutputClauseUsed()));

        [Fact]
        public void 標示必填的文字欄位可以讀取資料庫中的空值()
        {
            var texts = new DbContext[] { Jetf, DataCenter }.SelectMany(context => context.Model.GetEntityTypes())
                .SelectMany(entity => entity.GetProperties()).Where(property => property.ClrType == typeof(string) && !property.IsKey());

            Assert.All(texts, property => Assert.True(property.IsNullable, $"{property.DeclaringType.Name}.{property.Name}"));
        }
    }
}
