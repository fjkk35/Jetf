using Service.Data;
using System;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Service.Tests.Extensions
{
    /// <summary>批次讀寫方法支援的欄位型別。只檢查型別對應，不連線到資料庫。</summary>
    public sealed class BulkColumnTypeTests
    {
        [Theory]
        [InlineData(typeof(DateOnly))]
        [InlineData(typeof(DateOnly?))]
        public void 只有日期的欄位使用date型別(Type type)
        {
            Assert.True(EntityFrameworkBulkExtensions.IsSimpleType(type));
            Assert.Equal("date", EntityFrameworkBulkExtensions.GetSqlColumnType(type));
        }

        [Theory]
        [InlineData(typeof(DateOnly))]
        [InlineData(typeof(DateOnly?))]
        public void 資料庫讀回的日期轉成DateOnly(Type type)
        {
            var expected = new DateOnly(2026, 12, 29);

            Assert.Equal(expected, EntityFrameworkBulkExtensions.ConvertBulkContainsValue(new DateTime(2026, 12, 29), type));
            Assert.Equal(expected, EntityFrameworkBulkExtensions.ConvertBulkContainsValue(expected, type));
        }

        [Fact]
        public void 空的日期維持空值()
        {
            Assert.Null(EntityFrameworkBulkExtensions.ConvertBulkContainsValue(DBNull.Value, typeof(DateOnly?)));
        }

        [Fact]
        public void 日期時間欄位保留時間()
        {
            var value = new DateTime(2026, 12, 29, 15, 30, 0);

            Assert.Equal(value, EntityFrameworkBulkExtensions.ConvertBulkContainsValue(value, typeof(DateTime)));
            Assert.Equal("datetime2", EntityFrameworkBulkExtensions.GetSqlColumnType(typeof(DateTime)));
        }

        /// <summary>批次方法會直接略過不支援的型別而不報錯，因此資料表新增其他型別的欄位時，須先補上支援。</summary>
        [Fact]
        public void 所有資料表的欄位型別都有支援()
        {
            var columns = typeof(ShipmentInboundEntity).Assembly.GetTypes()
                .Where(type => type.GetCustomAttribute<TableAttribute>() != null)
                .SelectMany(type => type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
                .Where(property => property.CanWrite && property.GetCustomAttribute<NotMappedAttribute>() == null)
                .Where(property => property.PropertyType.IsValueType || property.PropertyType == typeof(string) || property.PropertyType.IsArray)
                .ToList();

            Assert.Contains(columns, property => property.PropertyType == typeof(DateOnly?));
            Assert.Empty(columns
                .Where(property => !EntityFrameworkBulkExtensions.IsSimpleType(property.PropertyType))
                .Select(property => $"{property.DeclaringType.Name}.{property.Name}"));
        }
    }
}
