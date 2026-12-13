using Service.Data;
using Service.Extensions;
using System;

namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 代收金額調整彈窗顯示的託運原檔資料。
    /// </summary>
    public class SeaShenzhenCodAdjustmentRow
    {
        /// <summary>原始託運資料主鍵。</summary>
        public int Id { get; }

        /// <summary>資料日期。</summary>
        public string DataDateText { get; }

        /// <summary>報關行。</summary>
        public string DataTypeDisplay { get; }

        /// <summary>報關號碼。</summary>
        public string TrackingNo { get; }

        /// <summary>託運單號。</summary>
        public string JetfSerial { get; }

        /// <summary>託運原檔目前的到付款。</summary>
        public double? Cc { get; }

        /// <summary>查詢時的託運資料版本。</summary>
        public string Version { get; }

        /// <summary>
        /// 將託運原檔轉成彈窗顯示資料，並將版本編碼為 Base64，供送出時核對。
        /// </summary>
        /// <param name="original">查詢當下的託運原檔。</param>
        public SeaShenzhenCodAdjustmentRow(SeaShenzhenOriginalEntity original)
        {
            Id = original.Id;
            DataDateText = original.DataDate.ToString("yyyy-MM-dd");
            DataTypeDisplay = original.DataType.ToDescription();
            TrackingNo = original.TrackingNo;
            JetfSerial = original.JetfSerial;
            Cc = original.Cc;
            Version = Convert.ToBase64String(original.RowVersion);
        }
    }
}
