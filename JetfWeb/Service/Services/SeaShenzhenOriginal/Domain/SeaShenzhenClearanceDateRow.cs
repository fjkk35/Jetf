using Service.Data;
using Service.Extensions;
using System;
using System.Globalization;

namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 新遞主號清關日期查詢結果列。
    /// </summary>
    public class SeaShenzhenClearanceDateRow
    {
        /// <summary>匯入日期。</summary>
        public string DataDate { get; }

        /// <summary>報關行名稱。</summary>
        public string DataTypeDisplay { get; }

        /// <summary>主號。</summary>
        public string MainNumber { get; }

        /// <summary>清關日期，未填寫時為空。</summary>
        public string ClearanceDate { get; }

        /// <summary>查詢當下的資料版本。</summary>
        public string Version { get; }

        /// <summary>以不含時區的日期字串傳送日期欄位。</summary>
        public SeaShenzhenClearanceDateRow(SeaShenzhenClearanceDateEntity entity)
        {
            DataDate = entity.DataDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            DataTypeDisplay = entity.DataType.ToDescription();
            MainNumber = entity.MainNumber;
            ClearanceDate = entity.ClearanceDate?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            Version = Convert.ToBase64String(entity.RowVersion);
        }
    }
}
