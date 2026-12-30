using Service.Data;
using Service.Services.Job.SeaTaxCheckJob;
using Service.Services.Job.ShipmentInboundProcessStageTransferJob;
using Service.Services.SearchCargo;
using Service.Services.ShipmentInboundCommon;
using Service.Services.TaxPortalCustomerService;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Jobs
{
    /// <summary>排程與查詢中不連線的判斷。</summary>
    public sealed class JobRuleTests
    {
        [Fact]
        public void 海快稅金檢核通知列出各作業區()
        {
            var times = new[] { ("TPCT", (DateTime?)new DateTime(2026, 1, 2, 8, 5, 9)) }.ToLookup(item => item.Item1, item => item.Item2);

            var text = Private.Call<string>(typeof(SeaTaxCheckJobService), "FormatReport", new DateTime(2026, 1, 2), times);

            Assert.StartsWith("2026-01-02海快稅金檢核\n<pre>執行時間", text);
            Assert.Contains("08：05：09", text);
            Assert.Equal(Enum.GetValues(typeof(EnumTax.SeaTaxType)).Length, text.Split('\n').Length - 1);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void 預先登記轉正式時沒有處理方式只更新退件原因與備註(bool hasProcessType)
        {
            var stage = Sample.Of<ShipmentInboundProcessStageEntity>(1);
            if (!hasProcessType) stage.ProcessType = null;
            var shipment = new ShipmentInboundEntity();
            var time = new DateTime(2026, 1, 2);

            Target.Call<ShipmentInboundProcessStageTransferJobService>("ApplyStageValues", stage, shipment, time, "tester");

            Assert.Equal((stage.ReturnReason, stage.Remark), (shipment.ReturnReason, shipment.Remark));
            Assert.Equal(hasProcessType ? (stage.ProcessType, stage.Fee, stage.CarNo, (DateTime?)time, "tester") : (null, null, null, null, null),
                (shipment.ProcessType, shipment.Fee, shipment.CarNo, shipment.ProcessTime, shipment.ProcessOpe));
        }

        [Theory]
        [InlineData(true, 100)]
        [InlineData(false, 7)]
        public void 預先登記轉正式時有處理方式才計算倉租費(bool hasProcessType, int expected)
        {
            var stage = Sample.Of<ShipmentInboundProcessStageEntity>(1);
            if (!hasProcessType) stage.ProcessType = null;
            var shipment = new ShipmentInboundEntity { InboundDate = new DateTime(2026, 1, 1), Size = "大", StorageFee = 7 };

            Target.Call<ShipmentInboundProcessStageTransferJobService>("ApplyStageValues", stage, shipment, new DateTime(2026, 1, 21, 8, 0, 0), "tester");

            Assert.Equal(expected, shipment.StorageFee);
        }

        [Fact]
        public void 電話查詢涵蓋常見的國碼與連字號寫法()
        {
            // 0900000000 為虛構號碼。
            Assert.Equal(new[]
            {
                "0900000000", "900000000", "8860900000000", "886900000000", "+8860900000000", "+886900000000", "886-09-0000-0000", "886-9-0000-0000",
                "+886-09-0000-0000", "+886-9-0000-0000", "008860900000000", "00886900000000"
            }, (List<string>)Target.Call<SearchCargoService>("BuildPhoneCandidates", "0900000000"));
        }

        [Fact]
        public void 稅金網站密碼包含四種字元且長度固定()
        {
            var service = Target.Create(typeof(TaxPortalCustomerService));
            var passwords = Enumerable.Range(0, 200).Select(_ => (string)Target.Call(service, "GeneratePlainPassword")).ToList();

            Assert.All(passwords, password =>
            {
                Assert.Equal(12, password.Length);
                Assert.Contains(password, char.IsLower);
                Assert.Contains(password, char.IsUpper);
                Assert.Contains(password, char.IsDigit);
                Assert.Contains(password, character => !char.IsLetterOrDigit(character));
            });
            Assert.Equal(passwords.Count, passwords.Distinct().Count());
        }

        [Theory]
        [InlineData("sftp://localhost/a/%E5%9C%96.JPG", ".JPG")]
        [InlineData(@"C:\a\b.jpg", "")]
        [InlineData(null, "")]
        public void 異常圖片只認SFTP路徑(string path, string expected) =>
            Assert.Equal(expected, Target.Call<ShipmentInboundExceptionImageStorageService>("GetExtension", path));
    }
}
