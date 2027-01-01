using NPOI.XSSF.UserModel;
using Service.Data;
using Service.EnumTax;
using Service.Services.SeaShenzhenBill;
using Service.Services.SeaShenzhenBill.Domain;
using Service.Tests.Support;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>新遞帳單的金額計算、提醒與匯出內容。</summary>
    public sealed class SeaShenzhenBillTests
    {
        private static readonly SeaShenzhenBillShipment Shipment = CreateShipment(18.28m);

        [Fact]
        public void 依新遞重量計算運費小計與差額()
        {
            var row = SeaShenzhenBillCalculator.CreateRow(Bill(gw: 10, intermodalFee: 20, additionalFee: 44, billAmount: 190), CreateShipment(60.5m), 0, Prices());

            Assert.Equal((60.5m, 6m, 10m), (row.ShenzhenGw, row.ShenzhenVolume, row.Gw));
            Assert.Equal((140m, 20m, 0m, 60m), (row.Freight, row.IntermodalFee, row.PalletFee, row.CodFee));
            Assert.Equal((220m, -30m), (row.Subtotal, row.Difference));
        }

        [Theory]
        [InlineData("0", null)]
        [InlineData("0.3", 90)]
        [InlineData("50", 90)]
        [InlineData("50.01", 140)]
        [InlineData("999", 140)]
        [InlineData("999.01", null)]
        public void 新遞重量進位後找重量段(string shenzhenGw, int? expected)
        {
            var row = SeaShenzhenBillCalculator.CreateRow(Bill(gw: 60), CreateShipment(decimal.Parse(shenzhenGw)), 0, Prices());

            Assert.Equal(expected, row.Freight);
        }

        [Fact]
        public void 查無新遞託運資料時不以總重量計算運費()
        {
            var row = SeaShenzhenBillCalculator.CreateRow(Bill(gw: 60, billAmount: 190), null, 0, Prices());

            Assert.Null(row.ShenzhenGw);
            Assert.Null(row.Freight);
            Assert.Null(row.Subtotal);
            Assert.Null(row.Difference);
        }

        [Fact]
        public void 有棧板費時運費為零()
        {
            var row = SeaShenzhenBillCalculator.CreateRow(Bill(gw: 60, intermodalFee: 20, additionalFee: 22, billAmount: 1000), Shipment, 840, Prices());

            Assert.Equal((0m, 840m, 890m, 110m), (row.Freight, row.PalletFee, row.Subtotal, row.Difference));
        }

        [Theory]
        [InlineData("0", "0")]
        [InlineData("-22", "0")]
        [InlineData("22", "30")]
        [InlineData("44", "60")]
        [InlineData("220", "300")]
        [InlineData("10", "13.64")]
        public void 附加費用除以22再乘以30(string additionalFee, string expected)
        {
            var row = SeaShenzhenBillCalculator.CreateRow(Bill(additionalFee: decimal.Parse(additionalFee)), Shipment, 0, Prices());

            Assert.Equal(decimal.Parse(expected), row.CodFee);
        }

        [Theory]
        [InlineData("2026-11-30", null)]
        [InlineData("2026-12-01", 90)]
        [InlineData("2026-12-31", 90)]
        [InlineData("2027-01-01", 100)]
        public void 使用發送日適用的運價(string shipDate, int? expected)
        {
            var bill = Bill(gw: 10);
            bill.ShipDate = DateTime.Parse(shipDate);

            Assert.Equal(expected, SeaShenzhenBillCalculator.CreateRow(bill, Shipment, 0, Prices()).Freight);
        }

        [Fact]
        public void 沒有運價時小計與差額空白但有棧板費時照常計算()
        {
            var bill = Bill(billAmount: 1000);
            var noPrices = Enumerable.Empty<CustomerFreightPriceEntity>();

            var row = SeaShenzhenBillCalculator.CreateRow(bill, Shipment, 0, noPrices);
            Assert.Null(row.Freight);
            Assert.Null(row.Subtotal);
            Assert.Null(row.Difference);

            Assert.Equal(160m, SeaShenzhenBillCalculator.CreateRow(bill, null, 840, noPrices).Difference);
        }

        [Fact]
        public void 全部資料齊全時沒有提醒() =>
            Assert.Empty(SeaShenzhenBillCalculator.GetWarnings(new[] { SeaShenzhenBillCalculator.CreateRow(Bill(), Shipment, 0, Prices()) }));

        [Fact]
        public void 提醒缺少運價與託運資料()
        {
            var rows = new[]
            {
                new SeaShenzhenBillRow { JetfSerial = "S1" },
                new SeaShenzhenBillRow { JetfSerial = "S2", ShenzhenGw = 1, Freight = 90 },
                new SeaShenzhenBillRow { JetfSerial = "S3", ShenzhenGw = 1 },
                new SeaShenzhenBillRow { JetfSerial = "S4", Freight = 0 }
            };

            Assert.Equal(new[]
            {
                ("S1", "查無新遞託運資料，新遞重量、新遞材積、運費、小計與差額空白"),
                ("S3", "沒有適用的運價，運費、小計與差額空白"),
                ("S4", "查無新遞託運資料，新遞重量與新遞材積空白")
            }, SeaShenzhenBillCalculator.GetWarnings(rows).Select(x => (x.JetfSerial, x.Reason)));
        }

        [Fact]
        public void 匯出請款明細與櫃務費明細()
        {
            var rows = new List<SeaShenzhenBillRow>
            {
                SeaShenzhenBillCalculator.CreateRow(Bill(gw: 10, intermodalFee: 20, additionalFee: 44, billAmount: 190), CreateShipment(60.5m), 0, Prices()),
                SeaShenzhenBillCalculator.CreateRow(Bill(billAmount: 76), null, 0, Enumerable.Empty<CustomerFreightPriceEntity>())
            };

            var sheets = Export(rows, Clearance("M1", SeaShenzhenTaxDataType.Jetf), Clearance("M2", SeaShenzhenTaxDataType.Jiulong));

            Assert.Equal(new[] { "請款明細", "櫃務費明細" }, sheets.Keys);
            Assert.Equal(new[]
            {
                "發送日|明細表號|客戶用傳票_管理號碼|新遞重量|新遞材積|總件數|總重量KG|運費|聯運費|棧板費|代收手續費|小計|新竹請款金額|差額",
                "2026-12-15|S1|R1|60.5|6|1|10|140|20|0|60|220|190|-30",
                "2026-12-15|S1|R1|||1|10||0|0|0||76|"
            }, sheets["請款明細"]);
            Assert.Equal(new[]
            {
                "序號|清關日期|主號|報關行",
                "1|2026-12-14|M1|捷豐",
                "2|2026-12-14|M2|九龍",
                "合計||2"
            }, sheets["櫃務費明細"]);
        }

        [Fact]
        public void 沒有主號時櫃務費明細仍有合計() =>
            Assert.Equal(new[] { "序號|清關日期|主號|報關行", "合計||0" }, Export(new List<SeaShenzhenBillRow>())["櫃務費明細"]);

        /// <summary>匯出後重新讀取，每列以 | 分隔，日期轉成 yyyy-MM-dd。</summary>
        private static Dictionary<string, List<string>> Export(List<SeaShenzhenBillRow> rows, params SeaShenzhenClearanceDateEntity[] clearances)
        {
            var file = (byte[])Target.Call<SeaShenzhenBillService>("CreateFile", rows, clearances.ToList());
            using (var stream = new MemoryStream(file))
            {
                var workbook = new XSSFWorkbook(stream);
                return Enumerable.Range(0, workbook.NumberOfSheets).Select(workbook.GetSheetAt).ToDictionary(
                    sheet => sheet.SheetName,
                    sheet => Enumerable.Range(0, sheet.LastRowNum + 1).Select(index => string.Join("|", Enumerable.Range(0, sheet.GetRow(index).LastCellNum)
                        .Select(column => Service.Extensions.NPOIExtensions.GetCellData(sheet.GetRow(index), column).Replace(" 00:00:00", string.Empty)))).ToList());
            }
        }

        private static SeaShenzhenClearanceDateEntity Clearance(string mainNumber, SeaShenzhenTaxDataType dataType) => new SeaShenzhenClearanceDateEntity
        {
            MainNumber = mainNumber,
            DataType = dataType,
            ClearanceDate = new DateTime(2026, 12, 14)
        };

        private static SeaShenzhenBillShipment CreateShipment(decimal gw) => new SeaShenzhenBillShipment
        {
            JetfSerial = "S1",
            Gw = gw,
            Volume = 6
        };

        private static SeaShenzhenHctBillEntity Bill(decimal gw = 10, decimal intermodalFee = 0, decimal additionalFee = 0, decimal billAmount = 0) => new SeaShenzhenHctBillEntity
        {
            ShipDate = new DateTime(2026, 12, 15),
            JetfSerial = "S1",
            CustomerRefNo = "R1",
            Quantity = 1,
            Gw = gw,
            IntermodalFee = intermodalFee,
            AdditionalFee = additionalFee,
            BillAmount = billAmount
        };

        /// <summary>2026 年 12 月 50KG 內 90 元、超過 140 元；2027 年 1 月起一律 100 元。</summary>
        private static List<CustomerFreightPriceEntity> Prices() => new List<CustomerFreightPriceEntity>
        {
            Price("2026-12-01", "2026-12-31", new CustomerFreightPriceDetailEntity { WeightFrom = 1, WeightTo = 50, BaseFee = 90 },
                new CustomerFreightPriceDetailEntity { WeightFrom = 51, WeightTo = 999, BaseFee = 140 }),
            Price("2027-01-01", "2027-12-31", new CustomerFreightPriceDetailEntity { WeightFrom = 1, WeightTo = 999, BaseFee = 100 })
        };

        private static CustomerFreightPriceEntity Price(string start, string end, params CustomerFreightPriceDetailEntity[] details) => new CustomerFreightPriceEntity
        {
            StartDate = DateTime.Parse(start),
            EndDate = DateTime.Parse(end),
            WeightRounding = FreightWeightRounding.Ceiling,
            Details = details
        };
    }
}
