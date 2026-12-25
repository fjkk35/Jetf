using Service.Services.DeliveryAssistant;
using Service.Services.DeliveryAssistant.Domain;
using Service.Services.ShipmentInboundBatchImport;
using Service.Services.ShipmentInboundProcess;
using Service.Services.ShipmentInboundProcess.Domain;
using Service.Services.ShipmentInboundProcessStage;
using Service.Services.ShipmentInboundReturnImport;
using Service.Services.ShipmentInboundReturnImport.Domain;
using Service.Services.ShipmentInboundWarehouseCodImport;
using Service.Services.ShipmentInboundWarehouseCodImport.Domain;
using Service.Services.ShipmentInboundWarehouseProcess;
using Service.Services.ShipmentOutboundBatchImport;
using Service.Services.ShipmentOutboundBatchImportRevoke;
using Service.Tests.Support;
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Service.Tests.Uploads
{
    /// <summary>回倉作業各上傳 Excel 的表頭辨識、欄位對應與空白列處理。</summary>
    public sealed class ShipmentUploadTests : IDisposable
    {
        private static readonly string[] CodHeaders =
        {
            "託運單號", "訂單編號", "件數", "客戶", "收件人", "地址", "電話", "類別", "客代", "狀態", "代收款", "模式", "廠商對應單號", "訂單狀態"
        };

        private readonly TemporaryDirectory _directory = new TemporaryDirectory();

        [Fact]
        public void 批次處理接受說明列與任意欄位順序()
        {
            var path = Workbooks.Save(_directory, new object[] { "說明" }, new object[] { "備註", "處理方式", "單號", "退件原因" },
                new object[] { "b", "銷毀", 123456789012, "破損" }, new object[] { " ", null, null, null });

            var rows = (List<ShipmentInboundProcessBatchUploadRowModel>)Target.Call<ShipmentInboundProcessService>("ReadBatchUploadExcel", path);

            var row = Assert.Single(rows);
            Assert.Equal((3, "123456789012", "銷毀", "破損", "b"), (row.RowNo, row.TrackingNo, row.ProcessTypeText, row.ReturnReason, row.Remark));
        }

        [Fact]
        public void 批次處理列出缺少的欄位()
        {
            var path = Workbooks.Save(_directory, new object[] { "單號", "備註" });
            Assert.Equal("Excel 缺少必要欄位：處理方式、退件原因",
                Assert.Throws<Exception>(() => Target.Call<ShipmentInboundProcessService>("ReadBatchUploadExcel", path)).Message);
        }

        [Theory]
        [InlineData(typeof(ShipmentInboundProcessService), "ReadReturnReasonBatchUploadExcel")]
        [InlineData(typeof(ShipmentInboundProcessStageService), "ReadBatchUploadReturnReasonExcel")]
        public void 退件原因上傳需要三個欄位(Type service, string method)
        {
            var valid = Workbooks.Save(_directory, new object[] { "單號", "退件原因", "備註" }, new object[] { "T1", "拒收", null }, new object[] { null, null, null });
            var invalid = Workbooks.Save(_directory, new object[] { "單號", "退件原因" }, new object[] { "T1", "拒收" });

            Assert.Equal("\n- { Remark=\"\", ReturnReason=\"拒收\", RowNo=2, TrackingNo=\"T1\" }", Dump.Text(Target.Call(Target.Create(service), method, valid)));
            Assert.Equal("Excel 欄位需包含：單號、退件原因、備註", Assert.Throws<Exception>(() => Target.Call(Target.Create(service), method, invalid)).Message);
        }

        [Fact]
        public void 倉庫處理狀態上傳()
        {
            var path = Workbooks.Save(_directory, new object[] { "處理狀態", "單號" }, new object[] { "已銷毀", "T1" }, new object[] { null, "T2" });
            Assert.Equal("\n- { RowNo=2, TrackingNo=\"T1\", WarehouseProcessTypeText=\"已銷毀\" }\n- { RowNo=3, TrackingNo=\"T2\", WarehouseProcessTypeText=\"\" }",
                Dump.Text(Target.Call<ShipmentInboundWarehouseProcessService>("ReadBatchUploadExcel", path)));
        }

        [Fact]
        public void 回倉匯入略過沒有日期的列並記錄上傳者()
        {
            var path = Workbooks.Save(_directory, new object[] { "日期" },
                new object[] { new DateTime(2026, 1, 2), "T1", 5, "L1", "新竹", "R1", "60", "拒收", "備註" }, new object[] { "日期錯誤", "T2" });

            var rows = (IEnumerable)Target.Call<ShipmentInboundBatchImportService>("ReadExcelFile", path);

            var text = Dump.Text(Assert.Single(rows.Cast<object>()));
            foreach (var expected in new[] { "InboundDate=2026-01-02 00:00:00", "TrackingNo=\"T1\"", "SeqNo=\"5\"", "ReturnTrackingNo=\"R1\"", "UploadOpe=\"tester\"" })
                Assert.Contains(expected, text);
        }

        [Fact]
        public void 退件匯入依固定欄位順序()
        {
            var path = Workbooks.Save(_directory, new object[] { "表頭" }, Enumerable.Range(0, 15).Select(index => (object)$"C{index}").ToArray(), new object[] { " " });

            var row = Assert.Single((List<ShipmentInboundReturnImportModel>)Target.Call<ShipmentInboundReturnImportService>("ReadExcelFile", path, "海運"));

            Assert.Equal(("海運", "C0", "C1", "C2", "C3", "C6", "C7"),
                (row.DataType, row.InboundDateText, row.VendorName, row.DispatchName, row.TrackingNo, row.SourceType, row.WarehouseProcessTypeText));
            Assert.Equal(("C8", "C11", "C13", "C14"), (row.OutboundDateText, row.ReturnTrackingNo, row.OutboundTrackingNo, row.UnknownShipmentFlag));
        }

        [Fact]
        public void 出庫匯入與撤銷略過空白單號()
        {
            var revoke = Workbooks.Save(_directory, new object[] { "單號" }, new object[] { "T1" }, new object[] { " " }, new object[] { "T2" });
            Assert.Equal(2, ((ICollection)Target.Call<ShipmentOutboundBatchImportRevokeService>("ReadExcelFile", revoke)).Count);

            var outbound = Workbooks.Save(_directory, new object[] { "單號" }, new object[] { "T1", "2026-01-02", "O1", "銷毀" }, new object[] { null, "日期錯誤" }, new object[] { "T2", "日期錯誤" });
            var rows = ((IEnumerable)Target.Call<ShipmentOutboundBatchImportService>("ReadExcelFile", outbound)).Cast<object>().Select(Dump.Text).ToList();
            Assert.Equal(2, rows.Count);
            Assert.Contains("OutboundDate=2026-01-02 00:00:00", rows[0]);
            Assert.Contains("OutboundDate=0001-01-01 00:00:00", rows[1]);
        }

        [Theory]
        [InlineData("一般", "ABC12345", "ORDER1", "V1", "ABC12345", "ORDER1")]
        [InlineData("統一數網", "ABC12345", "ORDER1", "V1", "12345", "ORDER1")]
        [InlineData("統一數網", "ABC", "ORDER1", "V1", "", "ORDER1")]
        [InlineData("日翊物流", "ABC12345", "ORDER1", "V1", "V1", "ABC12345")]
        public void 倉庫代收款依類別決定貨號(string type, string shipmentNo, string orderNo, string vendorNo, string dlvInv, string trackingNo)
        {
            var path = Workbooks.Save(_directory, CodHeaders, CodRow(type, shipmentNo, orderNo, vendorNo, "1,200"),
                new object[] { "對應欄位" }, CodRow("一般", "說明", "說明", "說明", "說明"));

            var row = Assert.Single(Private.Call<List<ShipmentInboundWarehouseCodImportRow>>(typeof(ShipmentInboundWarehouseCodImportService), "ReadUploadRows", path));

            Assert.Equal((dlvInv, trackingNo, (decimal?)1200m), (row.DlvInv, row.TrackingNo, row.Cc));
        }

        [Fact]
        public void 倉庫代收款缺少表頭時拒絕檔案()
        {
            var path = Workbooks.Save(_directory, CodHeaders.Skip(1).ToArray<object>());
            Assert.StartsWith("找不到完整表頭", Assert.Throws<InvalidDataException>(() =>
                Private.Call(typeof(ShipmentInboundWarehouseCodImportService), "ReadUploadRows", path)).Message);
        }

        [Fact]
        public void 派送助理訂單略過沒有客戶單號的列()
        {
            var cells = Enumerable.Range(0, 60).Select(index => (object)$"C{index}").ToArray();
            var path = Workbooks.Save(_directory, new object[] { "表頭" }, cells, new object[] { "只有第一欄" });

            var row = Assert.Single((List<UploadOrderInfoItem>)Target.Call<DeliveryAssistantService>("ReadExcel", path));

            Assert.Equal("{ accountsReceivable=\"C8\", addr=\"C10\", arriveDate=\"C3\", cases=\"C24\", contactPerson=\"C6\", contactTel=\"C7\", cusOrder=\"C1\", cusOwnerName=\"C2\", dcShip=\"C0\", driverName=\"C4\", wgt=\"C26\" }", Dump.Text(row));
        }

        public void Dispose() => _directory.Dispose();

        private static object[] CodRow(string type, string shipmentNo, string orderNo, string vendorNo, string cc) =>
            CodHeaders.Select(header => (object)(header == "類別" ? type : header == "託運單號" ? shipmentNo : header == "訂單編號" ? orderNo
                : header == "廠商對應單號" ? vendorNo : header == "代收款" ? cc : header)).ToArray();
    }
}
