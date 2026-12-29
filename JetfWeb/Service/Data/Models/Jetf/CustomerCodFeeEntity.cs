using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 客戶的代收貨款手續費：BaseAmount 元內收 BaseFee 元，每加 ExtraAmount 元另加 ExtraFee 元。
    /// </summary>
    [Table("CustomerCodFee", Schema = "dbo")]
    public sealed class CustomerCodFeeEntity : CustomerPeriodEntity
    {
        /// <summary>
        /// 代收貨款在這個金額以內（含）時，只收 BaseFee。
        /// </summary>
        public decimal BaseAmount { get; set; }

        /// <summary>
        /// 代收貨款在 BaseAmount 以內的手續費。
        /// </summary>
        public decimal BaseFee { get; set; }

        /// <summary>
        /// 超過 BaseAmount 後，每增加這個金額就另加一次 ExtraFee，不滿一次也算一次；不另加時為 0。
        /// </summary>
        public decimal ExtraAmount { get; set; }

        /// <summary>
        /// 每增加 ExtraAmount 另加的手續費；不另加時為 0。
        /// </summary>
        public decimal ExtraFee { get; set; }
    }
}
