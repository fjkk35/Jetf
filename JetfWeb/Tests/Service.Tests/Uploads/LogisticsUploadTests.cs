using NPOI.XSSF.UserModel;
using Service.EnumTax;
using Service.Services.ReconciliationLogistics;
using Service.Services.ReconciliationLogistics.Domain;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Xunit;

namespace Service.Tests.Uploads
{
    /// <summary>物流銷帳上傳檔的格式辨識、金額解析與檔案內重複檢查。</summary>
    public class LogisticsUploadTests
    {
        [Fact]
        public void 新竹清單格式略過合計列()
        {
            var rows = Read(ReconciliationLogisticsCompany.Hct, "HctCollection", Workbooks.Xls("工作表1",
                new object[] { "報表標題" },
                new object[] { "清單編號", "查貨號碼", "客戶代號", "收貨人名稱", "代收貨款金額" },
                new object[] { "T1", 7412345678d, "C1", "甲", 1200 },
                new object[] { "T2", "7412345679", "", "乙", "1,300" },
                new object[] { null, null, null, "合計", 2500 }));

            Assert.Equal(new[] { "7412345678", "7412345679" }, rows.Select(row => row.DlvInv));
            Assert.Equal(new int?[] { 1200, 1300 }, rows.Select(row => row.ReceivedAmount));
            Assert.Equal(new[] { "", "客戶代號必填" }, rows.Select(row => row.FailReason));
            Assert.Equal(new[] { 3, 4 }, rows.Select(row => row.RowNo));
        }

        [Fact]
        public void 公式算出的金額有小數誤差時仍視為整數()
        {
            var rows = Read(ReconciliationLogisticsCompany.Hct, "HctRemittance", Workbooks.Xlsx("工作表1",
                new object[] { "出貨單號", "宅配單號", "收件人", "現金金額" },
                new object[] { "T1", "D1", "甲", 1233.9999999999998 },
                new object[] { "T2", "D2", "乙", 1233.5 }));

            Assert.Equal(new int?[] { 1234, null }, rows.Select(row => row.ReceivedAmount));
        }

        [Fact]
        public void 新竹匯款格式略過頁尾彙總()
        {
            var rows = Read(ReconciliationLogisticsCompany.Hct, "HctRemittance", Workbooks.Xlsx("工作表1",
                new object[] { "出貨單號", "宅配單號", "收件人", "現金金額" },
                new object[] { "T1", "D1", "甲", 500 },
                new object[] { null, null, "總匯款金額", 500 },
                new object[] { null, null, "實匯金額", 470 }));

            var row = Assert.Single(rows);
            Assert.Equal(("T1", "D1", 500), (row.TrackingNo, row.DlvInv, row.ReceivedAmount));
        }

        [Fact]
        public void 超商只處理備註一且金額大於零()
        {
            var rows = Read(ReconciliationLogisticsCompany.SevenEleven, "SevenEleven", Workbooks.Xlsx("工作表1",
                new object[] { "訂單號碼", "出貨單號", "訂單金額", "備註" },
                new object[] { "T1", "D1", 300, 1 },
                new object[] { "T2", "D2", 300, 2 },
                new object[] { "T3", "D3", 0, 1 }));

            Assert.Equal("D1", Assert.Single(rows).DlvInv);
        }

        [Fact]
        public void 客樂得只讀現金結帳區段到筆數列()
        {
            var rows = Read(ReconciliationLogisticsCompany.Kelede, "Kelede", Workbooks.Xlsx("工作表1",
                new object[] { "現金結帳明細(客樂得付款)" },
                new object[] { "託運單號", "實收金額", "訂單號碼" },
                new object[] { "D1", 800, "T1" },
                new object[] { "筆數：", 1 },
                new object[] { "D2", 900, "T2" }));

            Assert.Equal(("T1", "D1", 800), (Assert.Single(rows).TrackingNo, rows[0].DlvInv, rows[0].ReceivedAmount));
        }

        [Theory]
        [InlineData("big5")]
        [InlineData("utf-8")]
        [InlineData("utf-16")]
        public void 大榮CSV辨識編碼並停在總計列(string encoding)
        {
            const string csv = "出貨單號,明細單號,實收金額\r\nT1,12345678901 00,\"1,200\"\r\nT2,12345678901200,50\r\n總計,,1250\r\n其他,D9,1\r\n";
            var target = Encoding.GetEncoding(encoding);
            var stream = new MemoryStream(target.GetPreamble().Concat(target.GetBytes(csv)).ToArray());

            var rows = Read(ReconciliationLogisticsCompany.Ktj, "Ktj", stream);

            // 只移除「空白＋00」後綴，結尾剛好是 00 的合法單號要保留。
            Assert.Equal(new[] { "12345678901", "12345678901200" }, rows.Select(row => row.DlvInv));
            Assert.Equal(new int?[] { 1200, 50 }, rows.Select(row => row.ReceivedAmount));
        }

