using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.EnumTax;
using Service.Models.IncomeReport;
using Service.Models.ShortOverUnload;
using Service.Services.BatchSearchCargo2;
using Service.Services.EtlCustomerWorkLoadReport;
using Service.Services.EtlCustomerWorkLoadReport.Domain;
using Service.Services.Job.IncomeJob;
using Service.Services.ShortOverUnload;
using Service.Services.TransferBagReport;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Data;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Xunit;

namespace Service.Tests.Reports
{
    /// <summary>以固定資料產生報表，並與基準檔比對工作表、儲存格內容與格式。</summary>
    public sealed class ReportSnapshotTests
    {
        private const string Start = "20260101", End = "20260102";

        private const string DetailColumns = "DATADATE I_DATA_TYPE TOTAL_BAG_NUMBER:int TOTAL_COUNT:int TOTAL_FEE:int TOTAL_GW:decimal TOTAL_OUT_BAG_NUMBER:int " +
            "TOTAL_OUT_PIECE:int TOTAL_PIECE:int TOTAL_PIECE_C3:int TOTAL_CCFEE:int TOTAL_TAX_C:int TOTAL_TAX_N:int TOTAL_TAX_Y:int ";

        private const string DayColumns = "TRAN_TYPE DATA_TYPE DESPATCH_NAME TOTAL_BAG_NUMBER:int TOTAL_BAG_NUMBERAdd:int TOTAL_CC:int TOTAL_CCAdd:int TOTAL_CCFEE:int TOTAL_CCFEEADD:int " +
            "TOTAL_COUNT:int TOTAL_COUNTAdd:int TOTAL_FEE2:int TOTAL_FEE2Add:int TOTAL_GW:decimal TOTAL_GWAdd:decimal TOTAL_TARIFF:int TOTAL_TARIFFADD:int TOTAL_TAX_N:int TOTAL_TAX_NADD:int TOTAL_TAX_Y:int TOTAL_TAX_YADD:int";

        private const string CargoColumns = "ETA:date I_DATA_TYPE CUSTOMER MAINNUMBER BL_NO TrackingNo I_SIGN_IN_TIME:date I_SIGN_OUT_TIME:date CargoUploadTime:date PdtTransName SignOutTimeCount:int TRANS_NAME " +
            "TRANS_NAME_NEW DELIVERYNO IMPORTER IM_PHONENO TRANS_MODIFY_TIME:date TRANS_STATUS_DESC FIELD_X ORDER_NO EXPRESS_NO";

        [Fact]
        public void 營收稅金統計() => Match("income-tax", workbook => Target.Call<IncomeJobService>("GetTaxReportSheet", "空快",
            Tables.Sample("TranType SOURCE TotalCount:int TotalTax:int TotalCountAdd:int TotalTaxAdd:int", 3, (row, seed) => row["TranType"] = seed < 3 ? "空快" : "海快"),
            Tables.Sample("TranType CUST_NAME TotalCount:int TotalTax:int TotalCountAdd:int TotalTaxAdd:int", 3, (row, seed) => row["TranType"] = seed < 3 ? "空快" : "海快"),
            workbook, Start, End));

        [Fact]
        public void 營收日統計() => Match("income-day", workbook =>
        {
            var service = Target.Create(typeof(IncomeJobService));
            Target.Call(service, "GetWorkbookStyle", workbook);
            Target.Call(service, "GetIncomeReportDay2Sheet", Tables.Sample(DayColumns, 4, (row, seed) =>
            {
                row["TRAN_TYPE"] = "進口空快";
                row["DATA_TYPE"] = seed < 3 ? "倉儲一" : "倉儲二";
            }).Select(), workbook, Start, End, "空快營收日統計表");
        });

        [Theory]
        [InlineData("GetIncomeDetailsSeaReportSheet", "TOTAL_CC:decimal TOTAL_TARIFF:decimal", "sea-status")]
        [InlineData("GetIncomeDetailsEtlReportSheet", "TOTAL_CC:int TOTAL_TARIFF:int", "etl-status")]
        public void 通關狀態彙總(string method, string columns, string name) => Match(name, workbook => Target.Call<IncomeJobService>(method, workbook,
            Tables.Sample($"{DetailColumns}{columns}", 4, (row, seed) =>
            {
                row["DATADATE"] = seed < 3 ? Start : End;
                row["I_DATA_TYPE"] = seed % 2 == 0 ? "倉儲一" : "倉儲二";
            }), "狀態彙總", Start, End));

