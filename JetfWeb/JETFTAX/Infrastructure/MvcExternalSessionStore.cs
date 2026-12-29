using JETFTAX.Extensions;
using Microsoft.AspNetCore.Http;
using Service.Services;
using System;
using System.Runtime.Caching;

namespace JETFTAX.Infrastructure
{
    /// <summary>
    /// 保留 EZWay、華儲與遠雄的登入狀態。內容含 Cookie 等無法轉成文字的物件，因此放在伺服器記憶體，
    /// Session 只存識別碼；Session 結束後就無法再取得。
    /// </summary>
    public sealed class MvcExternalSessionStore : IExternalSessionStore
    {
        private const string StoreIdKey = "external_session_id";

        // 需大於 Program 設定的 Session 逾時（480 分鐘），避免網站仍登入時外部系統的登入狀態先消失。
        private static readonly TimeSpan IdleTimeout = TimeSpan.FromHours(24);
        private static readonly MemoryCache Items = new MemoryCache("ExternalSession");
        private readonly HttpContext _context;

        public MvcExternalSessionStore(HttpContext context)
        {
            _context = context;
        }

        public T Get<T>(string key) where T : class
        {
            return _context.GetSession()?.GetString(StoreIdKey) is string id ? Items.Get(ItemKey(id, key)) as T : null;
        }

        public void Set(string key, object value)
        {
            var session = _context.GetSession();
            if (session == null)
            {
                return;
            }

            if (!(session.GetString(StoreIdKey) is string id))
            {
                id = Guid.NewGuid().ToString("N");
                session.SetString(StoreIdKey, id);
            }

            if (value == null)
            {
                Items.Remove(ItemKey(id, key));
                return;
            }

            // 登入狀態不可因記憶體不足被提前清除。
            Items.Set(ItemKey(id, key), value, new CacheItemPolicy
            {
                SlidingExpiration = IdleTimeout,
                Priority = CacheItemPriority.NotRemovable
            });
        }

        private static string ItemKey(string id, string key) => $"{id}:{key}";
    }
}
