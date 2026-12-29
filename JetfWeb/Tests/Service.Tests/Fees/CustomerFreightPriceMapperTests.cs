using Service.Data;
using Service.EnumTax;
using Service.Services.CustomerFreightPrice;
using Service.Services.CustomerFreightPrice.Domain;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace Service.Tests.Fees
{
    /// <summary>
    /// 客戶運價清單顯示的內容：全部明細，以及客戶全部期間的費用。
    /// </summary>
    public class CustomerFreightPriceMapperTests
    {
        [Fact]
        public void 列出全部明細並依地區與重量排序()
        {
            var price = Price("SEA", "CN00001");
            price.Details = new List<CustomerFreightPriceDetailEntity>
            {
                new CustomerFreightPriceDetailEntity { Area = FreightArea.South, WeightFrom = 1, WeightTo = 10, BaseFee = 80 },
                new CustomerFreightPriceDetailEntity { Area = FreightArea.North, WeightFrom = 11, WeightTo = 9999, ExtraWeightFrom = 10, BaseFee = 60.5m, ExtraWeightUnit = 1, ExtraFee = 5 },
                new CustomerFreightPriceDetailEntity { Area = FreightArea.North, WeightFrom = 1, WeightTo = 10, BaseFee = 50 },
                new CustomerFreightPriceDetailEntity { Area = null, WeightFrom = 1, WeightTo = 9999, BaseFee = 57 }
            };

            var details = ToItems(price).Single().Details;

            Assert.Equal(new[] { "||1|9999|57", "North|北|1|10|50", "North|北|11|9999|60.5", "South|南|1|10|80" },
                details.Select(x => $"{x.Area}|{x.AreaName}|{x.WeightFrom}|{x.WeightTo}|{x.BaseFee}"));
            Assert.Equal((10m, 1m, 5m), (details[2].ExtraWeightFrom, details[2].ExtraWeightUnit, details[2].ExtraFee));
        }

        [Fact]
        public void 列出客戶全部期間的費用由新到舊並標示今天適用的()
        {
            var today = DateTime.Today;
            var serviceFees = new[]
            {
                Fill(new CustomerServiceFeeEntity { Id = 1, Rate = 3 }, "SEA", "CN00001", today.AddDays(-20), today.AddDays(-1)),
                Fill(new CustomerServiceFeeEntity { Id = 3, Rate = 5.5m }, "SEA", "CN00001", today.AddDays(1), today.AddDays(20)),
                Fill(new CustomerServiceFeeEntity { Id = 2, Rate = 4 }, "SEA", "cn00001", today, today)
            };
            var containerFees = new[]
            {
                Fill(new CustomerContainerFeeEntity { Id = 1, FeePerContainer = 1500 }, "SEA", "CN00001", today.AddDays(-9), today.AddDays(-5)),
                Fill(new CustomerContainerFeeEntity { Id = 2, FeePerContainer = 1800.5m }, "SEA", "CN00001", today.AddDays(-4), today)
            };

            // 同一客戶的每一筆運價都顯示相同的費用。
            foreach (var item in ToItems(new[] { Price("SEA", "CN00001"), Price("SEA", "CN00001") }, serviceFees, containerFees))
            {
                Assert.Equal(new[] { (3, 5.5m, false), (2, 4m, true), (1, 3m, false) }, item.ServiceFees.Select(x => (x.Id, x.Rate, x.IsCurrent)));
                Assert.Equal(new[] { (2, 1800.5m, true), (1, 1500m, false) }, item.ContainerFees.Select(x => (x.Id, x.FeePerContainer, x.IsCurrent)));
                Assert.Equal((today.ToString("yyyy-MM-dd"), today.ToString("yyyy-MM-dd")), (item.ServiceFees[1].StartDate, item.ServiceFees[1].EndDate));
            }
        }

        [Fact]
        public void 沒有設定費用時為空清單且不會混用代號相同的其他類型客戶()
        {
            var fees = new[] { Fill(new CustomerServiceFeeEntity { Id = 1, Rate = 3 }, "SEA", "90001", DateTime.Today, DateTime.Today) };

            var items = ToItems(new[] { Price("AIR", "90001"), Price("SEA", "90001") }, fees, new CustomerContainerFeeEntity[0]);

            Assert.Equal(new[] { "空運測試", "海運測試" }, items.Select(x => x.CustName));
            Assert.Equal(new[] { 0, 1 }, items.Select(x => x.ServiceFees.Count));
            Assert.All(items, x => Assert.Empty(x.CodFees));
            Assert.All(items, x => Assert.Empty(x.ContainerFees));
        }

        /// <summary>
        /// 轉換沒有設定費用的運價。
        /// </summary>
        private static List<CustomerFreightPriceItem> ToItems(params CustomerFreightPriceEntity[] prices)
            => ToItems(prices, new CustomerServiceFeeEntity[0], new CustomerContainerFeeEntity[0]);

        /// <summary>
        /// 轉換運價，客戶名稱固定為測試名稱。
        /// </summary>
        private static List<CustomerFreightPriceItem> ToItems(CustomerFreightPriceEntity[] prices, CustomerServiceFeeEntity[] serviceFees, CustomerContainerFeeEntity[] containerFees)
        {
            return CustomerFreightPriceMapper.ToItems(
                prices,
                new Dictionary<string, string> { ["90001"] = "海運測試" },
                new Dictionary<string, string> { ["90001"] = "空運測試" },
                serviceFees,
                new CustomerCodFeeEntity[0],
                containerFees);
        }

        /// <summary>
        /// 建立沒有明細的運價。
        /// </summary>
        private static CustomerFreightPriceEntity Price(string custType, string custCode)
        {
            return Fill(new CustomerFreightPriceEntity
            {
                Supplier = FreightSupplier.Hct,
                JobType = FreightJobType.Delivery,
                Details = new List<CustomerFreightPriceDetailEntity>()
            }, custType, custCode, new DateTime(2028, 1, 1), new DateTime(2028, 12, 31));
        }

        /// <summary>
        /// 填入客戶與起迄日期。
        /// </summary>
        private static TEntity Fill<TEntity>(TEntity entity, string custType, string custCode, DateTime start, DateTime end)
            where TEntity : CustomerPeriodEntity
        {
            entity.CustType = custType;
            entity.CustCode = custCode;
            entity.StartDate = start;
            entity.EndDate = end;
            return entity;
        }
    }
}
