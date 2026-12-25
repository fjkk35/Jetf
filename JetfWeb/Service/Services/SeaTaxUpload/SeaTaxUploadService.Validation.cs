using Service.EnumTax;
using Service.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Services.SeaTaxUpload
{
    /// <summary>海運稅金上傳檔案的檔名規則。</summary>
    public partial class SeaTaxUploadService
    {
        /// <summary>各稅金類型的顯示名稱，以及檔名需包含的文字（符合其中一個即可）。</summary>
        private static readonly Dictionary<SeaTaxType, (string DisplayName, string[] Keywords)> FileNameRules =
            new Dictionary<SeaTaxType, (string DisplayName, string[] Keywords)>
            {
                { SeaTaxType.TPCT, ("台北貨櫃", new[] { "tpct", "TPCT" }) },
                { SeaTaxType.TIPC, ("台灣港務", new[] { "港務" }) },
                { SeaTaxType.IPOST, ("高雄郵聯", new[] { "高雄" }) },
                { SeaTaxType.CHWN, ("高雄郵聯(全旺)", new[] { "全旺" }) },
                { SeaTaxType.JFKH, ("高雄郵聯(捷豐)", new[] { "捷豐" }) },
                { SeaTaxType.WAHA, ("萬海", new[] { "萬海" }) },
                { SeaTaxType.UNIJ, ("連捷", new[] { "連捷" }) },
                { SeaTaxType.JFKL, ("基隆港務(捷豐)", new[] { "基隆港" }) },
                { SeaTaxType.DTKL, ("DTKL-TPCT(鼎泰)", new[] { "DTKL", "鼎泰" }) },
                { SeaTaxType.JSTC, ("台中港", new[] { "jstc", "JSTC", "台中港" }) }
            };

        /// <summary>
        /// 驗證海運稅金上傳檔案格式。
        /// </summary>
        /// <param name="fileName">檔名。</param>
        /// <param name="fileType">副檔名。</param>
        /// <param name="taxType">稅金類型。</param>
        /// <param name="date">上傳日期（yyyyMMdd）。</param>
        /// <returns>檢查結果。</returns>
        public ResponseModel ValidateFile(string fileName, string fileType, SeaTaxType taxType, string date)
        {
            var response = new ResponseModel();

            if (fileType != ".xlsx")
            {
                response.status = Status.error;
                response.msg = $"海運-[{FileNameRules[taxType].DisplayName}]副檔名需為xlsx";
                return response;
            }

            var rule = FileNameRules[taxType];
            var containsKeyword = rule.Keywords.Any(keyword => fileName.IndexOf(keyword) >= 0);
            if (!containsKeyword)
            {
                response.status = Status.error;
                response.msg = $"海運-[{rule.DisplayName}]檔名不包含{string.Join("或", rule.Keywords)}，請確認";
                return response;
            }

            if (fileName.IndexOf(date.Substring(4, 4), StringComparison.OrdinalIgnoreCase) < 0)
            {
                response.status = Status.error;
                response.msg = "海運-檔名日期需和上傳日期相同";
                return response;
            }

            return response;
        }
    }
}
