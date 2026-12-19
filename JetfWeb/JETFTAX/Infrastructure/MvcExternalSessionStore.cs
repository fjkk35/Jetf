using Service.Services;
using System.Web;

namespace JETFTAX.Infrastructure
{
    /// <summary>
    /// 使用目前 MVC 要求的 Session 保留 EZWay、華儲與遠雄的登入狀態。
    /// </summary>
    public sealed class MvcExternalSessionStore : IExternalSessionStore
    {
        private readonly HttpContextBase _context;

        public MvcExternalSessionStore(HttpContextBase context)
        {
            _context = context;
        }

        public T Get<T>(string key) where T : class
        {
            return _context?.Session?[key] as T;
        }

        public void Set(string key, object value)
        {
            var session = _context?.Session;
            if (session != null)
            {
                session[key] = value;
            }
        }
    }
}
