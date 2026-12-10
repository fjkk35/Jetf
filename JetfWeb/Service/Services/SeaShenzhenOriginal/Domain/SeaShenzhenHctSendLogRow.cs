using System.Collections.Generic;

namespace Service.Services.SeaShenzhenOriginal.Domain
{
    /// <summary>
    /// 新遞託運資料傳送新竹物流的紀錄。
    /// </summary>
    public class SeaShenzhenHctSendLogRow
    {
        /// <summary>
        /// 主鍵。
        /// </summary>
        public long Id { get; set; }

        /// <summary>
        /// 傳送時間。
        /// </summary>
        public string CreatedTimeText { get; set; }

        /// <summary>
        /// HCT 回傳結果代碼。
        /// </summary>
        public string Success { get; set; }

        /// <summary>
        /// 是否傳送成功。
        /// </summary>
        public bool IsSuccess { get; set; }

        /// <summary>
        /// 錯誤訊息。
        /// </summary>
        public string ErrMsg { get; set; }

        /// <summary>
        /// 傳送資料欄位；無法解析時為空清單。
        /// </summary>
        public List<SeaShenzhenHctSendLogField> RequestFields { get; set; }

        /// <summary>
        /// 傳送資料原始 JSON（已格式化）。
        /// </summary>
        public string RequestJson { get; set; }

        /// <summary>
        /// HCT 回應內容（已格式化）。
        /// </summary>
        public string ResponseJson { get; set; }
    }
}
