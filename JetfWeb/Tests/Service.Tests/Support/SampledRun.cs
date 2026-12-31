using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Service.Tests.Support
{
    /// <summary>以固定輸入執行方法並輸出結果文字。單一文字或數值參數使用邊界值，其他參數使用三組範例資料。</summary>
    internal static class SampledRun
    {
        private const BindingFlags Declared = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        /// <summary>沒有年份的日期文字，解析成日期時會補上執行當年。</summary>
        private const string DateWithoutYear = "12.5";

        private static readonly object[] Texts =
        {
            null, "", " ", "0", "1", "-1", " 12 ", DateWithoutYear, "1,234", "1e3", "abc", "Y", "N", "C", "D", "2026-01-02", "2026/1/2", "20260102",
            "2026/01/02 13:45", "2026-02-30", "中文 測試", "全形１２", "TACT", "ftz", "海運", "空運", "0912345678", "a,b\r\nc a", "A/B:C*D", new string('長', 60)
        };

        private static readonly decimal?[] Numbers = { null, -1m, 0m, 0.4m, 0.5m, 1m, 1.5m, 2.5m, 4m, 5m, 20.01m, 99.99m, 1234m, 100000m };

        /// <summary>服務內部攔截連線錯誤後放進結果的訊息，用來找出不應列入的方法。</summary>
        private static readonly string[] ConnectionErrors = { "SQL Server", "underlying provider failed", "transient failure" };

        /// <summary>執行型別內指定名稱的全部多載。</summary>
        public static string Describe(Type type, IEnumerable<string> names)
        {
            var text = new StringBuilder();
            foreach (var name in names)
            {
                var methods = type.GetMethods(Declared).Where(method => method.Name == name && !method.ContainsGenericParameters)
                    .OrderBy(Signature, StringComparer.Ordinal).ToList();
                if (methods.Count == 0) throw new MissingMethodException(type.FullName, name);
                foreach (var method in methods)
                {
                    text.Append($"## {Signature(method)}\n");
                    foreach (var arguments in Inputs(method)) text.Append(Line(type, method, arguments)).Append('\n');
                }
            }
            return text.ToString();
        }

        private static string Signature(MethodInfo method) =>
            $"{method.Name}({string.Join(", ", method.GetParameters().Select(parameter => $"{TypeName(parameter.ParameterType)} {parameter.Name}"))})";

        private static string TypeName(Type type)
        {
            if (type.IsByRef) return $"out {TypeName(type.GetElementType())}";
            return type.IsGenericType ? $"{type.Name.Split('`')[0]}<{string.Join(", ", type.GetGenericArguments().Select(TypeName))}>" : type.Name;
        }

        private static IEnumerable<object[]> Inputs(MethodInfo method)
        {
            var parameters = method.GetParameters();
            var inputs = parameters.Where(parameter => !parameter.IsOut).ToList();
            if (inputs.Count == 0) return new[] { new object[parameters.Length] };
            if (inputs.Count == 1)
            {
                var values = Boundary(inputs[0].ParameterType);
                if (values != null) return values.Select(value => parameters.Select(parameter => parameter.IsOut ? null : value).ToArray());
            }
            return Enumerable.Range(1, 3).Select(seed =>
                parameters.Select(parameter => parameter.IsOut ? null : Sample.Of(parameter.ParameterType, seed, parameter.Name)).ToArray());
        }

        private static IEnumerable<object> Boundary(Type type)
        {
            if (type == typeof(string)) return Texts;
            var target = Nullable.GetUnderlyingType(type) ?? type;
            var isNumber = target == typeof(int) || target == typeof(decimal) || target == typeof(double);
            if (!isNumber) return null;
            return Numbers.Where(number => number.HasValue || type != target)
                .Where(number => target != typeof(int) || number == null || decimal.Truncate(number.Value) == number)
                .Select(number => number == null ? null : Convert.ChangeType(number.Value, target));
        }

        private static string Line(Type type, MethodInfo method, object[] arguments)
        {
            // 方法可能改寫輸入物件，因此先記錄簡單輸入值，執行後再輸出被改寫的內容。
            var simple = arguments.Where((_, index) => !method.GetParameters()[index].IsOut).All(IsSimple);
            var input = simple ? string.Join(", ", arguments.Where((_, index) => !method.GetParameters()[index].IsOut).Select(Dump.Text)) : "範例資料";
            string output;
            try
            {
                var result = Target.Invoke(method, method.IsStatic ? null : Target.Create(type), arguments);
                var changed = method.GetParameters().Select((parameter, index) => new { parameter, index })
                    .Where(item => item.parameter.IsOut || method.ReturnType == typeof(void) && !IsSimple(arguments[item.index]))
                    .Select(item => $"{item.parameter.Name}: {Dump.Text(arguments[item.index])}").ToList();
                if (method.ReturnType != typeof(void)) changed.Insert(0, Dump.Text(result));
                output = string.Join("; ", changed);
            }
            catch (Exception exception)
            {
                // .NET 內建的例外訊息會隨語系與版本改變，只比對由 Service 拋出的訊息。
                output = !IsRuntimeError(exception) && IsOwnCode(exception.TargetSite?.DeclaringType)
                    ? Dump.Text(exception)
                    : exception.GetType().Name;
            }
            if (ConnectionErrors.Any(output.Contains)) throw new InvalidOperationException($"{type.Name}.{method.Name} 會連線資料庫，不可列入範例測試。");
            if (arguments.Contains(DateWithoutYear)) output = output.Replace($"{DateTime.Now.Year}", "今年");
            return $"{input} => {output.TrimEnd('\n')}";
        }

        /// <summary>Service 或共用的 JetfCommon。</summary>
        private static bool IsOwnCode(Type type) => type?.Assembly == typeof(_BaseService).Assembly || type?.Assembly == typeof(EnumTax.ShipmentInboundProcessType).Assembly;

        /// <summary>由執行環境引發的錯誤，訊息同樣會隨語系改變。</summary>
        private static bool IsRuntimeError(Exception exception) =>
            exception is NullReferenceException || exception is IndexOutOfRangeException || exception is InvalidCastException || exception is ArithmeticException;

        private static bool IsSimple(object value) => value == null || value is string || value is Enum || value.GetType().IsPrimitive || value is decimal || value is DateTime;
    }
}
