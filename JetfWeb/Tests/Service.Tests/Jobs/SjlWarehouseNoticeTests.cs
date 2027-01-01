using Newtonsoft.Json.Linq;
using Service.Data;
using Service.EnumTax;
using Service.Services;
using Service.Services.Job.SjlWarehouseNoticeJob;
using Service.Services.Job.SjlWarehouseNoticeJob.Domain;
using Service.Services.ShipmentInboundCommon;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Xunit;

namespace Service.Tests.Jobs
{
    /// <summary>倉庫作業要寫入哪些捷利通知、傳送前的檢查與內容，以及傳送結果的判斷。不連線到捷利與資料庫。</summary>
    public class SjlWarehouseNoticeTests
    {
        private static readonly DateTime Now = new DateTime(2026, 12, 29, 12, 0, 0);

        private const string InboundJson = "{\"inboundDate\":\"2026-12-28\",\"originalTrackingNo\":\"001234567890\",\"returnTrackingNo\":\"299000000001\",\"packageSize\":\"中\",\"operatedAt\":\"2026-12-28T09:30:00+08:00\"}";

        [Fact]
        public void 入庫通知內容符合捷利文件()
        {
            var notice = Assert.Single(Inbound(CreateShipment()));

            Assert.Equal((7, SjlWarehouseNoticeType.Inbound, SjlWarehouseNoticeStatus.Pending, 0), (notice.ShipmentInboundId, notice.NoticeType, notice.Status, notice.SendCount));
            Assert.Equal(new DateTime(2026, 12, 28, 9, 30, 0), notice.OperatedAt);
            Assert.Equal(InboundJson, SjlWarehouseNoticeContent.ToJson(notice));
        }

        [Fact]
        public void 出貨通知內容符合捷利文件()
        {
            var notice = Assert.Single(Outbound(CreateShipped(WarehouseProcessType.OutBound, " 008765432100 ")));

            Assert.Equal((SjlWarehouseNoticeType.Outbound, SjlWarehouseNoticeStatus.Pending), (notice.NoticeType, notice.Status));
            Assert.Equal("{\"inboundDate\":\"2026-12-28\",\"originalTrackingNo\":\"001234567890\",\"returnTrackingNo\":\"299000000001\",\"reissueTrackingNo\":\"008765432100\",\"outboundDate\":\"2026-12-29\",\"operatedAt\":\"2026-12-29T10:15:00+08:00\",\"outboundStatus\":\"出貨\"}", SjlWarehouseNoticeContent.ToJson(notice));
        }

        [Fact]
        public void 銷毀通知省略重出貨號()
        {
            var notice = Assert.Single(Outbound(CreateShipped(WarehouseProcessType.Disposed, "008765432100")));

            Assert.Null(SjlWarehouseNoticeContent.Validate(notice));
            Assert.EndsWith("\"returnTrackingNo\":\"299000000001\",\"outboundDate\":\"2026-12-29\",\"operatedAt\":\"2026-12-29T10:15:00+08:00\",\"outboundStatus\":\"銷毀\"}", SjlWarehouseNoticeContent.ToJson(notice));
        }

        [Fact]
        public void 取消出庫通知沿用被取消的重出貨號且清除出庫資料後內容不變()
        {
            var shipment = CreateShipped(WarehouseProcessType.OutBound, "008765432100");
            var before = DateTime.Now.AddSeconds(-1);

            var notice = Assert.Single(CancelOutbound(shipment));
            (shipment.OutboundDate, shipment.OutboundTime, shipment.OutboundTrackingNo) = (null, null, null);

            Assert.Equal((SjlWarehouseNoticeType.CancelOutbound, SjlWarehouseNoticeStatus.Pending), (notice.NoticeType, notice.Status));
            Assert.InRange(notice.OperatedAt, before, DateTime.Now);
            Assert.Equal($"{{\"inboundDate\":\"2026-12-28\",\"originalTrackingNo\":\"001234567890\",\"returnTrackingNo\":\"299000000001\",\"reissueTrackingNo\":\"008765432100\",\"operatedAt\":\"{notice.OperatedAt:yyyy-MM-ddTHH:mm:ss}+08:00\"}}", SjlWarehouseNoticeContent.ToJson(notice));
        }

