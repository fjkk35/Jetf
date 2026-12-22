using System.Collections.Generic;

namespace Service.Models.AiAssistant
{
    /// <summary>
    /// 知識文件開頭「AI權限」區塊的一列：一個選單功能需要的權限，以及這個功能用到的資料。
    /// </summary>
    public sealed class AiFunctionPermission
    {
        /// <summary>
        /// 功能名稱，格式為「選單群組 → 選單名稱」，文字與左側選單相同。
        /// </summary>
        public string MenuName { get; set; }

        /// <summary>
        /// 權限代碼，具有其中一個即可使用。
        /// </summary>
        public IReadOnlyList<string> Codes { get; set; }

        /// <summary>
        /// 這個功能用到的資料表、檢視與預存程序，格式為「資料庫.名稱」，例如 jetf.FEE_MASTER。
        /// </summary>
        public IReadOnlyList<string> Objects { get; set; }
    }
}
