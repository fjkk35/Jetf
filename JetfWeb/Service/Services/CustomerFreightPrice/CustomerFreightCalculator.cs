using Service.Data;
using Service.EnumTax;
using System;
using System.Linq;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 依客戶運價計算運費，不連線資料庫。
    /// </summary>
    public static class CustomerFreightCalculator
    {
        /// <summary>
        /// 依重量計算運費：基本運費，加上超過續重起的部分，每一單位續重KG 加價一次，不滿一單位也算一次。
        /// </summary>
        /// <param name="price">客戶運價，需包含明細。</param>
        /// <param name="area">地區；null 代表使用不分地區的明細。</param>
        /// <param name="weight">重量（KG），依運價設定的進位方式與小數位數進位後再計算。</param>
        /// <returns>運費；沒有符合地區與重量段的明細時為 null。</returns>
        public static decimal? Calculate(CustomerFreightPriceEntity price, FreightArea? area, decimal weight)
        {
            var billingWeight = RoundWeight(weight, price.WeightRounding, price.WeightDecimals);

            // 依地區找出包含計費重量的重量段。
            var detail = price.Details.FirstOrDefault(x => x.Area == area && x.WeightFrom <= billingWeight && x.WeightTo >= billingWeight);
            if (detail == null)
            {
                return null;
            }

            // 沒有設定續重，或重量未超過續重起時，只收基本運費。
            if (detail.ExtraWeightUnit <= 0 || billingWeight <= detail.ExtraWeightFrom)
            {
                return detail.BaseFee;
            }

            // 例如續重起 100、續重KG 10、加價 20：超過 100 到 110 加收 20，超過 110 到 120 加收 40。
            return detail.BaseFee + Math.Ceiling((billingWeight - detail.ExtraWeightFrom) / detail.ExtraWeightUnit) * detail.ExtraFee;
        }

        /// <summary>
        /// 依運價設定的進位方式與小數位數計算計費重量。
        /// </summary>
        private static decimal RoundWeight(decimal weight, FreightWeightRounding rounding, int decimals)
        {
            switch (rounding)
            {
                case FreightWeightRounding.Ceiling:
                    return decimal.Round(weight, decimals, MidpointRounding.ToPositiveInfinity);
                case FreightWeightRounding.Round:
                    return decimal.Round(weight, decimals, MidpointRounding.AwayFromZero);
                case FreightWeightRounding.Floor:
                    return decimal.Round(weight, decimals, MidpointRounding.ToNegativeInfinity);
                default:
                    throw new ArgumentOutOfRangeException(nameof(rounding), rounding, "重量進位方式不正確");
            }
        }
    }
}
