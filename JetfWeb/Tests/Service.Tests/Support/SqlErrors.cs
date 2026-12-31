using Microsoft.Data.SqlClient;
using System;
using System.Linq;
using System.Reflection;

namespace Service.Tests.Support
{
    /// <summary>建立資料庫錯誤。SqlException 沒有公開的建構子，以反射建立，不需要連線。</summary>
    internal static class SqlErrors
    {
        private const BindingFlags Flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;

        /// <summary>建立指定代碼、預存程序與行號的錯誤。</summary>
        public static SqlException Create(int number, string procedure, int line)
        {
            var errors = (SqlErrorCollection)Activator.CreateInstance(typeof(SqlErrorCollection), true);
            var constructor = typeof(SqlError).GetConstructors(Flags).OrderBy(item => item.GetParameters().Length).First();
            var error = constructor.Invoke(constructor.GetParameters().Select(parameter => Value(parameter, number, procedure, line)).ToArray());
            typeof(SqlErrorCollection).GetMethod("Add", Flags).Invoke(errors, new[] { error });

            var create = typeof(SqlException).GetMethod("CreateException", Flags, null, new[] { typeof(SqlErrorCollection), typeof(string) }, null);
            return (SqlException)create.Invoke(null, new object[] { errors, "16.0" });
        }

        private static object Value(ParameterInfo parameter, int number, string procedure, int line) => parameter.Name switch
        {
            "infoNumber" => number,
            "procedure" => procedure,
            "lineNumber" => line,
            "errorMessage" => "資料庫錯誤",
            _ when parameter.HasDefaultValue => parameter.DefaultValue,
            _ => parameter.ParameterType.IsValueType ? Activator.CreateInstance(parameter.ParameterType) : null
        };
    }
}
