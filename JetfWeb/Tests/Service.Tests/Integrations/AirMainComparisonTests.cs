using NPOI.XSSF.UserModel;
using Service.Services.AirMainComparison;
using Service.Services.AirMainComparison.Domain;
using Service.Services.Tact.Domain;
using Service.Tests.Support;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Xunit;

namespace Service.Tests.Integrations
{
    /// <summary>FTZ、TACT 主號查詢結果與上傳檔的比對。查詢結果由測試建立，不連線。</summary>
    public sealed class AirMainComparisonTests
    {
        private readonly AirMainComparisonService _service = (AirMainComparisonService)Target.Create(typeof(AirMainComparisonService));

        [Fact]
        public void 上傳檔只讀收單註記為X且有主號袋號的明細()
        {
            var data = _service.ReadUploadData(Upload());

            Assert.Equal(new[] { ("B1", ""), ("B2", "ZZZA") }, data.DetailRows.Select(row => (row.BagNo, row.Remark)));
            var summary = Assert.Single(data.SummaryRows);
            Assert.Equal(("M1", "10", "BR1"), (summary.Mwb, summary.TotalPiece, summary.FlightNumber));
        }

        [Fact]
        public void 上傳檔缺少頁籤或內容時指出原因()
        {
            Assert.Empty(_service.ReadUploadData(null).DetailRows ?? new List<AirMainUploadExcelRow>());
            Assert.StartsWith("上傳檔案內容為空", Assert.Throws<Exception>(() => _service.ReadUploadData(new MemoryStream())).Message);
            Assert.Equal("找不到 Excel 頁籤：明細",
                Assert.Throws<Exception>(() => _service.ReadUploadData(Workbooks.Xlsx("其他", new object[] { "x" }))).Message);
        }

        [Fact]
        public void 未收單排除已出現的分號與袋號()
        {
            var item = Item();
            var rows = Unreceived(item, Row("h1"), Row("BAG1"), Row("Q1"), Row("EXP1"), Row("NEW"), Row(" "));
            Assert.Equal(new[] { "NEW" }, rows.Select(row => row.BagNo));
        }

        [Fact]
        public void 一分號多件需全部未收單才保留()
        {
            var partial = Row("N1");
            partial.OneHwbMultiPieceHwb = "N1，H1";
            var complete = Row("N2");
            complete.OneHwbMultiPieceHwb = "N2, n3";

            Assert.Equal(new[] { "N2", "N3" }, Unreceived(Item(), partial, complete, Row("N3")).Select(row => row.BagNo));
        }

        [Fact]
        public void 查詢失敗的主號不產生未收單()
        {
            var item = Item();
            item.ErrorMessage = "查詢失敗";
            Assert.Empty(Unreceived(item, Row("NEW")));
        }

        [Fact]
        public void ZZZA依是否在未進倉明細分為收單與進倉()
        {
            var lookup = Lookup(Row("H1", "ZZZA"), Row("Q1", "ZZZA"), Row("NEW", "ZZZA"), Row("H1"));
            List<AirMainUploadExcelRow> Call(string method) => (List<AirMainUploadExcelRow>)Target.Call(_service, method, Item(), lookup);

            Assert.Equal("H1", Assert.Single(Call("GetZzzaReceivedRows")).BagNo);
            Assert.Equal("Q1", Assert.Single(Call("GetZzzaGciRows")).BagNo);
        }

        [Fact]
        public void 匯出結果與基準檔一致()
        {
            var normal = Item();
            (normal.Customer, normal.ReceivedPieceCount, normal.UnreceivedCount) = ("客戶一", 8, 2);
            normal.TransNameCounts = new Dictionary<string, int> { ["新竹"] = 2 };
            normal.UnreceivedRows = new List<AirMainUploadExcelRow> { Row("NEW") };
            // 狀態有值的資料不需再查 A03、B6F，因此不會連線資料庫。
            (normal.UnreceivedRows[0].TransName, normal.UnreceivedRows[0].Status) = ("新竹", "已查驗");
            var mismatch = Item();
            (mismatch.Mwb, mismatch.ReceivedPieceCount, mismatch.UnreceivedCount) = ("M2", 1, 1);
            var failed = new TactMainQueryViewModel { Mwb = "M3", ErrorMessage = "查詢失敗" };
            var upload = _service.ReadUploadData(Upload());
            upload.SummaryRows.Add(new AirMainUploadSummaryRow { Mwb = "M2", TotalPiece = "9" });

            var workbook = _service.CreateExportWorkbook("", new IAirMainComparisonItem[] { normal, mismatch, failed }, upload);

            Snapshot.Match("air-main-comparison.txt", Dump.Workbook(workbook), Directory());
        }

        private List<AirMainUploadExcelRow> Unreceived(TactMainQueryViewModel item, params AirMainUploadExcelRow[] rows) =>
            ((Dictionary<IAirMainComparisonItem, List<AirMainUploadExcelRow>>)Target.Call(_service, "GetUnreceivedRowsByItem", new IAirMainComparisonItem[] { item }, Lookup(rows)))
                .SelectMany(entry => entry.Value).ToList();

        private static Dictionary<string, List<AirMainUploadExcelRow>> Lookup(params AirMainUploadExcelRow[] rows) =>
            new Dictionary<string, List<AirMainUploadExcelRow>> { ["M1"] = rows.ToList() };

        private static AirMainUploadExcelRow Row(string bagNo, string remark = "") =>
            new AirMainUploadExcelRow { Mwb = "M1", BagNo = bagNo, BagCount = "1", Remark = remark };

        private static TactMainQueryViewModel Item() => new TactMainQueryViewModel
        {
            Mwb = "M1",
            Rows = new List<MainRow> { new MainRow { Hwb = "Q1", ExpBagNo = "EXP1" } },
            NotGciDetails = new List<TactMainNoDetailModel> { new TactMainNoDetailModel { TrackingNo = "H1", BagNumber = "BAG1", DeclNo = "D1", Piece = 3, GciPiece = 1, TransName = "新竹" } }
        };

        private static MemoryStream Upload()
        {
            var workbook = new XSSFWorkbook();
            void Add(string name, params object[][] rows)
            {
                var sheet = workbook.CreateSheet(name);
                for (var row = 0; row < rows.Length; row++)
                    for (var column = 0; column < rows[row].Length; column++)
                        if (rows[row][column] != null) Workbooks.Set(sheet, row, column, rows[row][column]);
            }

            Add("明細", new object[] { "袋號", "袋數", "主號", "分艙單收單註記", "1分號多件之分號", "備註" },
                new object[] { "B1", 1, "M1", "X", null, null }, new object[] { "B2", 1, "M1", "x", null, "ZZZA" },
                new object[] { "B3", 1, "M1", "Y", null, null }, new object[] { null, 1, "M1", "X", null, null });
            Add("主號2", new object[] { "主號", "總件數", "傳輸時間", "進口日期", "航機班次" }, new object[] { "M1", 10, "2026/01/02 08:00", "2026/01/02", "BR1" }, new object[] { null, 5, null, null, null });
            using (var output = new MemoryStream())
            {
                workbook.Write(output);
                return new MemoryStream(output.ToArray());
            }
        }

        private static string Directory([CallerFilePath] string path = null) => Path.GetDirectoryName(path);
    }
}
