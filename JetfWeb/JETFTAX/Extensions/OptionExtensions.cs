using Service.Models;
using System.Collections.Generic;
using System.Linq;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace JETFTAX.Extensions
{
    /// <summary>
    /// 將服務層的選項轉為 MVC 5 表單及既有 JSON 端點使用的格式。
    /// </summary>
    public static class OptionExtensions
    {
        public static List<SelectListItem> ToSelectListItems(this IEnumerable<OptionModel> options)
        {
            return options.Select(option => new SelectListItem
            {
                Value = option.Value,
                Text = option.Text
            }).ToList();
        }
    }
}
