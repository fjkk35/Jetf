using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Service.Data;
using System;
using System.Linq;
using Xunit;

namespace JetfData.Tests
{
    /// <summary>DbContext 註冊。只檢查連線字串，不開啟連線。</summary>
    public sealed class AddJetfDataTests
    {
        [Fact]
        public void 資料中心沿用主連線並只切換資料庫()
        {
            using var provider = new ServiceCollection()
                .AddJetfData("Server=unit-test.invalid;Database=jetf;User ID=tester;Password=fake;Encrypt=True;TrustServerCertificate=True")
                .BuildServiceProvider();
            using var scope = provider.CreateScope();

            var jetf = new SqlConnectionStringBuilder(scope.ServiceProvider.GetRequiredService<JetfDbContext>().Database.GetConnectionString());
            var dataCenter = new SqlConnectionStringBuilder(scope.ServiceProvider.GetRequiredService<DataCenterDbContext>().Database.GetConnectionString());

            Assert.Equal("jetf", jetf.InitialCatalog);
            Assert.Equal("DATA_CENTER", dataCenter.InitialCatalog);
            dataCenter.InitialCatalog = jetf.InitialCatalog;
            Assert.True(jetf.EquivalentTo(dataCenter));
        }

        [Fact]
        public void 直接連線與DbContext使用相同的設定()
        {
            using var provider = new ServiceCollection()
                // 沒有寫 Application Name 時 EF Core 會自動加上。
                .AddJetfData<TaxPortalJetfDbContext>("Server=unit-test.invalid;Database=jetf;User ID=tester;Password=fake;Application Name=JetfData.Tests")
                .BuildServiceProvider();
            using var scope = provider.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<JetfDbContext>();
            using var connection = scope.ServiceProvider.GetRequiredService<JetfConnectionFactory>().CreateConnection();

            Assert.IsType<TaxPortalJetfDbContext>(context);
            Assert.True(new SqlConnectionStringBuilder(context.Database.GetConnectionString()).EquivalentTo(new SqlConnectionStringBuilder(connection.ConnectionString)));
        }

        [Fact]
        public void 清單條件直接寫在SQL中()
        {
            using var provider = new ServiceCollection().AddJetfData("Server=unit-test.invalid;Database=jetf").BuildServiceProvider();
            using var scope = provider.CreateScope();
            var ids = Enumerable.Range(1, 3000).ToList();

            using var command = scope.ServiceProvider.GetRequiredService<JetfDbContext>().ShipmentInbounds.Where(item => ids.Contains(item.Id)).CreateDbCommand();

            Assert.Empty(command.Parameters);
            Assert.Contains("IN (1, 2, 3,", command.CommandText);
            Assert.DoesNotContain("OPENJSON", command.CommandText);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void 未設定連線時不能註冊(string connection)
        {
            Assert.Throws<ArgumentException>(() => new ServiceCollection().AddJetfData(connection));
        }
    }
}