        [Theory]
        [InlineData(SjlWarehouseNoticeType.Inbound, WarehouseProcessType.OutBound, "inboundDate,originalTrackingNo,returnTrackingNo,packageSize,operatedAt")]
        [InlineData(SjlWarehouseNoticeType.Outbound, WarehouseProcessType.OutBound, "inboundDate,originalTrackingNo,returnTrackingNo,reissueTrackingNo,outboundDate,operatedAt,outboundStatus")]
        [InlineData(SjlWarehouseNoticeType.Outbound, WarehouseProcessType.Disposed, "inboundDate,originalTrackingNo,returnTrackingNo,outboundDate,operatedAt,outboundStatus")]
        [InlineData(SjlWarehouseNoticeType.CancelOutbound, WarehouseProcessType.OutBound, "inboundDate,originalTrackingNo,returnTrackingNo,reissueTrackingNo,operatedAt")]
        public void 每支API只送出文件規定的欄位(SjlWarehouseNoticeType noticeType, WarehouseProcessType status, string fields)
        {
            var notice = new SjlWarehouseNoticeEntity
            {
                NoticeType = noticeType,
                InboundDate = Now,
                TrackingNo = "T1",
                ReturnTrackingNo = "R1",
                Size = "大",
                OutboundTrackingNo = "N1",
                OutboundDate = Now,
                WarehouseProcessType = (byte)status,
                OperatedAt = Now
            };

            Assert.Equal(fields, string.Join(",", JObject.Parse(SjlWarehouseNoticeContent.ToJson(notice)).Properties().Select(x => x.Name)));
        }

        [Fact]
        public void 只有捷利貨件會寫入通知()
        {
            var other = CreateShipped(WarehouseProcessType.OutBound, "008765432100");
            other.CustCode = "CN00132";
            var unknown = CreateShipment();
            (unknown.DataType, unknown.CustCode) = (null, null);

            Assert.Equal(new[] { 7 }, Inbound(unknown, CreateShipment()).Select(x => x.ShipmentInboundId));
            Assert.Empty(Outbound(other));
            Assert.Empty(CancelOutbound(other));
        }

        [Fact]
        public void 已有出庫日期的貨件不通知入庫() =>
            Assert.Empty(Inbound(CreateShipped(WarehouseProcessType.OutBound, "008765432100")));

        [Fact]
        public void 沒有出庫日期的貨件不通知出庫與取消出庫()
        {
            var shipment = CreateShipped(WarehouseProcessType.OutBound, "008765432100");
            shipment.OutboundDate = null;

            Assert.Empty(Outbound(shipment));
            Assert.Empty(CancelOutbound(shipment));
        }

        [Theory]
        [InlineData("001234567890", null, "中", null)]
        [InlineData(" ", "R1", "中", "沒有原物流貨號")]
        [InlineData("001234567890", "R1", null, "尺寸不是大、中、小")]
        [InlineData("001234567890", "R1", "特大", "尺寸不是大、中、小")]
        [InlineData("001234567890", "R1", "大", null)]
        public void 入庫資料不完整時不傳送並寫明原因(string trackingNo, string returnTrackingNo, string size, string message)
        {
            var shipment = CreateShipment();
            (shipment.TrackingNo, shipment.ReturnTrackingNo, shipment.Size) = (trackingNo, returnTrackingNo, size);

            var notice = Assert.Single(Inbound(shipment));
            Assert.Equal((SjlWarehouseNoticeStatus.Pending, null), (notice.Status, notice.ResultMessage));

            SjlWarehouseNoticeJobService.RejectInvalid(notice);
            Assert.Equal((message == null ? SjlWarehouseNoticeStatus.Pending : SjlWarehouseNoticeStatus.Failed, message), (notice.Status, notice.ResultMessage));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData(" ")]
        public void 沒有退貨單號時照常傳送且退貨單號為空字串(string returnTrackingNo)
        {
            var shipment = CreateShipped(WarehouseProcessType.OutBound, "008765432100");
            shipment.ReturnTrackingNo = returnTrackingNo;
            var notices = Outbound(shipment).Concat(CancelOutbound(shipment)).ToList();
            shipment.OutboundDate = null;
            notices.AddRange(Inbound(shipment));

            Assert.Equal(3, notices.Count);
            Assert.All(notices, notice =>
            {
                Assert.Null(SjlWarehouseNoticeContent.Validate(notice));
                var json = SjlWarehouseNoticeContent.ToJson(notice);
                Assert.Contains("\"originalTrackingNo\":\"001234567890\",\"returnTrackingNo\":\"\",", json);
            });
        }

