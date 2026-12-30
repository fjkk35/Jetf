using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using Service.Services.ShipmentInboundRecord;
using Service.Services.ShipmentInboundRecord.Domain;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Service.Tests.Shipments
{
    /// <summary>貨件紀錄查詢的兩種 Excel：倉租費只提供內部使用，不可出現在客戶版。</summary>
    public class ShipmentInboundRecordExcelTests
    {
        [Fact]
        public void 內部Excel最後一欄為倉租費且沒有金額時為零()
        {
            var sheet = Export("CreateExportExcel");
            var last = sheet.GetRow(0).LastCellNum - 1;

            Assert.Equal("倉租費", sheet.GetRow(0).GetCell(last).StringCellValue);
            Assert.Equal("代收手續費", sheet.GetRow(0).GetCell(last - 1).StringCellValue);
            Assert.Equal(100, sheet.GetRow(1).GetCell(last).NumericCellValue);
            Assert.Equal(30, sheet.GetRow(1).GetCell(last - 1).NumericCellValue);
            Assert.Equal(0, sheet.GetRow(2).GetCell(last).NumericCellValue);
        }

        [Fact]
        public void 客戶Excel不含倉租費()
        {
            var sheet = Export("CreateCustomerExportExcel");
            var headers = sheet.GetRow(0).Cells.Select(cell => cell.StringCellValue).ToList();

            Assert.DoesNotContain(headers, header => header.Contains("倉租"));
            Assert.Equal("備註", headers.Last());
            Assert.Equal(headers.Count, sheet.GetRow(1).LastCellNum);
        }

        /// <summary>以有金額、沒有金額兩筆資料產生 Excel。</summary>
        private static ISheet Export(string method)
        {
            var data = new List<ShipmentInboundRecordModel>
            {
                CreateRecord(100),
                CreateRecord(0)
            };
            var result = (ShipmentInboundRecordExportExcelResult)Target.Call<ShipmentInboundRecordService>(method, data);
            return new XSSFWorkbook(new MemoryStream(result.FileBytes)).GetSheetAt(0);
        }

        private static ShipmentInboundRecordModel CreateRecord(int storageFee) => new ShipmentInboundRecordModel
        {
            InboundDate = new DateTime(2026, 12, 1),
            TrackingNo = "TEST0001",
            Fee = 30,
            StorageFee = storageFee
        };
    }
}
