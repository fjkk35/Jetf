using System;

namespace Service.Services.SeaShenzhenBill.Domain
{
    /// <summary>
    /// 新遞帳單「請款明細」頁籤的一列。
    /// </summary>
    public sealed class SeaShenzhenBillRow
    {
        /// <summary>
        /// 發送日。
        /// </summary>
        public DateTime ShipDate { get; set; }

        /// <summary>
        /// 明細表號。
        /// </summary>
        public string JetfSerial { get; set; }

        /// <summary>
        /// 客戶用傳票_管理號碼。
        /// </summary>
        public string CustomerRefNo { get; set; }

        /// <summary>
        /// 新遞重量；查無新遞託運資料時為 null。
        /// </summary>
        public decimal? ShenzhenGw { get; set; }

        /// <summary>
        /// 新遞材積；查無新遞託運資料時為 null。
        /// </summary>
        public decimal? ShenzhenVolume { get; set; }

        /// <summary>
        /// 總件數。
        /// </summary>
        public int Quantity { get; set; }

        /// <summary>
        /// 總重量KG。
        /// </summary>
        public decimal Gw { get; set; }

        /// <summary>
        /// 運費，以新遞重量計算；有棧板費時為 0，查無新遞託運資料或沒有適用的運價時為 null。
        /// </summary>
        public decimal? Freight { get; set; }

        /// <summary>
        /// 聯運費。
        /// </summary>
        public decimal IntermodalFee { get; set; }

        /// <summary>
        /// 棧板費，採用新遞同意棧板費。
        /// </summary>
        public decimal PalletFee { get; set; }

        /// <summary>
        /// 代收手續費。
        /// </summary>
        public decimal CodFee { get; set; }

        /// <summary>
        /// 新竹請款金額。
        /// </summary>
        public decimal BillAmount { get; set; }

        /// <summary>
        /// 小計：運費 + 聯運費 + 棧板費 + 代收手續費；沒有運費時為 null。
        /// </summary>
        public decimal? Subtotal => Freight + IntermodalFee + PalletFee + CodFee;

        /// <summary>
        /// 差額：新竹請款金額 - 小計；沒有小計時為 null。
        /// </summary>
        public decimal? Difference => BillAmount - Subtotal;
    }
}
