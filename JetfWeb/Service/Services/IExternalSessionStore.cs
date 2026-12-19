namespace Service.Services
{
    /// <summary>
    /// 儲存目前工作階段的外部系統登入狀態。沒有工作階段時讀取回傳 null，寫入不保留。
    /// </summary>
    public interface IExternalSessionStore
    {
        /// <summary>取得指定型別的資料，找不到或型別不符時回傳 null。</summary>
        T Get<T>(string key) where T : class;

        /// <summary>儲存資料，傳入 null 時清除該項目的值。</summary>
        void Set(string key, object value);
    }
}
