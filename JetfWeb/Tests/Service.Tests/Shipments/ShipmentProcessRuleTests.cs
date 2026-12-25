using Service.Data;
using Service.EnumTax;
using Service.Services.ShipmentInboundProcess;
using Service.Services.ShipmentInboundProcess.Domain;
using Service.Services.ShipmentInboundProcessStage;
using Service.Services.ShipmentInboundProcessStage.Domain;
using Service.Services.ShipmentInboundReturnImport;
using Service.Services.ShipmentInboundReturnImport.Domain;
using Service.Services.ShipmentOutboundBatchImport;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Shipments
{
    /// <summary>回倉處理的必填驗證、欄位清除、結案條件與編輯鎖定。</summary>
    public class ShipmentProcessRuleTests
    {
        private const byte Hct = (byte)ShipmentInboundProcessTransNo.Hct;
        private const byte SevenEleven = (byte)ShipmentInboundProcessTransNo.SevenEleven;

        [Theory]
        [InlineData(null, "收件人", "電話", "地址", null, null, "請選擇重出派件公司")]
        [InlineData(Hct, " ", "電話", "地址", null, null, "收件人為必填欄位")]
        [InlineData(Hct, "收件人", null, "地址", null, null, "電話為必填欄位")]
        [InlineData(Hct, "收件人", "電話", null, null, null, "宅配地址為必填欄位")]
        [InlineData(SevenEleven, "收件人", "電話", null, null, "門市", "門市店號為必填欄位")]
        [InlineData(SevenEleven, "收件人", "電話", null, "123", null, "門市名稱為必填欄位")]
        public void 重出單號的必填欄位(byte? company, string importer, string phone, string address, string storeCode, string storeName, string message)
        {
            var update = new ShipmentInboundProcessUpdateRequest
            {
                ProcessTransNo = company, ProcessImporter = importer, ProcessImporterPhone = phone, ProcessImporterAddr = address,
                StoreCode = storeCode, StoreName = storeName, FreightPayerNo = 1
            };
            var stage = new ShipmentInboundProcessStageSaveRequest
            {
                ProcessTransNo = company, ProcessImporter = importer, ProcessImporterPhone = phone, ProcessImporterAddr = address,
                StoreCode = storeCode, StoreName = storeName, FreightPayerNo = 1
            };

            Assert.Equal(message, Assert.Throws<Exception>(() => Validate(update, ShipmentInboundProcessType.NewTrackingNo)).Message);
            Assert.Equal(message, Assert.Throws<Exception>(() =>
                Target.Call<ShipmentInboundProcessStageService>("ValidateRequiredFields", stage, ShipmentInboundProcessType.NewTrackingNo)).Message);
            Validate(update, ShipmentInboundProcessType.Destroy);
        }

        [Fact]
        public void 重出單號必須指定運費支付方()
        {
            var request = new ShipmentInboundProcessUpdateRequest { ProcessTransNo = Hct, ProcessImporter = "a", ProcessImporterPhone = "b", ProcessImporterAddr = "c" };
            Assert.Equal("重出運費支付方為必填欄位", Assert.Throws<Exception>(() => Validate(request, ShipmentInboundProcessType.NewTrackingNo)).Message);
        }

        [Theory]
        [InlineData(ShipmentInboundProcessType.NewTrackingNo, true, true, false, 120)]
        [InlineData(ShipmentInboundProcessType.TempData, true, true, false, 120)]
        [InlineData(ShipmentInboundProcessType.SelfPickup, false, true, true, 0)]
        [InlineData(ShipmentInboundProcessType.ReturnToSite, false, false, false, 0)]
        public void 預先登記依處理方式清除不適用欄位(ShipmentInboundProcessType type, bool keepsCompany, bool keepsAmounts, bool keepsPickup, int freight)
        {
            var request = Stage(type);

            var result = Target.Call<ShipmentInboundProcessStageService>("ValidateAndNormalizeRequest", request);

            Assert.Equal(type, result);
            Assert.Equal(keepsCompany, request.ProcessTransNo.HasValue);
            Assert.Equal(keepsAmounts ? 10 : 0, request.Tax);
            Assert.Equal(keepsPickup, request.CarNo != null);
            Assert.Equal(freight, request.FreightFee);
            Assert.Equal("T1", request.TrackingNo);
        }

        [Fact]
        public void 預先登記未選處理方式時清除處理欄位()
        {
            var request = Stage(null);

            Assert.Null(Target.Call<ShipmentInboundProcessStageService>("ValidateAndNormalizeRequest", request));
            Assert.Null(request.ProcessImporter);
            Assert.Equal(0, request.Tax);
            Assert.Equal("備註", request.Remark);
        }

        [Theory]
        [InlineData(" ", (byte)1, "單號為必填欄位")]
        [InlineData("T1", (byte)99, "處理方式不正確")]
        public void 預先登記的基本驗證(string trackingNo, byte type, string message)
        {
            var request = new ShipmentInboundProcessStageSaveRequest { TrackingNo = trackingNo, ProcessType = type };
            Assert.Equal(message, Assert.Throws<Exception>(() => Target.Call<ShipmentInboundProcessStageService>("ValidateAndNormalizeRequest", request)).Message);
        }

        [Fact]
        public void 結案條件不包含開箱確認與暫存()
        {
            var processed = new DateTime(2026, 1, 2);
            var shipments = new[]
            {
                new ShipmentInboundEntity { Id = 1 },
                new ShipmentInboundEntity { Id = 2, ProcessType = ShipmentInboundProcessType.Destroy, ProcessTime = processed },
                new ShipmentInboundEntity { Id = 3, ProcessType = ShipmentInboundProcessType.InspectContents, ProcessTime = processed },
                new ShipmentInboundEntity { Id = 4, ProcessType = ShipmentInboundProcessType.TempData, ProcessTime = processed }
            };

            Assert.Equal(new[] { 2 }, Filter(shipments, new ShipmentInboundProcessRequest { IsClosed = true }));
            Assert.Equal(new[] { 1, 3, 4 }, Filter(shipments, new ShipmentInboundProcessRequest { IsClosed = false }));
            Assert.Equal(new[] { 1, 2, 3, 4 }, Filter(shipments, new ShipmentInboundProcessRequest()));
        }

        [Fact]
        public void 查詢日期包含迄日當天並可限定客戶()
        {
            var shipments = new[]
            {
                new ShipmentInboundEntity { Id = 1, InboundDate = new DateTime(2026, 1, 1), CustCode = "A" },
                new ShipmentInboundEntity { Id = 2, InboundDate = new DateTime(2026, 1, 2, 23, 59, 0), CustCode = "A" },
                new ShipmentInboundEntity { Id = 3, InboundDate = new DateTime(2026, 1, 3), CustCode = "A" },
                new ShipmentInboundEntity { Id = 4, InboundDate = new DateTime(2026, 1, 2), CustCode = "B" }
            };
            var request = new ShipmentInboundProcessRequest { InboundDateStart = "2026-01-02", InboundDateEnd = "2026-01-02", CustCodes = new[] { " A ", "" } };

            Assert.Equal(new[] { 2 }, Filter(shipments, request));
        }

        [Fact]
        public void 編輯鎖定十分鐘後失效()
        {
            var service = Target.Create(typeof(ShipmentInboundProcessService));
            Assert.Equal(false, Target.Call(service, "IsProcessEditExpired", DateTime.Now.AddMinutes(-9)));
            Assert.Equal(true, Target.Call(service, "IsProcessEditExpired", DateTime.Now.AddMinutes(-11)));
            Assert.Equal(false, Target.Call(service, "IsProcessEditExpired", new object[] { null }));
        }

        [Fact]
        public void 批次處理不開放重出單號與自取()
        {
            var allowed = Enum.GetValues(typeof(ShipmentInboundProcessType)).Cast<ShipmentInboundProcessType>()
                .Where(type => (bool)Target.Call<ShipmentInboundProcessService>("IsAllowedBatchProcessType", (int)type));

            Assert.Equal(Enum.GetValues(typeof(ShipmentInboundProcessType)).Cast<ShipmentInboundProcessType>()
                .Except(new[] { ShipmentInboundProcessType.NewTrackingNo, ShipmentInboundProcessType.SelfPickup }), allowed);
        }

        [Fact]
        public void 出庫時只有運費的資料建立到付款而有稅費的資料更新出庫單號()
        {
            var freightOnly = new ShipmentInboundEntity { FreightFee = 120, Fee = 30, Tax = 0, Ccfee = 0, Cod = 0, OutboundTrackingNo = "O1", OriginalJetfSerial = "J1" };
            var withTax = new ShipmentInboundEntity { FreightFee = 120, Fee = 30, Tax = 100, Ccfee = 0, Cod = 0, OutboundTrackingNo = "O1", OriginalJetfSerial = "J1" };

            Assert.Equal((true, false), Outbound(freightOnly, ShipmentInboundProcessType.NewTrackingNo));
            Assert.Equal((false, true), Outbound(withTax, ShipmentInboundProcessType.NewTrackingNo));
            Assert.Equal((false, false), Outbound(withTax, ShipmentInboundProcessType.Destroy));
        }

        [Theory]
        [InlineData("x", null, "T1", "1", "L1", "清點日期為空或格式錯誤")]
        [InlineData("2026-01-02", "x", "T1", "1", "L1", "出貨日期格式錯誤")]
        [InlineData("2026-01-02", null, "", "1", "L1", "單號/袋號為空")]
        [InlineData("2026-01-02", null, "T1", "", "L1", "流水編號為空")]
        [InlineData("2026-01-02", null, "T1", "1", "", "板號為空")]
        [InlineData("2026-01-02", null, "T1", "1", "L1", "貨物來源 '不存在' 不在有效範圍內")]
        public void 退件匯入的錯誤訊息(string inbound, string outbound, string trackingNo, string seqNo, string location, string message)
        {
            var row = new ShipmentInboundReturnImportModel
            {
                InboundDateText = inbound, OutboundDateText = outbound, TrackingNo = trackingNo, SeqNo = seqNo, LocationCode = location, SourceType = "不存在"
            };

            Target.Call<ShipmentInboundReturnImportService>("ValidateData", new List<ShipmentInboundReturnImportModel> { row });

            Assert.Equal(("失敗", message), (row.UploadStatus, row.FailReason));
        }

        private static ShipmentInboundProcessStageSaveRequest Stage(ShipmentInboundProcessType? type) => new ShipmentInboundProcessStageSaveRequest
        {
            TrackingNo = " T1 ", ProcessType = (byte?)type, ProcessTransNo = Hct, ProcessImporter = "收件人", ProcessImporterPhone = "電話", ProcessImporterAddr = "地址",
            FreightPayerNo = (byte)ShipmentInboundFreightPayerNo.Consignee, FreightFee = 999, Tax = 10, CcFee = 20, Cod = 30, CarNo = "車號", Remark = " 備註 "
        };

        private static void Validate(ShipmentInboundProcessUpdateRequest request, ShipmentInboundProcessType type) =>
            Target.Call<ShipmentInboundProcessService>("ValidateUpdateRequest", request, type);

        private static IEnumerable<int> Filter(IEnumerable<ShipmentInboundEntity> shipments, ShipmentInboundProcessRequest request) =>
            ((IQueryable<ShipmentInboundEntity>)Target.Call<ShipmentInboundProcessService>("BuildWhereConditions", shipments.AsQueryable(), request)).Select(item => item.Id).ToList();

        private static (bool, bool) Outbound(ShipmentInboundEntity shipment, ShipmentInboundProcessType type) =>
            (Private.Call<bool>(typeof(ShipmentOutboundBatchImportService), "IsCreateShipmentInboundFeeMasterCod", shipment, type),
                Private.Call<bool>(typeof(ShipmentOutboundBatchImportService), "IsUpdateFeeMasterOutboundTrackingNo", shipment, type));
    }
}
