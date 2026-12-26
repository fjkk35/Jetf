using System.ComponentModel;
using System.Reflection;

namespace TaxPortalApi.Extensions;

public static class EnumExtensions
{
    /// <summary>
    /// 取得列舉的 Description 文字；沒有定義的代碼回傳數值。
    /// </summary>
    /// <param name="value">列舉值。</param>
    /// <returns>顯示文字。</returns>
    public static string ToDescription(this Enum value)
    {
        var name = value.ToString();
        return value.GetType().GetField(name)?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? name;
    }
}
