using Microsoft.Data.SqlClient;
using NPOI.XSSF.UserModel;
using Service.Models.CptSeaMainNumberJob;
using Service.Models.CptTradeVan;
using Service.Services;
using Service.Services.CptTradeVan;
using Service.Tests.Support;
using System.Collections.Generic;
using System.Threading.Tasks;
using Xunit;

namespace Service.Tests.Integrations
{
    /// <summary>關貿查詢結果寫回明細與匯出的規則。以固定內容回應，不連線。</summary>
    public sealed class CptQueryResultTests
    {
        private const string ConnectionError = "An error occurred while sending the request.";

        [Theory]
        [InlineData(null, ConnectionError)]
        [InlineData(null, "(GB321)進口簡易申報收單作業結果查詢失敗，請重新查詢")]
        [InlineData(null, null)]
        public void GB321查詢失敗時保留原本的收單狀態(string status, string message)
        {
            var item = Received();

            Assert.False(CptTradeVanService.ApplyGb321Result(item, new Gb321Model { Status = status, Msg = message }));

            Assert.True(item.IsReceiveOrder);
            Assert.Equal(("2026-12-30 08:00:00", "連線收單建檔"), (item.Gb321ProDateTime, item.Gb321ProType));
            Assert.Equal((status, message), (item.Gb321Status, item.Gb321Msg));
        }

        [Fact]
        public void GB321沒有回應內容時視為查詢失敗()
        {
            var item = Received();

            Assert.False(CptTradeVanService.ApplyGb321Result(item, null));
            Assert.True(item.IsReceiveOrder);
        }

        [Fact]
        public void GB321查詢成功時更新收單狀態與最新處理狀況()
        {
            var item = new CptSeaMainNumberDetailModel();

            Assert.True(CptTradeVanService.ApplyGb321Result(item, new Gb321Model
            {
                Status = "ok",
                Msg = "查詢成功",
                GridModel = new List<Gb321GridModel>
                {
                    new Gb321GridModel { ProDate = "20261230", ProTime = "080000", ProType = "連線收單建檔" },
                    new Gb321GridModel { ProDate = "20261231", ProTime = "091500", ProType = "通關方式C1" },
                    new Gb321GridModel { ProDate = "20261229", ProTime = "070000", ProType = null }
                }
            }));

            Assert.True(item.IsReceiveOrder);
            Assert.Equal(("2026-12-31 09:15:00", "通關方式C1"), (item.Gb321ProDateTime, item.Gb321ProType));
        }

        [Fact]
        public void GB321查無資料或清單空白時視為未收單()
        {
            var notFound = Received();
            Assert.True(CptTradeVanService.ApplyGb321Result(notFound, new Gb321Model { Status = "fail", Msg = "查無資料" }));
            Assert.False(notFound.IsReceiveOrder);

            var empty = new CptSeaMainNumberDetailModel();
            Assert.True(CptTradeVanService.ApplyGb321Result(empty, new Gb321Model { Status = "ok", GridModel = new List<Gb321GridModel>() }));
            Assert.False(empty.IsReceiveOrder);
            Assert.Null(empty.Gb321ProDateTime);
        }

        [Fact]
        public void GB353查詢失敗時保留原本的錯單原因()
        {
            var item = new CptSeaMainNumberDetailModel { Gb353Status = "ok", Gb353RejReason = "[]", Gb353RejReasonCode = "B6F", Gb353RejReasonDesc = "未委任" };

            Assert.False(CptTradeVanService.ApplyGb353Result(item, new Gb353Model { Msg = ConnectionError }));

            Assert.Equal(("[]", "B6F", "未委任"), (item.Gb353RejReason, item.Gb353RejReasonCode, item.Gb353RejReasonDesc));
            Assert.Equal((null, ConnectionError), (item.Gb353Status, item.Gb353Msg));
        }

        [Fact]
        public void GB353查詢成功時依新到舊合併錯單原因()
        {
            var item = new CptSeaMainNumberDetailModel();

            Assert.True(CptTradeVanService.ApplyGb353Result(item, new Gb353Model
            {
                Status = "ok",
                Data = new List<Gb353Model.Item>
                {
                    new Gb353Model.Item { IssueDate = "20261230", IssueTime = "08:00:00", RejReasonCode = "B6D", RejReasonDesc = "甲" },
                    new Gb353Model.Item { IssueDate = "20261231", IssueTime = "09:15:00", RejReasonCode = "B6F", RejReasonDesc = "乙" }
                }
            }));

            Assert.Equal("2026-12-31 09:15:00", item.Gb353IssueDateTime);
            Assert.Equal(("B6F\r\nB6D", "乙\r\n甲"), (item.Gb353RejReasonCode, item.Gb353RejReasonDesc));
        }

