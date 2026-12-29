using JETFTAX.Infrastructure;
using Microsoft.AspNetCore.Mvc.Filters;

namespace JETFTAX
{
    internal static class FilterConfig
    {
        public static void RegisterGlobalFilters(FilterCollection filters)
        {
            filters.Add(new SessionAuthorizeFilter());
            filters.Add(new RequestTraceFilter());
        }
    }
}
