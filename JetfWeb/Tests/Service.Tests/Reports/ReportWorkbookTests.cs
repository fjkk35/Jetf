using iTextSharp.text.pdf;
using iTextSharp.text.pdf.parser;
using NPOI.SS.UserModel;
using Service.Models;
using Service.Models.DownloadEtlNew;
using Service.Models.IncomeReport;
using Service.Services;
using Service.Services.DownloadEtlNew;
using Service.Services.ShipmentInboundWarehouseCodImport;
using Service.Services.WorkLoad;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.CompilerServices;
using Xunit;

namespace Service.Tests.Reports
{
    /// <summary>以固定的查詢結果產生各功能下載的 Excel 與 PDF，並與基準檔比對。</summary>
    public sealed class ReportWorkbookTests
    {
        private const string Start = "20260101", End = "20260102";

        [Fact]
        public void 營收報表() => Match("income-report", workbook =>
        {
            var service = Target.Create(typeof(IncomeService));
            Target.Call(service, "GetIncomeReportDaySheet", workbook, ReportSamples.Table("IncomeReport_Day"), Start, End);
            Target.Call(service, "GetIncomeReportDay2Sheet", workbook, ReportSamples.Table("IncomeReport_Day2"), Start, End);
            Target.Call(service, "GetIncomeReportDay2RateSheet", workbook, "空快", Start, End, Rates(1, "甲", "乙"), Rates(4, "甲", "丙"));
            Target.Call(service, "GetIncomeReportDetailsSheet", workbook, ReportSamples.Table("IncomeReport_Details"), Start, End);
        });

        [Fact]
        public void 營收報表到港日() => Match("income-eta", Target.Call<IncomeService>("BuildIncomeETAReportWorkbook", ReportSamples.Table("IncomeETAReport_Type"),
            ReportSamples.Table("IncomeETAReport"), ReportSamples.Table("IncomeETAReport_Day"), ReportSamples.Table("IncomeETAReport_Day2"), Start, End));

        [Theory]
        [InlineData("Sea", "SEA")]
        [InlineData("Etl", "ETL")]
        public void 營收總表及明細表(string name, string source) => Match($"income-details-{source}", Target.Call<IncomeService>($"BuildIncomeDetails{name}ReportWorkbook",
            ReportSamples.Table($"IncomeDetailsReport:{source}"), ReportSamples.Table($"IncomeDetails:{source}"), Start, End));

        [Theory]
        [InlineData("GetCCStatusSetReportSheet", "SEA")]
        [InlineData("GetCCStatusEtlReportSheet", "ETL")]
        public void 通關狀態彙總表(string method, string source) => Match($"clearance-status-{source}", workbook =>
            Target.Call<WorkLoadService>(method, workbook, ReportSamples.Table($"IncomeDetailsReport:{source}"), "狀態彙總", Start, End));

        [Fact]
        public void 空快錯單袋號() => Match("etl-bag-no", workbook => Target.Call<WorkLoadService>("GetEtlBagNoSheet", workbook, ReportSamples.Table("GetEtlBagNo"), "空快錯單袋號"));

        [Fact]
        public void 空快清關主號明細表依主號分頁() => Match("ccl-main", Target.Call<CCLWorkService>("BuildETLCCLMainDetailsWorkbook", ReportSamples.Table("GetOrder_Cargo_Manifest"), Start, End));

        [Theory]
        [InlineData("GetB6FUnpackingDetailsSheet", "GetB6F_Unpacking_Upload", "b6f-etl")]
        [InlineData("GetB6FSeaUnpackingDetailsSheet", "GetB6F_Sea_Unpacking_Upload", "b6f-sea")]
        [InlineData("GetUnpackingDetailsSheet", "GetPdtUnpacking", "unpacking")]
        public void 拆袋明細表(string method, string query, string name) => Match(name, workbook =>
            Target.Call<CCLWorkService>(method, workbook, ReportSamples.Table(query), "拆袋明細表", Start, End));

        [Fact]
        public void 掃貨上車交接單()
        {
            var service = Target.Create(typeof(CCLWorkService));
            var workbook = (IWorkbook)Target.Call(service, "GetScanCargoDetailsWorkbook", ReportSamples.Table("ScanCargo"), ReportSamples.Table("ScanCargoExclude"));
            var requested = new List<string>();
            Func<List<string>, Dictionary<string, string>> getProcess = numbers =>
            {
                requested.AddRange(numbers);
                return new Dictionary<string, string> { ["G2"] = "3", ["G3"] = "4" };
            };

            Target.Call(service, "GetClearanceInfoScanCargoDetailsSheet", workbook, ReportSamples.Table("GetClearanceInfoScanCargoDetails"),
                ReportSamples.Table("GetClearanceInfoScanCargoCustomer"), getProcess);

            // 只查已出倉但沒有刷槍的併袋號；同袋號有多筆時不列併袋號。
            Assert.Equal(new[] { "G2", "G3", "G8" }, requested);
            Match("scan-cargo", workbook);
        }

        [Fact]
        public void 掃貨上車簽收單依派件公司與每頁一百筆分頁()
        {
            var content = new CCLWorkService(null, new Microsoft.Data.SqlClient.SqlConnection()).GetPdf(ReportSamples.Table("GetScanCargoDetailsPdf"), "2026/01/02");

            using (var reader = new PdfReader(content))
            {
                var pages = Enumerable.Range(1, reader.NumberOfPages).Select(page => PdfTextExtractor.GetTextFromPage(reader, page)).ToList();
                Assert.Equal(new[] { "派件公司：", "派件公司：乙物流", "派件公司：甲物流", "派件公司：甲物流" },
                    pages.Select(text => text.Split('\n').Single(line => line.StartsWith("派件公司：", StringComparison.Ordinal)).Trim()));
                Assert.All(pages, text => Assert.Contains("日期：2026/01/02", text));
                Assert.Contains("Data100", pages[2]);
                Assert.DoesNotContain("Data101", pages[2]);
                Assert.Contains("Data101", pages[3]);
            }
        }