        [Fact]
        public void 匯出時查詢失敗的明細顯示這次的失敗訊息()
        {
            var details = new List<CptSeaMainNumberDetailModel>
            {
                new CptSeaMainNumberDetailModel { Id = 1, Gb321Status = "ok", Gb321Msg = "查詢成功", Gb353Status = "ok", Gb353Msg = "查詢成功", Gb321ProType = "通關方式C1" },
                new CptSeaMainNumberDetailModel { Id = 2, Gb321Status = "ok", Gb321Msg = "查詢成功", Gb353Status = "ok", Gb353Msg = "查詢成功" }
            };

            CptTradeVanService.ShowFailedQueries(details,
                new List<CptSeaMainNumberDetailModel> { new CptSeaMainNumberDetailModel { Id = 1, Gb321Msg = ConnectionError } },
                new List<CptSeaMainNumberDetailModel> { new CptSeaMainNumberDetailModel { Id = 2, Gb353Msg = ConnectionError } });

            Assert.Equal((null, ConnectionError, "查詢成功", "通關方式C1"), (details[0].Gb321Status, details[0].Gb321Msg, details[0].Gb353Msg, details[0].Gb321ProType));
            Assert.Equal(("查詢成功", null, ConnectionError), (details[1].Gb321Msg, details[1].Gb353Status, details[1].Gb353Msg));
        }

        [Fact]
        public async Task 分提單號查不到主號時其餘繼續查詢()
        {
            var portal = new StubHttpClientFactory("{\"status\":\"ok\",\"msg\":\"查詢成功\",\"gridModel\":[{\"proDate\":\"20261231\",\"proTime\":\"091500\",\"proType\":\"連線收單建檔\"}]}");
            var service = new CptTradeVanService(TestDatabase.Jetf(), TestDatabase.DataCenter(), new CptPortalApi(portal));
            // 沒有主鍵的明細不會寫入資料庫。
            var list = new List<CptSeaMainNumberDetailModel>
            {
                new CptSeaMainNumberDetailModel { BagNumber = "T1" },
                new CptSeaMainNumberDetailModel { BagNumber = "T2", MainNumber = "M2" }
            };

            Assert.Empty(await service.SearchGb321Async(list));

            Assert.Equal((false, "查無此分提單號的主號資料"), (list[0].IsReceiveOrder, list[0].Gb321Msg));
            Assert.Equal((true, "查詢成功"), (list[1].IsReceiveOrder, list[1].Gb321Msg));
            Assert.Equal(1, portal.RequestCount);
        }

        [Fact]
        public async Task GB350袋數為空值時仍取得全部明細並匯出空白()
        {
            var portal = new StubHttpClientFactory("{\"status\":\"ok\",\"msg\":\"[查詢成功]\",\"gridModel\":[{\"HAWB\":\"H1\",\"QTY\":3},{\"HAWB\":\"H2\",\"QTY\":null}]}");

            var api = new CptPortalApi(portal);
            var detail = await api.GetGb350DetailAsync(new Dictionary<string, string>());

            Assert.Equal(1, portal.RequestCount);
            Assert.Equal(new int?[] { 3, null }, detail.GridModel.ConvertAll(row => row.QTY));

            var workbook = new XSSFWorkbook();
            Target.Call(new EtlUnpackingZService(api, new SqlConnection()), "GetDetailSheet", workbook, new List<Gb350Model>
            {
                new Gb350Model { GridModel = new List<Gb350GridModel> { new Gb350GridModel { MAWB = "M1", Detail = detail } } }
            });

            var sheet = workbook.GetSheet("明細");
            Assert.Equal(3, sheet.GetRow(1).GetCell(1).NumericCellValue);
            Assert.Equal(("", "H2"), (sheet.GetRow(2).GetCell(1).StringCellValue, sheet.GetRow(2).GetCell(3).StringCellValue));
        }

        private static CptSeaMainNumberDetailModel Received() => new CptSeaMainNumberDetailModel
        {
            Id = 1, MainNumber = "M1", BagNumber = "T1", IsReceiveOrder = true,
            Gb321Status = "ok", Gb321Msg = "查詢成功", Gb321ProDateTime = "2026-12-30 08:00:00", Gb321ProType = "連線收單建檔"
        };
    }
}
