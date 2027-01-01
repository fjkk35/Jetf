using NPOI.XSSF.UserModel;
using Service.Services.SeaShenzhenBill;
using Service.Services.SeaShenzhenBill.Domain;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Service.Tests.Uploads
{
    /// <summary>新遞帳單上傳檔（新竹物流請款明細）的讀取與檢查。</summary>
    public sealed class SeaShenzhenBillReaderTests : IDisposable
    {
        private static readonly string[] Headers =
        {
            "請款客代_主代號", "請款客代_次代號", "請款客代_檢查碼", "發送日", "明細表號", "明細表號次代號", "明細表號修正碼", "發送站", "出貨人", "到著站", "收貨人",
            "總件數", "總重量KG", "本款", "接費", "送費", "特服費", "聯運費", "附加費用", "請款金額", "請款書號碼", "客戶用傳票_管理號碼", "明細表種類", "客戶名稱", "請款站所"
        };

        private readonly TemporaryDirectory _directory = new TemporaryDirectory();

        [Fact]
        public void 讀取全部欄位()
        {
            var bill = Assert.Single(Read(Row(7000000001)).Bills);

            Assert.Equal(("100001", "18", "8"), (bill.BillCustMainNo, bill.BillCustSubNo, bill.BillCustCheckNo));
            Assert.Equal((new DateTime(2026, 12, 1), "7000000001", "0", "1"), (bill.ShipDate, bill.JetfSerial, bill.SerialSubNo, bill.SerialRevisionNo));
            Assert.Equal(("發送", "出貨", "到著", "收貨"), (bill.SendStation, bill.Sender, bill.ArrivalStation, bill.ReceiverName));
            Assert.Equal((2, 30.5m, 76m, 1m, 2m, 3m, 4m, 44m, 130m),
                (bill.Quantity, bill.Gw, bill.BaseFee, bill.PickupFee, bill.DeliveryFee, bill.SpecialServiceFee, bill.IntermodalFee, bill.AdditionalFee, bill.BillAmount));
            Assert.Equal(("B001", "R001", "元付", "客戶", "站所"), (bill.BillNo, bill.CustomerRefNo, bill.BillType, bill.CustName, bill.BillStation));
        }

        [Theory]
        [InlineData("20261205")]
        [InlineData("2026/12/5")]
        [InlineData("2026-12-05")]
        [InlineData(20261205)]
        public void 發送日接受文字與數字(object value) => Assert.Equal(new DateTime(2026, 12, 5), Assert.Single(Read(Row(1, ("發送日", value))).Bills).ShipDate);

        [Fact]
        public void 發送日接受日期儲存格() =>
            Assert.Equal(new DateTime(2026, 12, 5), Assert.Single(Read(Row(1, ("發送日", new DateTime(2026, 12, 5)))).Bills).ShipDate);

        [Fact]
        public void 略過空白列且金額可含千分位()
        {
            var data = Read(Row(1, ("請款金額", "1,234")), new object[Headers.Length], Row(2));

            Assert.Empty(data.Errors);
            Assert.Equal(new[] { 1234m, 130m }, data.Bills.Select(x => x.BillAmount));
        }

        [Theory]
        [InlineData("明細表號", null, "明細表號必填")]
        [InlineData("發送日", null, "發送日必填")]
        [InlineData("發送日", "20261301", "發送日格式錯誤")]
        [InlineData("總件數", "1.5", "總件數需為整數")]
        [InlineData("總件數", "一", "總件數需為數字")]
        [InlineData("總重量KG", null, "總重量KG必填")]
        [InlineData("附加費用", "x", "附加費用需為數字")]
        [InlineData("請款金額", null, "請款金額必填")]
        public void 欄位不正確時列出原因(string header, string value, string reason)
        {
            var error = Assert.Single(Read(Row(1), Row(2, (header, value))).Errors);

            Assert.Equal((3, reason), (error.RowNo, error.FailReason));
        }

        [Fact]
        public void 同一列多個錯誤合併在同一筆()
        {
            var error = Assert.Single(Read(Row(1, ("請款金額", null), ("聯運費", "x"))).Errors);

            Assert.Equal("聯運費需為數字；請款金額必填", error.FailReason);
        }

        [Fact]
        public void 非必填文字可空白()
        {
            var data = Read(Row(1, ("客戶用傳票_管理號碼", null), ("收貨人", " ")));

            Assert.Empty(data.Errors);
            Assert.Equal((string.Empty, string.Empty), (Assert.Single(data.Bills).CustomerRefNo, data.Bills[0].ReceiverName));
        }

        [Fact]
        public void 格式錯誤的列也檢查明細表號重複() =>
            Assert.Equal(new[] { (2, "聯運費需為數字"), (2, "明細表號在 Excel 內重複（第 2、3 列）"), (3, "明細表號在 Excel 內重複（第 2、3 列）") },
                Read(Row(1, ("聯運費", "x")), Row(1)).Errors.Select(x => (x.RowNo, x.FailReason)));

        [Fact]
        public void 檔案內明細表號重複()
        {
            var errors = Read(Row(1), Row(2), Row(1)).Errors;

            Assert.Equal(new[] { 2, 4 }, errors.Select(x => x.RowNo));
            Assert.All(errors, error => Assert.Equal("明細表號在 Excel 內重複（第 2、4 列）", error.FailReason));
        }

        [Fact]
        public void 缺少欄位時列出欄位名稱()
        {
            var path = Workbooks.Save(_directory, Headers.Where(x => x != "聯運費" && x != "附加費用").ToArray<object>());
            Assert.Equal("Excel 欄位格式不正確，缺少欄位：聯運費、附加費用", Assert.Throws<InvalidDataException>(() => SeaShenzhenBillReader.Read(path)).Message);

            path = Workbooks.Save(_directory, new object[] { "其他檔案" });
            Assert.Equal("Excel 欄位格式不正確，找不到「明細表號」欄位", Assert.Throws<InvalidDataException>(() => SeaShenzhenBillReader.Read(path)).Message);
        }

        [Fact]
        public void 範例檔可以直接上傳()
        {
            var path = _directory.Combine("example.xlsx");
            File.WriteAllBytes(path, SeaShenzhenBillExample.Create());

            var data = SeaShenzhenBillReader.Read(path);

            Assert.Empty(data.Errors);
            var bill = Assert.Single(data.Bills);
            Assert.Equal(("123456", "01", "1"), (bill.BillCustMainNo, bill.BillCustSubNo, bill.BillCustCheckNo));
            Assert.Equal((new DateTime(2026, 12, 1), "1234567890", "0", "0"), (bill.ShipDate, bill.JetfSerial, bill.SerialSubNo, bill.SerialRevisionNo));
            Assert.Equal(("台北", "範例出貨人", "台中", "範例收貨人"), (bill.SendStation, bill.Sender, bill.ArrivalStation, bill.ReceiverName));
            Assert.Equal((1, 50m, 90m, 0m, 0m, 0m, 0m, 44m, 134m),
                (bill.Quantity, bill.Gw, bill.BaseFee, bill.PickupFee, bill.DeliveryFee, bill.SpecialServiceFee, bill.IntermodalFee, bill.AdditionalFee, bill.BillAmount));
            Assert.Equal(("2026120001", "EXAMPLE0001", "元付", "範例客戶", "台北"), (bill.BillNo, bill.CustomerRefNo, bill.BillType, bill.CustName, bill.BillStation));
        }

        [Fact]
        public void 範例檔的欄位順序與上傳格式相同()
        {
            using (var stream = new MemoryStream(SeaShenzhenBillExample.Create()))
            {
                var sheet = new XSSFWorkbook(stream).GetSheetAt(0);

                Assert.Equal(Headers, sheet.GetRow(0).Cells.Select(x => x.StringCellValue));
                Assert.Equal(1, sheet.LastRowNum);
            }
        }

        public void Dispose() => _directory.Dispose();

        private SeaShenzhenBillUploadData Read(params object[][] rows) =>
            SeaShenzhenBillReader.Read(Workbooks.Save(_directory, rows.Prepend(Headers.ToArray<object>()).ToArray()));

        /// <summary>依欄位順序建立一列；values 取代指定欄位的內容。</summary>
        private static object[] Row(long serial, params (string Header, object Value)[] values)
        {
            var row = new object[]
            {
                "100001", "18", "8", "20261201", serial, "0", "1", "發送", "出貨", "到著", "收貨",
                2, 30.5, 76, 1, 2, 3, 4, 44, 130, "B001", "R001", "元付", "客戶", "站所"
            };
            foreach (var (header, value) in values)
            {
                row[Array.IndexOf(Headers, header)] = value;
            }

            return row;
        }
    }
}
