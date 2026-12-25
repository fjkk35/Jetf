using Service.Services.ReconciliationInvoice;
using Service.Services.ReconciliationInvoice.Domain;
using Service.Services.ReconciliationTaxCustomerAdjustment;
using Service.Services.ReconciliationTaxCustomerAdjustment.Domain;
using Service.Services.ReconciliationTaxDlvInvAdjustment;
using Service.Services.ReconciliationTaxDlvInvAdjustment.Domain;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Service.Tests.Uploads
{
    /// <summary>發票、稅金客戶與物流貨號調整的上傳檔。</summary>
    public sealed class ReconciliationUploadTests : IDisposable
    {
        private readonly TemporaryDirectory _directory = new TemporaryDirectory();

        [Fact]
        public void 發票上傳檢查必填日期與重複()
        {
            var path = Workbooks.Save(_directory, new object[] { "發票類別", "開立日期", "發票號碼", "分提單號", "物流貨號" },
                new object[] { "三聯", new DateTime(2026, 1, 2), "AB1", " t1 ", "D1" },
                new object[] { "三聯", "日期錯誤", null, "T1", "d1" },
                new object[] { null, null, null, null, " " },
                new object[] { null, null, "AB3", "T3", null });

            var rows = (List<ReconciliationInvoiceUploadRow>)Target.Call<ReconciliationInvoiceService>("ReadExcelFile", path);
            Private.Call(typeof(ReconciliationInvoiceService), "ValidateRows", rows);

            Assert.Equal(new[] { 2, 3, 5 }, rows.Select(row => row.RowNo));
            Assert.Equal(new DateTime(2026, 1, 2), rows[0].InvoiceDate);
            Assert.Equal(new[] { "分提單號及物流貨號重複", "開立日期格式錯誤；發票號碼必填；分提單號及物流貨號重複", "發票類別必填；開立日期必填；物流貨號必填" }, rows.Select(row => row.FailReason));
        }

        [Fact]
        public void 刪除發票由表頭定位欄位()
        {
            var path = Workbooks.Save(_directory, new object[] { "說明" }, new object[] { "物流貨號", "其他", "分提單號" }, new object[] { "D1", "x", "T1" }, new object[] { null, "x", null });

            var row = Assert.Single((List<ReconciliationInvoiceUploadRow>)Target.Call<ReconciliationInvoiceService>("ReadDeleteExcelFile", path));

            Assert.Equal((3, "T1", "D1"), (row.RowNo, row.TrackingNo, row.DlvInv));
            var invalid = Workbooks.Save(_directory, new object[] { "分提單號" });
            Assert.Equal("找不到分提單號及物流貨號表頭，請確認 Excel 格式",
                Assert.Throws<InvalidOperationException>(() => Target.Call<ReconciliationInvoiceService>("ReadDeleteExcelFile", invalid)).Message);
        }

        [Fact]
        public void 稅金客戶調整檢查必填與重複()
        {
            var stream = Workbooks.Xlsx("工作表1", new object[] { "新客戶代號", "分提單號", "物流貨號" }, new object[] { "00001", "T1", "D1" }, new object[] { null, "t1", "d1" }, new object[] { null, null, null });

            var rows = Private.Call<List<ReconciliationTaxCustomerAdjustmentUploadRow>>(typeof(ReconciliationTaxCustomerAdjustmentService), "ReadUploadRows", stream);
            Private.Call(typeof(ReconciliationTaxCustomerAdjustmentService), "ValidateRows", rows);

            Assert.Equal(new[] { ("00001", "分提單號及物流貨號重複"), ("", "新客戶代號必填；分提單號及物流貨號重複") }, rows.Select(row => (row.NewCustomerCode, row.Status)));
        }

        [Fact]
        public void 稅金物流貨號調整檢查必填與重複()
        {
            var stream = Workbooks.Xlsx("工作表1", new object[] { "分提單號", "舊物流貨號", "新物流貨號" }, new object[] { "T1", "D1", "N1" }, new object[] { "T1", "D1", null }, new object[] { null, "D2", "N2" });

            var rows = Private.Call<List<ReconciliationTaxDlvInvAdjustmentUploadRow>>(typeof(ReconciliationTaxDlvInvAdjustmentService), "ReadUploadRows", stream);
            Private.Call(typeof(ReconciliationTaxDlvInvAdjustmentService), "ValidateRows", rows);

            Assert.Equal(new[] { "分提單號及舊物流貨號重複", "新物流貨號必填；分提單號及舊物流貨號重複", "分提單號必填" }, rows.Select(row => row.Status));
        }

        [Theory]
        [InlineData(typeof(ReconciliationTaxCustomerAdjustmentService))]
        [InlineData(typeof(ReconciliationTaxDlvInvAdjustmentService))]
        public void 稅金調整的範例檔可直接上傳而缺少表頭時拒絕(Type service)
        {
            var template = (byte[])Target.Call(Target.Create(service), "ExportTemplate");

            Assert.Equal(1, ((System.Collections.ICollection)Private.Call(service, "ReadUploadRows", new MemoryStream(template))).Count);
            Assert.StartsWith("找不到完整表頭", Assert.Throws<InvalidDataException>(() =>
                Private.Call(service, "ReadUploadRows", Workbooks.Xlsx("工作表1", new object[] { "分提單號" }))).Message);
        }

        public void Dispose() => _directory.Dispose();
    }
}
