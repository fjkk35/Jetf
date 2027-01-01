using Service.Data;
using Service.Services.CustomerFreightPrice;
using Service.Services.SeaShenzhenBill.Domain;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Services.SeaShenzhenBill
{
    /// <summary>
    /// 新遞帳單的金額計算，不連線資料庫。
    /// </summary>
    public static class SeaShenzhenBillCalculator
    {
        /// <summary>新竹物流每一單位代收手續費向捷豐收取的金額。</summary>
        private const decimal HctCodFeeUnit = 22;

        /// <summary>每一單位代收手續費向新遞收取的金額。</summary>
        private const decimal ShenzhenCodFeeUnit = 30;

        /// <summary>
        /// 計算一筆請款明細。有棧板費時運費為 0，否則依發送日適用的運價，以新遞重量計算。
        /// </summary>
        /// <param name="bill">新竹物流的請款明細。</param>
        /// <param name="shipment">新遞託運資料；查無資料時為 null。</param>
        /// <param name="palletFee">新遞同意棧板費；沒有轉棧板配送時為 0。</param>
        /// <param name="prices">客戶全部期間的運價，需包含明細。</param>
        public static SeaShenzhenBillRow CreateRow(
            SeaShenzhenHctBillEntity bill,
            SeaShenzhenBillShipment shipment,
            decimal palletFee,
            IEnumerable<CustomerFreightPriceEntity> prices)
        {
            return new SeaShenzhenBillRow
            {
                ShipDate = bill.ShipDate,
                JetfSerial = bill.JetfSerial,
                CustomerRefNo = bill.CustomerRefNo,
                ShenzhenGw = shipment?.Gw,
                ShenzhenVolume = shipment?.Volume,
                Quantity = bill.Quantity,
                Gw = bill.Gw,
                Freight = palletFee > 0 ? 0 : CalculateFreight(bill.ShipDate, shipment, prices),
                IntermodalFee = bill.IntermodalFee,
                PalletFee = palletFee,
                CodFee = CalculateCodFee(bill.AdditionalFee),
                BillAmount = bill.BillAmount
            };
        }

        /// <summary>
        /// 列出帳單已產生但需要確認的請款明細，順序不變；沒有時為空清單。
        /// </summary>
        /// <param name="rows">請款明細。</param>
        public static List<SeaShenzhenBillWarning> GetWarnings(IEnumerable<SeaShenzhenBillRow> rows)
        {
            return rows
                .Select(row => new SeaShenzhenBillWarning
                {
                    JetfSerial = row.JetfSerial,
                    Reason = GetWarningReason(row)
                })
                .Where(x => x.Reason != null)
                .ToList();
        }

        /// <summary>
        /// 取得一筆請款明細需要確認的原因；資料齊全時為 null。
        /// </summary>
        private static string GetWarningReason(SeaShenzhenBillRow row)
        {
            // 有新遞重量代表查得到託運資料，運費空白就是沒有適用的運價。
            if (row.ShenzhenGw.HasValue)
            {
                return row.Freight.HasValue ? null : "沒有適用的運價，運費、小計與差額空白";
            }

            // 查無託運資料但有運費，代表有棧板費、運費為 0，不需要重量也能計算小計。
            return row.Freight.HasValue
                ? "查無新遞託運資料，新遞重量與新遞材積空白"
                : "查無新遞託運資料，新遞重量、新遞材積、運費、小計與差額空白";
        }

        /// <summary>
        /// 新竹物流的附加費用換算成向新遞收取的代收手續費，例如 44 元是 2 個單位，收 60 元。
        /// </summary>
        private static decimal CalculateCodFee(decimal additionalFee)
        {
            return additionalFee > 0 ? decimal.Round(additionalFee * ShenzhenCodFeeUnit / HctCodFeeUnit, 2) : 0;
        }

        /// <summary>
        /// 以發送日適用的運價、不分地區的明細與新遞重量計算運費；查無新遞託運資料或沒有適用的運價時為 null。
        /// </summary>
        private static decimal? CalculateFreight(DateTime shipDate, SeaShenzhenBillShipment shipment, IEnumerable<CustomerFreightPriceEntity> prices)
        {
            if (shipment == null)
            {
                return null;
            }

            // 運價的開始與結束日期包含當天，期間不重疊，所以最多只有一筆適用。
            var price = prices.FirstOrDefault(x => CustomerPeriodRules.IsEffective(x, shipDate));
            return price == null ? null : CustomerFreightCalculator.Calculate(price, null, shipment.Gw);
        }
    }
}