        [Fact]
        public void 營收客戶成長率() => Match("income-rate", workbook => IncomeRateReport.GetIncomeRateReportSheet(workbook, "空快", Start, End,
            Rates(1, "甲", "乙"), Rates(4, "甲", "丙")));

        [Fact]
        public void 交接單統計() => Match("handover", workbook => Target.Call<TransferBagReportService>("GetHandoverReportSheet", workbook,
            Tables.Create("TransName DESPATCHNAME", new object[] { "新竹", "乙" }, new object[] { "新竹", "甲" }, new object[] { "新竹", "乙" }, new object[] { "黑貓", "甲" })));

        [Fact]
        public void 批量貨況依貼上的單號順序匯出()
        {
            var table = Tables.Sample(CargoColumns, 4, (row, seed) =>
            {
                row["TrackingNo"] = $"T{seed}";
                row["SignOutTimeCount"] = seed - 1;
                if (seed == 4) row["ETA"] = DBNull.Value;
            });
            var workbook = Private.Call<IWorkbook>(typeof(BatchSearchCargo2Service), "BuildWorkbook", table, new[] { "t3", "T1" });

            Assert.Equal(new[] { "T3", "T1", "T2", "T4" }, Enumerable.Range(1, 4).Select(row => workbook.GetSheetAt(0).GetRow(row).GetCell(5).StringCellValue));
            Snapshot.Match("batch-cargo.txt", Dump.Workbook(workbook), Folder());
        }

        [Theory]
        [InlineData(ShortOverUnloadDataSource.TaichungShortUnload, "short-unload")]
        [InlineData(ShortOverUnloadDataSource.TaichungOverUnload, "over-unload")]
        public void 短溢卸報告(ShortOverUnloadDataSource source, string name)
        {
            // 第一個主號 15 筆，超過一頁 14 筆。
            var rows = Enumerable.Range(1, 16).Select(seed => UnloadRow(seed, seed == 16 ? "M0" : "M1")).ToList();
            var vessels = new[] { "M0", "M1" }.ToDictionary(number => number, number => Sample.Of<ShortOverUnloadVessel>(1));

            var file = Private.Call<byte[]>(typeof(ShortOverUnloadService), "Export", rows, vessels, new DateTime(2026, 1, 2), source);

            Snapshot.Match($"{name}.txt", Dump.File(file), Folder());
        }

        [Fact]
        public void 短溢卸缺少資料依主號分號合併()
        {
            var vessels = new Dictionary<string, ShortOverUnloadVessel> { ["M1"] = Sample.Of<ShortOverUnloadVessel>(1) };
            List<ShortOverUnloadMissingData> Find(ShortOverUnloadDataSource source, params ShortOverUnloadRow[] rows) =>
                Private.Call<List<ShortOverUnloadMissingData>>(typeof(ShortOverUnloadService), "FindMissingData", rows.ToList(), vessels, source);

            var complete = UnloadRow(1, "M1");
            Assert.Empty(Find(ShortOverUnloadDataSource.TaichungShortUnload, complete));
            Assert.Empty(Find(ShortOverUnloadDataSource.TaichungOverUnload, complete));

            var first = UnloadRow(2, "M1");
            var second = UnloadRow(2, "M1");
            (first.ItemName, first.Cargo.Gw, second.ItemName, second.ContainerNo) = (" ", null, null, null);
            Assert.Equal("貨物名稱、櫃號", Assert.Single(Find(ShortOverUnloadDataSource.TaichungShortUnload, first, second)).MissingFields);
            Assert.Equal("毛重、櫃號", Assert.Single(Find(ShortOverUnloadDataSource.TaichungOverUnload, first, second)).MissingFields);

            // 數值零是有效資料。
            complete.Cargo.Gw = 0;
            Assert.Empty(Find(ShortOverUnloadDataSource.TaichungOverUnload, complete));
        }