        [Theory]
        [InlineData(50, 50, null)]
        [InlineData(51, 51, "貨號超過 50 個字元")]
        [InlineData(300, 100, "貨號超過 50 個字元")]
        public void 貨號過長時只存欄位長度並且不傳送(int length, int storedLength, string message)
        {
            var shipment = CreateShipment();
            shipment.ReturnTrackingNo = new string('1', length);

            var notice = Assert.Single(Inbound(shipment));

            Assert.Equal((storedLength, message), (notice.ReturnTrackingNo.Length, SjlWarehouseNoticeContent.Validate(notice)));
        }

        [Fact]
        public void 更正欄位並改回待傳送後以新的值傳送()
        {
            var shipment = CreateShipment();
            (shipment.ReturnTrackingNo, shipment.Size) = (null, "特大");
            var notice = Assert.Single(Inbound(shipment));
            notice.HttpStatus = 400;
            SjlWarehouseNoticeJobService.RejectInvalid(notice);
            Assert.Equal((SjlWarehouseNoticeStatus.Failed, null, 0), (notice.Status, notice.HttpStatus, notice.SendCount));

            (notice.ReturnTrackingNo, notice.Size, notice.Status) = ("299000000001", "中", SjlWarehouseNoticeStatus.Pending);
            SjlWarehouseNoticeJobService.RejectInvalid(notice);

            Assert.Equal(SjlWarehouseNoticeStatus.Pending, notice.Status);
            Assert.Equal(InboundJson, SjlWarehouseNoticeContent.ToJson(notice));
        }

        [Theory]
        [InlineData(WarehouseProcessType.OutBound, "出貨沒有重出單號")]
        [InlineData(WarehouseProcessType.Returned, "倉庫狀態不是已出庫或已銷毀，捷利沒有對應的出庫狀態")]
        [InlineData(null, "倉庫狀態不是已出庫或已銷毀，捷利沒有對應的出庫狀態")]
        public void 捷利沒有對應的出庫方式不傳送且取消時不通知(WarehouseProcessType? status, string message)
        {
            var shipment = CreateShipped(status, null);

            var notice = Assert.Single(Outbound(shipment));

            Assert.Equal(message, SjlWarehouseNoticeContent.Validate(notice));
            Assert.Empty(CancelOutbound(shipment));
        }

        [Fact]
        public void 取消銷毀不傳送並註明需人工通知()
        {
            var notice = Assert.Single(CancelOutbound(CreateShipped(WarehouseProcessType.Disposed, null)));

            Assert.Equal("捷利 API 不能取消銷毀，請人工通知捷利", SjlWarehouseNoticeContent.Validate(notice));
        }

