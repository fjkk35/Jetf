using Service.EnumTax;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;

namespace Service.Data
{
    /// <summary>
    /// 客戶運價（應收費用）主檔。相同客戶、供應商、作業類型的運價起迄日期不可重疊；Id 也是畫面上的運價編號。
    /// </summary>
    [Table("CustomerFreightPrice", Schema = "dbo")]
    public sealed class CustomerFreightPriceEntity : CustomerPeriodEntity
    {
        /// <summary>
        /// 供應商。
        /// </summary>
        public FreightSupplier Supplier { get; set; }

        /// <summary>
        /// 作業類型。
        /// </summary>
        public FreightJobType JobType { get; set; }

        /// <summary>
        /// 計費類型。
        /// </summary>
        public FreightBillingType BillingType { get; set; }

        /// <summary>
        /// 重量進位方式。
        /// </summary>
        public FreightWeightRounding WeightRounding { get; set; }

        /// <summary>
        /// 重量小數位數。
        /// </summary>
        public int WeightDecimals { get; set; }

        /// <summary>
        /// 各地區、重量段的運價。
        /// </summary>
        [InverseProperty(nameof(CustomerFreightPriceDetailEntity.Price))]
        public ICollection<CustomerFreightPriceDetailEntity> Details { get; set; }
    }
}
