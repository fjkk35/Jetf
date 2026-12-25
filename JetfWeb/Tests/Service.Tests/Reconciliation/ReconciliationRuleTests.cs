using Service.Data;
using Service.EnumTax;
using Service.Services.Receivable;
using Service.Services.ReceivableCod;
using Service.Services.ReconciliationCustomerGroup;
using Service.Services.ReconciliationCustomerGroup.Domain;
using Service.Services.ReconciliationIncludeTaxDownload;
using Service.Services.ReconciliationIncludeTaxDownload.Domain;
using Service.Services.ReconciliationIncludeTaxFormat;
using Service.Services.ReconciliationIncludeTaxFormat.Domain;
using Service.Services.ReconciliationLogistics;
using Service.Services.ReconciliationLogistics.Domain;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Reconciliation
{
    /// <summary>銷帳金額分配、現金轉應收、比對鍵值與各設定頁的驗證。</summary>
    public class ReconciliationRuleTests
    {
        private static readonly DateTime Now = new DateTime(2026, 1, 5);

        [Fact]
        public void 回款優先分配給有手續費的明細且不超過各筆應收()
        {
            var details = new[] { Detail(1, "100", 0), Detail(2, "0", 0), Detail(3, "80", 30), Detail(4, "50", 0) };
            var entity = new ReconciliationLogisticsEntity { ReceivedAmount = 150 };

            var updated = Private.Call<List<FeeMasterDetailEntity>>(typeof(ReconciliationLogisticsService), "ApplyReceivedAmount", entity, details, Now, "tester");

            Assert.Equal(new[] { (3, (int?)80), (1, (int?)70) }, updated.Select(item => (item.Id, item.ReceivedToDlvCod)));
            Assert.True(entity.IsFeeMaster);
            Assert.Null(details[3].ReceivedToDlvCodTime);
        }

        [Fact]
        public void 沒有可分配明細時不標記為已比對()
        {
            var entity = new ReconciliationLogisticsEntity { ReceivedAmount = 150 };
            Assert.Empty(Private.Call<List<FeeMasterDetailEntity>>(typeof(ReconciliationLogisticsService), "ApplyReceivedAmount", entity, new[] { Detail(1, "0", 0) }, Now, "tester"));
            Assert.False(entity.IsFeeMaster);
        }

        [Fact]
        public void 現金轉應收將跟廠商收的金額移到跟派件收並留下異動紀錄()
        {
            var master = new FeeMasterEntity { CustomerCod = 100, TransCod = 20, ToDlvCod = "50", IncludeTax = "Y" };
            var detail = new FeeMasterDetailEntity { Id = 7, CustomerCod = 100, TransCod = 0, ToDlvCod = "50" };
            var logs = new List<FeeMasterDetailModifyLogEntity>();

            Private.Call(typeof(ReconciliationLogisticsService), "ConvertCashReceivable", master, new List<FeeMasterDetailEntity> { detail }, logs, "tester", Now);

            Assert.Equal(("D", 0, 120, "150"), (master.IncludeTax, master.CustomerCod, master.TransCod, master.ToDlvCod));
            Assert.Equal((0, 100, "150"), (detail.CustomerCod, detail.TransCod, detail.ToDlvCod));
            Assert.Equal(new[] { ("跟廠商收", 100, 0), ("跟派件收", 0, 100), ("應向物流代收", 50, 150) }, logs.Select(log => (log.FieldName, log.OldValue, log.NewValue)));
        }

        [Theory]
        [InlineData("TradeVan", "t1", "其他", true)]
        [InlineData("TaixinStar", "T1", "其他", false)]
        [InlineData("TaixinStar", "T1", " d1 ", true)]
        [InlineData("SevenEleven", "其他", "D1", true)]
        [InlineData("SevenEleven", "T1", "其他", false)]
        public void 比對鍵值依物流格式決定(string format, string trackingNo, string dlvInv, bool expected) =>
            Assert.Equal(expected, Private.Call<bool>(typeof(ReconciliationLogisticsService), "IsSameComparisonKey", "T1", "D1", trackingNo, dlvInv, Format(format)));

        [Fact]
        public void 比對取最新一筆且新竹貨號重複時再比客戶代號()
        {
            var logistics = new[]
            {
                new ReconciliationLogisticsEntity { Id = 1, TrackingNo = "A", DlvInv = "D1" },
                new ReconciliationLogisticsEntity { Id = 2, TrackingNo = "B", DlvInv = "D1" }
            };
            ReconciliationLogisticsEntity Find(string format, string trackingNo) => Private.Call<ReconciliationLogisticsEntity>(typeof(ReconciliationLogisticsService),
                "FindComparisonLogistics", new ReconciliationLogisticsUploadRow { DlvInv = "D1", TrackingNo = trackingNo }, logistics, Format(format));

            Assert.Equal(2, Find("SevenEleven", "A").Id);
            Assert.Equal(1, Find("HctCollection", "a").Id);
            Assert.Equal(2, Find("HctCollection", null).Id);
            Assert.Null(Find("HctCollection", "C"));
        }

        [Fact]
        public void 每家物流都有重新比對的格式()
        {
            foreach (ReconciliationLogisticsCompany company in Enum.GetValues(typeof(ReconciliationLogisticsCompany)))
            {
                var expected = company == ReconciliationLogisticsCompany.Hct ? "HctCollection" : company.ToString();
                Assert.Equal(expected, Private.Call(typeof(ReconciliationLogisticsService), "GetRetryUploadFormat", company).ToString());
            }
        }

        [Fact]
        public void 比對明細只保留指定列且重複表頭加上欄號()
        {
            var stream = Workbooks.Xlsx("工作表1", new object[] { "運單號", "金額", "備註", "備註" }, new object[] { "D1", 10, "a", "b" }, new object[] { "D2", 20, "c", "d" });

            var upload = Private.Call<ReconciliationLogisticsComparisonUpload>(typeof(ReconciliationLogisticsService), "ReadComparisonUpload",
                stream, ReconciliationLogisticsCompany.Cash, Format("Cash"), new HashSet<int> { 3 });

            Assert.Equal(new[] { "運單號", "金額", "備註", "備註_4" }, upload.Headers);
            Assert.Equal(new[] { "D2", "20", "c", "d" }, Assert.Single(upload.Rows).Values);
        }

        [Theory]
        [InlineData("海運", "SEA")]
        [InlineData(" air ", "AIR")]
        public void 客戶群組類型接受中文或代碼(string type, string expected)
        {
            var request = new ReconciliationCustomerGroupSaveRequest { Type = type, GroupName = " 群組 ", CustCodes = new List<string> { " A ", "a", "", "B" } };

            Private.Call(typeof(ReconciliationCustomerGroupService), "NormalizeAndValidateRequest", request);

            Assert.Equal((expected, "群組"), (request.Type, request.GroupName));
            Assert.Equal(new[] { "A", "B" }, request.CustCodes);
        }

        [Theory]
        [InlineData("陸運", "群組", "A", "類型僅限海運或空運")]
        [InlineData("海運", " ", "A", "請輸入群組名稱")]
        [InlineData("海運", "一二三四五六七八九十一二三四五六七八九十一", "A", "群組名稱不可超過 20 個字元")]
        [InlineData("海運", "群組", "", "請至少選擇一個客戶")]
        [InlineData("海運", "群組", "123456789012345678901", "客戶代碼不可超過 20 個字元")]
        public void 客戶群組驗證(string type, string name, string code, string message)
        {
            var request = new ReconciliationCustomerGroupSaveRequest { Type = type, GroupName = name, CustCodes = new List<string> { code } };
            Assert.Equal(message, Assert.Throws<ArgumentException>(() => Private.Call(typeof(ReconciliationCustomerGroupService), "NormalizeAndValidateRequest", request)).Message);
        }

        [Fact]
        public void 包稅匯出格式驗證()
        {
            var field = ((ReconciliationIncludeTaxFormatService)Target.Create(typeof(ReconciliationIncludeTaxFormatService))).GetFieldOptions()[0].Key;
            string Error(string name, params ReconciliationIncludeTaxFormatColumnRequest[] columns) => Assert.Throws<ArgumentException>(() =>
                Private.Call(typeof(ReconciliationIncludeTaxFormatService), "ValidateRequest", new ReconciliationIncludeTaxFormatSaveRequest { FormatName = name, Columns = columns.ToList() })).Message;

            Assert.Equal("請輸入格式名稱。", Error(" ", Column("欄位", field)));
            Assert.Equal("格式名稱不可超過 50 個字元。", Error(new string('長', 51), Column("欄位", field)));
            Assert.Equal("請至少設定一個匯出欄位。", Error("格式"));
            Assert.Equal("匯出欄位名稱不可為空白。", Error("格式", Column("", field)));
            Assert.Equal("匯出欄位尚未選擇有效的資料欄位。", Error("格式", Column("欄位", "不存在")));
            Private.Call(typeof(ReconciliationIncludeTaxFormatService), "ValidateRequest",
                new ReconciliationIncludeTaxFormatSaveRequest { FormatName = "格式", Columns = new List<ReconciliationIncludeTaxFormatColumnRequest> { Column("欄位", field) } });
        }

        [Fact]
        public void 包稅下載同名客戶的檔名加上序號並移除不合法字元()
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string Name(string name) => Private.Call<string>(typeof(ReconciliationIncludeTaxDownloadService), "CreateUniqueExcelFileName", name, used);

            Assert.Equal("包稅客戶明細_甲_乙.xlsx", Name("甲/乙"));
            Assert.Equal("包稅客戶明細_甲_乙_2.xlsx", Name("甲:乙"));
            Assert.Equal("包稅客戶明細_未指定客戶.xlsx", Name("..."));
        }

        [Theory]
        [InlineData(null, "2026-01-31", 1, "日期為必填，請選擇開始日期。")]
        [InlineData("2026-01-01", "", 1, "日期為必填，請選擇結束日期。")]
        [InlineData("2026-01-01", "2026-01-31", 0, "請選擇匯出格式。")]
        public void 包稅下載條件驗證(string start, string end, int format, string message)
        {
            var request = new ReconciliationIncludeTaxDownloadRequest { OutDateStart = start, OutDateEnd = end, FormatId = format };
            Assert.Equal(message, Assert.Throws<ArgumentException>(() => Private.Call(typeof(ReconciliationIncludeTaxDownloadService), "ValidateRequest", request)).Message);
        }

        [Theory]
        [InlineData(typeof(ReceivableService))]
        [InlineData(typeof(ReceivableCodService))]
        public void 應收查詢日期只接受固定格式(Type service)
        {
            Assert.Equal(new DateTime(2026, 1, 2), Private.Call(service, "ParseDate", " 2026-01-02 ", "掛帳日"));
            Assert.Null(Private.Call(service, "ParseDate", "", "掛帳日"));
            Assert.Equal("掛帳日格式錯誤，請使用 yyyy-MM-dd。", Assert.Throws<ArgumentException>(() => Private.Call(service, "ParseDate", "2026/01/02", "掛帳日")).Message);
        }

        [Fact]
        public void 應收金額不可空白或小於零()
        {
            Assert.Equal(0, Private.Call(typeof(ReceivableService), "GetAmount", 0, "稅金"));
            Assert.Equal("稅金金額格式不正確。", Assert.Throws<ArgumentException>(() => Private.Call(typeof(ReceivableService), "GetAmount", null, "稅金")).Message);
            Assert.Equal("稅金金額不可小於 0。", Assert.Throws<ArgumentException>(() => Private.Call(typeof(ReceivableService), "GetAmount", -1, "稅金")).Message);
        }

        [Fact]
        public void 工作表名稱超過長度或重複時加上序號()
        {
            var used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string Name(string name) => Private.Call<string>(typeof(ReceivableService), "CreateUniqueSheetName", name, used);

            var first = Name(new string('長', 40));
            var second = Name(new string('長', 40));
            Assert.Equal((31, 31), (first.Length, second.Length));
            Assert.EndsWith("_1", second);
            Assert.Equal("a_b_", Name("a/b?"));
            Assert.Equal("未指定客戶", Name(" "));
        }

        private static FeeMasterDetailEntity Detail(int id, string toDlvCod, int fee) => new FeeMasterDetailEntity { Id = id, ToDlvCod = toDlvCod, Fee = fee };

        private static ReconciliationIncludeTaxFormatColumnRequest Column(string name, string field) =>
            new ReconciliationIncludeTaxFormatColumnRequest { ColumnName = name, SourceType = ReconciliationIncludeTaxColumnSourceType.Field, FieldKey = field };

        private static object Format(string name) => Enum.Parse(typeof(ReconciliationLogisticsService)
            .GetNestedType("ReconciliationLogisticsUploadFormat", System.Reflection.BindingFlags.NonPublic), name);
    }
}