        [Fact]
        public void 第五次仍沒有正常回應後不再重送()
        {
            var notice = new SjlWarehouseNoticeEntity();
            var timeout = new SjlWarehouseNoticeSendResult { Status = SjlWarehouseNoticeStatus.Pending, Message = "捷利逾時沒有回應" };

            for (var count = 1; count <= 4; count++)
            {
                SjlWarehouseNoticeJobService.ApplyResult(notice, timeout, Now);
                Assert.Equal((SjlWarehouseNoticeStatus.Pending, count, "捷利逾時沒有回應"), (notice.Status, notice.SendCount, notice.ResultMessage));
            }

            SjlWarehouseNoticeJobService.ApplyResult(notice, timeout, Now);
            Assert.Equal((SjlWarehouseNoticeStatus.Failed, 5, "捷利逾時沒有回應（已傳送 5 次，不再重送）"), (notice.Status, notice.SendCount, notice.ResultMessage));
        }

        [Fact]
        public void 第五次傳送成功時記為已接收且過長的訊息會截斷()
        {
            var notice = new SjlWarehouseNoticeEntity { SendCount = 4 };
            SjlWarehouseNoticeJobService.ApplyResult(notice, new SjlWarehouseNoticeSendResult { Status = SjlWarehouseNoticeStatus.Success, HttpStatus = 200, Message = "已接收" }, Now);
            Assert.Equal((SjlWarehouseNoticeStatus.Success, 5, (int?)200, "已接收", (DateTime?)Now), (notice.Status, notice.SendCount, notice.HttpStatus, notice.ResultMessage, notice.SentTime));

            notice.SendCount = 4;
            SjlWarehouseNoticeJobService.ApplyResult(notice, new SjlWarehouseNoticeSendResult { Status = SjlWarehouseNoticeStatus.Pending, Message = new string('錯', 600) }, Now);
            Assert.Equal(500, notice.ResultMessage.Length);
            Assert.EndsWith("（已傳送 5 次，不再重送）", notice.ResultMessage);
        }

        [Theory]
        [InlineData(HttpStatusCode.OK, "{\"isSuccess\":true,\"code\":200,\"message\":\"已接收\"}", SjlWarehouseNoticeStatus.Success, "已接收")]
        [InlineData(HttpStatusCode.OK, "{\"isSuccess\":false,\"code\":500,\"message\":\"系統錯誤\"}", SjlWarehouseNoticeStatus.Pending, "系統錯誤")]
        [InlineData(HttpStatusCode.OK, "<html></html>", SjlWarehouseNoticeStatus.Pending, "捷利沒有回傳說明")]
        [InlineData(HttpStatusCode.BadRequest, "{\"isSuccess\":false,\"code\":400,\"message\":\"欄位錯誤\"}", SjlWarehouseNoticeStatus.Failed, "欄位錯誤")]
        [InlineData(HttpStatusCode.Conflict, "{\"isSuccess\":false,\"code\":409,\"message\":\"資料衝突\"}", SjlWarehouseNoticeStatus.Failed, "資料衝突")]
        [InlineData(HttpStatusCode.Unauthorized, "{\"isSuccess\":false,\"code\":401,\"message\":\"金鑰無效\"}", SjlWarehouseNoticeStatus.Pending, "金鑰無效")]
        [InlineData(HttpStatusCode.InternalServerError, "", SjlWarehouseNoticeStatus.Pending, "捷利沒有回傳說明")]
        public void 依回應決定成功重送或停止(HttpStatusCode httpStatus, string content, SjlWarehouseNoticeStatus status, string message)
        {
            var result = SjlWarehouseNoticeApi.ParseResponse(httpStatus, content);

            Assert.Equal((status, (int?)httpStatus, message), (result.Status, result.HttpStatus, result.Message));
        }

        [Theory]
        [InlineData(SjlWarehouseNoticeType.Inbound, "inbound")]
        [InlineData(SjlWarehouseNoticeType.Outbound, "outbound")]
        [InlineData(SjlWarehouseNoticeType.CancelOutbound, "cancelOutbound")]
        public async Task 傳送到對應網址並以標頭帶金鑰(SjlWarehouseNoticeType noticeType, string path)
        {
            var handler = new RecordingHandler();
            var api = new SjlWarehouseNoticeApi(new FakeHttpClientFactory(handler), new SjlWarehouseNoticeOptions { ApiKey = "test-key" });

            var result = await api.SendAsync(noticeType, InboundJson);

            Assert.Equal(SjlWarehouseNoticeStatus.Success, result.Status);
            Assert.Equal($"POST https://wl.sjlexpress.com/delivery/JFReceive/{path} | test-key | application/json; charset=utf-8 | {InboundJson}", handler.Request);
        }

