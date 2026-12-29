using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Service.Data;
using System;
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
