using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;

namespace Service.Extensions
{
    public static class ConvertToEnumExtensions
    {
        public static T ToEnum<T>(this object value) where T : struct, Enum
        {
            if (value == null)
            {
                throw new ArgumentNullException(nameof(value), "Value cannot be null");
            }

            if (Enum.TryParse(value.ToString(), true, out T result))
            {
                return result;
            }
            else if (int.TryParse(value.ToString(), out int intValue) && Enum.IsDefined(typeof(T), intValue))
            {
                return (T)Enum.ToObject(typeof(T), intValue);
            }
            else
            {
                throw new ArgumentException($"Cannot convert {value} to {typeof(T).Name}");
            }
        }

        public static string ToDescription(this Enum value)
        {
            FieldInfo field = value.GetType().GetField(value.ToString());
            if (field != null)
            {
                DescriptionAttribute attribute = (DescriptionAttribute)Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute));
                if (attribute != null)
                {
                    return attribute.Description;
                }
            }
            return value.ToString();
        }

        /// <summary>
        /// 取得 enum 值標註的所有 <see cref="AliasAttribute"/> 名稱；沒有標註時回傳空集合。
        /// </summary>
        public static IEnumerable<string> GetAliases(this Enum value)
        {
            FieldInfo field = value.GetType().GetField(value.ToString());
            if (field == null)
            {
                return Enumerable.Empty<string>();
            }

            return field.GetCustomAttributes<AliasAttribute>(false)
                .Select(x => x.Name)
                .ToList();
        }

    }
}