        [Theory]
        [InlineData("空運", "00002", true)]
        [InlineData("空運", " 00017 ", true)]
        [InlineData("海運", "cn00060", true)]
        [InlineData("海運", "00002", false)]
        [InlineData("空運", "CN00060", false)]
        [InlineData("海運", "CN00132", false)]
        [InlineData(null, "00002", false)]
        [InlineData("空運", null, false)]
        public void 捷利客戶依進口方式分開比對(string dataType, string custCode, bool expected) =>
            Assert.Equal(expected, SjlCustomerPolicy.IsSjlCustomer(dataType, custCode));

        /// <summary>入庫後寫入的通知。</summary>
        private static List<SjlWarehouseNoticeEntity> Inbound(params ShipmentInboundEntity[] shipments) =>
            Written(service => service.AddInboundNotices(shipments));

        /// <summary>出庫後寫入的通知。</summary>
        private static List<SjlWarehouseNoticeEntity> Outbound(ShipmentInboundEntity shipment) =>
            Written(service => service.AddOutboundNotices(shipment));

        /// <summary>取消出庫時寫入的通知。</summary>
        private static List<SjlWarehouseNoticeEntity> CancelOutbound(ShipmentInboundEntity shipment) =>
            Written(service => service.AddCancelOutboundNotices(shipment));

        /// <summary>取得加入 DbContext、等待存檔的通知。</summary>
        private static List<SjlWarehouseNoticeEntity> Written(Action<SjlWarehouseNoticeService> operate)
        {
            using (var db = TestDatabase.Jetf())
            {
                operate(new SjlWarehouseNoticeService(db));
                return db.SjlWarehouseNotices.Local.ToList();
            }
        }

        /// <summary>在庫的捷利貨件，建立時間帶毫秒。</summary>
        private static ShipmentInboundEntity CreateShipment() => new ShipmentInboundEntity
        {
            Id = 7,
            DataType = "海運",
            CustCode = "CN00060",
            InboundDate = new DateTime(2026, 12, 28),
            TrackingNo = "001234567890",
            ReturnTrackingNo = "299000000001",
            Size = "中",
            CreatedTime = new DateTime(2026, 12, 28, 9, 30, 0).AddMilliseconds(457)
        };

        /// <summary>已出庫的捷利貨件。</summary>
        private static ShipmentInboundEntity CreateShipped(WarehouseProcessType? status, string outboundTrackingNo)
        {
            var shipment = CreateShipment();
            shipment.OutboundDate = new DateTime(2026, 12, 29);
            shipment.OutboundTime = new DateTime(2026, 12, 29, 10, 15, 0).AddMilliseconds(123);
            shipment.OutboundTrackingNo = outboundTrackingNo;
            shipment.WarehouseProcessType = (byte?)status;
            return shipment;
        }

        /// <summary>記錄送出的內容並回覆已接收，不連線。</summary>
        private sealed class RecordingHandler : HttpMessageHandler
        {
            public string Request { get; private set; }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                var body = await request.Content.ReadAsStringAsync(cancellationToken);
                Request = $"{request.Method} {request.RequestUri} | {request.Headers.GetValues("apikey").Single()} | {request.Content.Headers.ContentType} | {body}";
                return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"isSuccess\":true,\"code\":200,\"message\":\"已接收\"}") };
            }
        }

        /// <summary>固定使用指定的處理器，不連線。</summary>
        private sealed class FakeHttpClientFactory : IHttpClientFactory
        {
            private readonly HttpMessageHandler _handler;

            public FakeHttpClientFactory(HttpMessageHandler handler) => _handler = handler;

            public HttpClient CreateClient(string name) => new HttpClient(_handler, disposeHandler: false);
        }
    }
}