        [Fact]
        public void 短卸範例檔填寫後可讀取且指出錯誤位置()
        {
            var headers = new object[] { "主提單號碼", "分提單號碼", "申報", "實到" };
            List<ShortOverUnloadRow> Read(params object[][] rows) => Private.Call<List<ShortOverUnloadRow>>(typeof(ShortOverUnloadService), "ReadExcel", Workbooks.Xlsx("短卸", rows));

            var row = Assert.Single(Read(headers, new object[] { "M1", "B1", 5, "x" }, new object[] { null, " ", null, null }));
            Assert.Equal(("M1", "B1", 5, 0), (row.MainNumber, row.BlNo, row.DeclaredQuantity, row.ActualQuantity));
            Assert.Contains("第 2 列", Assert.Throws<InvalidDataException>(() => Read(headers, new object[] { "M1", null, 1, 1 })).Message);
            Assert.Contains("第 2 欄需為「分提單號碼」", Assert.Throws<InvalidDataException>(() => Read(new object[] { "主提單號碼", "x" })).Message);
            Assert.Equal("Excel 沒有可匯入的短溢卸明細。", Assert.Throws<InvalidDataException>(() => Read(new object[][] { headers })).Message);
        }

        [Theory]
        [InlineData("新竹SPX", "2026-01-02 08:59", "SPX-01/02 PM")]
        [InlineData("萊爾富", "2026-01-02 09:00", "HL-01/02 AM")]
        [InlineData("新竹", "2026-01-02 13:00", "新竹-01/02 MM")]
        [InlineData("黑貓宅急便", "2026-12-31 18:00", "黑貓-01/01 PM")]
        public void 出倉時段標示(string transName, string time, string expected) =>
            Assert.Equal(expected, Target.Call<EtlCustomerWorkLoadReportService>("FormatWarehouseTimeLabel", transName, DateTime.Parse(time)));

        [Fact]
        public void 客戶作業量統計()
        {
            var details = new[] { ("B1", "C3"), ("B1", "C3"), ("B2", "未見"), ("B3", "A03"), ("B4", "B6F"), ("B5", null) }.Select((value, index) => new CustWorkLoadDetailModel
            {
                CustName = "客戶一", TransNo = 1, TransName = "新竹", Mainnumber = "M1", LineCode = index < 3 ? "L1" : "L2", BlNo = value.Item1, Remark = value.Item2,
                CargoPiece = 1, CargoWeight = 1.5, SignInTime = new DateTime(2026, 1, 2, 8, 0, 0), SignOutTime = value.Item1 == "B2" ? (DateTime?)null : new DateTime(2026, 1, 2, 14, index, 0)
            }).ToList();
            var service = Target.Create(typeof(EtlCustomerWorkLoadReportService));
            var arrive = new DataTable();

            Snapshot.Match("customer-workload.txt",
                $"報表一{Dump.Text(Target.Call(service, "CalculateCustWorkLoadReportData", details, arrive))}\n報表二{Dump.Text(Target.Call(service, "CalculateCustWorkLoadReport2Data", details, arrive, "2026-01-02", "2026-01-03"))}\n報表二超出日期{Dump.Text(Target.Call(service, "CalculateCustWorkLoadReport2Data", details, arrive, "2026-02-01", "2026-02-02"))}", Folder());
        }

        private static ShortOverUnloadRow UnloadRow(int seed, string mainNumber) => Sample.Of<ShortOverUnloadRow>(seed, row =>
        {
            row.MainNumber = mainNumber;
            row.Cargo.Items = Sample.List<ShortOverUnloadCargoItem>(2);
        });

        private static List<IncomeReportCustomerRateModel> Rates(int seed, params string[] customers) =>
            customers.Select((customer, index) => Sample.Of<IncomeReportCustomerRateModel>(seed + index, row => (row.TranType, row.DespatchName) = ("空快", customer))).ToList();

        private static void Match(string name, Action<IWorkbook> build, [CallerFilePath] string path = null)
        {
            var workbook = new XSSFWorkbook();
            build(workbook);
            Snapshot.Match($"{name}.txt", Dump.Workbook(workbook), Path.GetDirectoryName(path));
        }

        private static string Folder([CallerFilePath] string path = null) => Path.GetDirectoryName(path);
    }
}