        [Fact]
        public void 蝦皮預約入倉() => Match("shopee", workbook => Target.Call<CargoService>("GetBatchSearchCargoShopeeSheet", workbook, ReportSamples.Table("GetBatchSearchCargo2"), "Details"));

        [Fact]
        public void 處置說明()
        {
            var rows = Sample.List<ProcessReportRowModel>(3);
            var last = rows[2];
            last.Eta = last.ISignInTime = last.ISignOutTime = last.CreateDateTime = last.FinishDateTime = null;
            last.Remark = null;

            Match("process", Target.Call<CargoService>("GetProcessWorkbook", rows));
        }

        [Fact]
        public void 開立電子發票() => Match("invoice", workbook => Target.Call<InvoiceService>("GetInvoiceWorkSheet", workbook, ReportSamples.Table("GetInvoiceWork"), "開立電子發票作業"));

        [Fact]
        public void 菜鳥包稅稅金方式修改() => Match("cainiao-tax-edit", workbook =>
            Target.Call<UploadService>("GetCainiaoTaxEditSheet", workbook, ReportSamples.Table("GetCainiaoTaxEdit"), "菜鳥包稅稅金方式修改"));

        [Theory]
        [InlineData("GetSeaModifyGWorkbook", "SeaModifyGReport", "tax-modify-g")]
        [InlineData("GetSeaModifyWorkbook", "SeaModifyReport", "tax-modify")]
        public void 稅金調整明細表(string method, string query, string name) => Match(name, Target.Call<DownloadService>(method, ReportSamples.Table(query)));

        [Fact]
        public void 空運物流代收檔()
        {
            var rows = Sample.List<DownloadEtlNewReportItem>(4, (row, seed) => row.IncludeTax = "NYDC".Substring(seed - 1, 1));
            rows[3].BagNumber = null;

            Match("etl-tax", Target.Call<DownloadEtlNewService>("GetEtlWorkbook", rows, false));
            Match("etl-tax-error", Target.Call<DownloadEtlNewService>("GetEtlWorkbook", rows, true));
            Match("etl-tax-special", Target.Call<DownloadEtlNewService>("GetEtlSpecialWorkbook", rows));
        }

        [Theory]
        [InlineData("1", "新竹物流", "20260101-菜鳥新竹-票.xlsx")]
        [InlineData("1", "新瑞宅配", "20260101-菜鳥全速配-票.xlsx")]
        [InlineData("1", "圓通自取", "20260101-菜鳥圓通-票.xlsx")]
        [InlineData("2", "新竹物流", "20260101-下午菜鳥新竹-票.xlsx")]
        [InlineData("2", "新瑞宅配", "20260101-下午菜鳥全速配-票.xlsx")]
        [InlineData("2", "圓通自取", "20260101-下午菜鳥圓通-票.xlsx")]
        [InlineData("3", "新竹物流", "20260101-菜鳥當配-票.xlsx")]
        [InlineData("3", "圓通自取", "20260101-菜鳥圓通-票.xlsx")]
        [InlineData("3", "新瑞宅配", "")]
        [InlineData("4", "新竹物流", "")]
        [InlineData("1", "其他", "")]
        public void 空運物流代收檔檔名(string timeBetween, string company, string expected) =>
            Assert.Equal(expected, Target.Call<DownloadEtlNewService>("GetEtlFileName", Start, timeBetween, company));

        [Theory]
        [InlineData("1", "20260101-菜鳥-特殊客戶(收客匯款)-票.xlsx")]
        [InlineData("2", "20260101-下午菜鳥-特殊客戶(收客匯款)-票.xlsx")]
        [InlineData("3", "20260101-菜鳥當配-特殊客戶(收客匯款)-票.xlsx")]
        [InlineData("4", "")]
        public void 空運特殊客戶檔名(string timeBetween, string expected) =>
            Assert.Equal(expected, Target.Call<DownloadEtlNewService>("GetEtlSpecialFileName", Start, timeBetween));

        [Fact]
        public void 倉庫代收範例檔() => Snapshot.Match("warehouse-cod-example.txt", Dump.File((byte[])Target.Call<ShipmentInboundWarehouseCodImportService>("CreateExample")), Folder());

        [Fact]
        public void 驗證碼為指定長度的數字()
        {
            var codes = Enumerable.Range(0, 20).Select(_ => new CaptchaService().CreateCode(5)).ToList();

            Assert.All(codes, code => Assert.Matches("^[0-9]{5}$", code));
            Assert.True(codes.Distinct().Count() > 1);
        }

        private static List<IncomeReportCustomerRateModel> Rates(int seed, params string[] customers) => customers
            .Select((customer, index) => Sample.Of<IncomeReportCustomerRateModel>(seed + index, model => model.DespatchName = customer)).ToList();

        private static void Match(string name, Action<IWorkbook> write)
        {
            var workbook = new NPOI.XSSF.UserModel.XSSFWorkbook();
            write(workbook);
            Match(name, workbook);
        }

        private static void Match(string name, object workbook) => Snapshot.Match($"{name}.txt", Dump.Workbook((IWorkbook)workbook), Folder());

        private static string Folder([CallerFilePath] string path = null) => System.IO.Path.GetDirectoryName(path);
    }
}