        [Fact]
        public void 圓通讀取明細工作表()
        {
            var workbook = new XSSFWorkbook();
            Workbooks.Set(workbook.CreateSheet("汇总"), 0, 0, "彙總");
            var sheet = workbook.CreateSheet("明细");
            Workbooks.Set(sheet, 0, 0, "圆通单号");
            Workbooks.Set(sheet, 0, 1, "合计");
            Workbooks.Set(sheet, 0, 2, "原單號");
            Workbooks.Set(sheet, 1, 0, "D1");
            Workbooks.Set(sheet, 1, 1, 150);
            Workbooks.Set(sheet, 1, 2, "T1");

            var row = Assert.Single(Read(ReconciliationLogisticsCompany.Yto, "Yto", Workbooks.ToStream(workbook)));
            Assert.Equal(("T1", "D1", 150), (row.TrackingNo, row.DlvInv, row.ReceivedAmount));
        }

        [Theory]
        [InlineData(ReconciliationLogisticsCompany.TaixinStar, "TaixinStar", "订单号", "託運單號", "應收金額", "K1", "D1")]
        [InlineData(ReconciliationLogisticsCompany.Cash, "Cash", "其他", "運單號", "金額", "", "D1")]
        [InlineData(ReconciliationLogisticsCompany.TradeVan, "TradeVan", "分提單號碼", "其他", "交易金額", "K1", "")]
        public void 其他物流格式(ReconciliationLogisticsCompany company, string format, string keyHeader, string invoiceHeader, string amountHeader,
            string expectedTrackingNo, string expectedDlvInv)
        {
            var row = Assert.Single(Read(company, format, Workbooks.Xlsx("工作表1",
                new object[] { keyHeader, invoiceHeader, amountHeader },
                new object[] { "K1", "D1", 100 })));

            Assert.Equal((expectedTrackingNo, expectedDlvInv, 100), (row.TrackingNo, row.DlvInv, row.ReceivedAmount));
        }

        [Fact]
        public void 全家只保留交易成功且有金額的資料()
        {
            var rows = Read(ReconciliationLogisticsCompany.FamilyMart, "FamilyMart", Workbooks.Xlsx("工作表1",
                new object[] { "廠商訂單編號", "代收金額", "交易狀態" },
                new object[] { "D1", 100, 1 },
                new object[] { "D2", 100, 0 },
                new object[] { "D3", 0, 1 }));

            Assert.Equal("D1", Assert.Single(rows).DlvInv);
        }

        [Theory]
        [InlineData("abc")]
        [InlineData("-5")]
        [InlineData("10.5")]
        public void 金額必須是零以上的整數(string amount)
        {
            var row = Assert.Single(Read(ReconciliationLogisticsCompany.Cash, "Cash", Workbooks.Xlsx("工作表1",
                new object[] { "運單號", "金額" }, new object[] { "D1", amount })));

            Assert.Null(row.ReceivedAmount);
            Assert.Equal("金額必須為 0 以上的整數", row.FailReason);
        }

        [Fact]
        public void 表頭不完整時拒絕檔案()
        {
            var error = Assert.Throws<InvalidOperationException>(() => Read(ReconciliationLogisticsCompany.Cash, "Cash",
                Workbooks.Xlsx("工作表1", new object[] { "運單號" }, new object[] { "D1" })));
            Assert.Equal("找不到現金完整表頭，請確認檔案格式", error.Message);
        }

        [Fact]
        public void 檔案內重複物流貨號不分大小寫()
        {
            var stream = Workbooks.Xlsx("工作表1", new object[] { "運單號", "金額" },
                new object[] { "d1", 1 }, new object[] { "D1", 2 }, new object[] { "D2", 3 });
            var arguments = new object[] { stream, ReconciliationLogisticsCompany.Cash, null };
            var rows = Private.Call<List<ReconciliationLogisticsUploadRow>>(typeof(ReconciliationLogisticsService), "ReadUploadRows", arguments);

            Private.Call(typeof(ReconciliationLogisticsService), "ValidateFileDuplicates", rows, ReconciliationLogisticsCompany.Cash, arguments[2]);

            Assert.EndsWith("在檔案內重複", rows[0].FailReason);
            Assert.EndsWith("在檔案內重複", rows[1].FailReason);
            Assert.Equal(string.Empty, rows[2].FailReason);
        }

        private static List<ReconciliationLogisticsUploadRow> Read(ReconciliationLogisticsCompany company, string expectedFormat, Stream stream)
        {
            var arguments = new object[] { stream, company, null };
            var rows = Private.Call<List<ReconciliationLogisticsUploadRow>>(typeof(ReconciliationLogisticsService), "ReadUploadRows", arguments);
            Assert.Equal(expectedFormat, arguments[2].ToString());
            return rows;
        }
    }
}
