using Service.EnumTax;
using System;

namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 新遞託運資料 Excel 上傳列。
    /// </summary>
    public class SeaShenzhenOriginalUploadRow
    {
        /// <summary>
        /// Excel 列號。
        /// </summary>
        public int RowNo { get; set; }
        public string TrackingNo { get; set; }

        /// <summary>
        /// 主提單號碼。
        /// </summary>
        public string MainNumber { get; set; }
        public string BlNo { get; set; }
        public string OrderNo { get; set; }
        public string JetfSerial { get; set; }
        public string TransTimeText { get; set; }
        public DateTime? TransTime { get; set; }
        public string TransName { get; set; }
        public string Importer { get; set; }
        public string ImporterAddress { get; set; }
        public string ImporterPhone { get; set; }
        public string ItemName { get; set; }
        public string CcText { get; set; }
        /// <summary>上傳的整數代收金額。</summary>
        public int? Cc { get; set; }
        public string QuantityText { get; set; }
        public int? Quantity { get; set; }

        /// <summary>
        /// 材積。
        /// </summary>
        public decimal? Volume { get; set; }
        public string GwText { get; set; }
        public decimal? Gw { get; set; }
        public string Memo { get; set; }
        public string Claimant { get; set; }
        /// <summary>
        /// 稅金支付方式代碼。
        /// </summary>
        public string TaxPayment { get; set; }

        /// <summary>
        /// Excel 上的報關行文字。
        /// </summary>
        public string DataTypeText { get; set; }

        /// <summary>
        /// 報關行，驗證成功後才有值。
        /// </summary>
        public SeaShenzhenTaxDataType? DataType { get; set; }

        /// <summary>
        /// 上傳狀態。
        /// </summary>
        public string UploadStatus { get; set; }
        public string FailFieldName { get; set; }
        public string FailReason { get; set; }
    }
}
