using Service.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Service.Extensions
{
    public static class EnumHelper
    {
        /// <summary>
        /// 將列舉轉為選項清單。
        /// </summary>
        /// <typeparam name="TEnum">Enum 類型</typeparam>
        /// <returns>依列舉順序排列的選項。</returns>
        public static IEnumerable<OptionModel> GetOptions<TEnum>() where TEnum : Enum
        {
            return Enum.GetValues(typeof(TEnum))
                       .Cast<TEnum>()
                       .Select(e => new OptionModel
                       {
                           Text = e.ToDescription(),
                           Value = e.ToString()
                       });
        }
    }
}
