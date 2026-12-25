using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace Service.Tests.Support
{
    /// <summary>以固定規則產生範例資料。相同型別與序號一定得到相同內容，且不含任何真實資料。</summary>
    internal static class Sample
    {
        private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        /// <summary>建立指定型別的範例值；seed 不同時內容不同。</summary>
        public static object Of(Type type, int seed, string name = "Value", int depth = 0)
        {
            var target = Nullable.GetUnderlyingType(type) ?? type;
            if (target == typeof(string)) return $"{name}{seed}";
            if (target == typeof(bool)) return seed % 2 == 1;
            if (target == typeof(DateTime)) return new DateTime(2026, 1, 1, 8, 30, 0).AddDays(seed).AddMinutes(Offset(name));
            if (target == typeof(TimeSpan)) return TimeSpan.FromMinutes(seed * 90);
            if (target == typeof(Guid)) return new Guid(seed, 0, 0, new byte[8]);
            if (target.IsEnum) return Enum.GetValues(target).GetValue((seed - 1) % Enum.GetValues(target).Length);
            if (target == typeof(char)) return (char)('A' + seed);
            if (target.IsPrimitive || target == typeof(decimal))
            {
                var number = seed * 100 + Offset(name);
                if (target == typeof(byte)) return (byte)seed;
                if (target == typeof(decimal) || target == typeof(double) || target == typeof(float))
                    return Convert.ChangeType(number + 0.5m, target);
                return Convert.ChangeType(number, target);
            }

            if (type == typeof(object)) return $"{name}{seed}";
            if (type == typeof(IWorkbook)) return new XSSFWorkbook();
            if (type == typeof(ISheet)) return new XSSFWorkbook().CreateSheet(name);
            if (type == typeof(IRow)) return new XSSFWorkbook().CreateSheet(name).CreateRow(0);
            if (type == typeof(ICell)) return new XSSFWorkbook().CreateSheet(name).CreateRow(0).CreateCell(0);
            if (depth > 2) return null;
            if (type.IsArray) return Fill(Array.CreateInstance(type.GetElementType(), 2), type.GetElementType(), name, seed, depth);
            if (TryCreateCollection(type, seed, name, depth, out var collection)) return collection;
            if (type.IsAbstract || type.IsInterface || typeof(Delegate).IsAssignableFrom(type)) return null;
            if (type.Namespace?.StartsWith("Service", StringComparison.Ordinal) != true && type != typeof(object)) return null;
            return Instance(type, seed, depth);
        }

        /// <summary>建立範例物件，再以 configure 指定測試關心的欄位。</summary>
        public static T Of<T>(int seed, Action<T> configure = null)
        {
            var value = (T)Of(typeof(T), seed);
            configure?.Invoke(value);
            return value;
        }

        /// <summary>建立序號由 1 開始的範例清單。</summary>
        public static List<T> List<T>(int count, Action<T, int> configure = null)
        {
            return Enumerable.Range(1, count).Select(seed => Of<T>(seed, value => configure?.Invoke(value, seed))).ToList();
        }

        private static object Instance(Type type, int seed, int depth)
        {
            var constructor = type.GetConstructors(Members).OrderBy(candidate => candidate.GetParameters().Length).FirstOrDefault();
            var instance = constructor == null
                ? Activator.CreateInstance(type)
                : constructor.Invoke(constructor.GetParameters().Select(p => Of(p.ParameterType, seed, p.Name, depth + 1)).ToArray());
            foreach (var property in type.GetProperties(Members).Where(p => p.GetSetMethod(true) != null && p.GetIndexParameters().Length == 0))
                property.SetValue(instance, Of(property.PropertyType, seed, property.Name, depth + 1));
            foreach (var field in type.GetFields(BindingFlags.Instance | BindingFlags.Public).Where(f => !f.IsInitOnly))
                field.SetValue(instance, Of(field.FieldType, seed, field.Name, depth + 1));
            return instance;
        }

        private static bool TryCreateCollection(Type type, int seed, string name, int depth, out object collection)
        {
            collection = null;
            if (!type.IsGenericType) return false;
            var arguments = type.GetGenericArguments();
            if (arguments.Length == 2 && type.IsAssignableFrom(typeof(Dictionary<,>).MakeGenericType(arguments)))
            {
                var dictionary = (IDictionary)Activator.CreateInstance(typeof(Dictionary<,>).MakeGenericType(arguments));
                for (var index = 0; index < 2; index++)
                {
                    var key = Of(arguments[0], seed + index, name, depth + 1);
                    if (key != null && !dictionary.Contains(key)) dictionary.Add(key, Of(arguments[1], seed + index, $"{name}Item", depth + 1));
                }
                collection = dictionary;
                return true;
            }

            if (arguments.Length != 1) return false;
            foreach (var definition in new[] { typeof(List<>), typeof(HashSet<>) })
            {
                var concrete = definition.MakeGenericType(arguments);
                if (!type.IsAssignableFrom(concrete)) continue;
                var values = Fill(Array.CreateInstance(arguments[0], 3), arguments[0], name, seed, depth);
                collection = Activator.CreateInstance(concrete, values);
                return true;
            }
            return false;
        }

        private static Array Fill(Array values, Type elementType, string name, int seed, int depth)
        {
            for (var index = 0; index < values.Length; index++)
                values.SetValue(Of(elementType, seed + index, name, depth + 1), index);
            return values;
        }

        private static int Offset(string name) => name.Sum(character => character) % 97;
    }
}
