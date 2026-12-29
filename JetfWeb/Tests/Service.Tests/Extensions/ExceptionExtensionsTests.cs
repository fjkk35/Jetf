using Service.Extensions;
using System;
using System.Data.Entity.Core;
using System.Data.SqlClient;
using System.Linq;
using System.Reflection;
using Xunit;

namespace Service.Tests.Extensions
{
    /// <summary>顯示給使用者的錯誤訊息。</summary>
    public sealed class ExceptionExtensionsTests
    {
        private const string WrapperMessage = "An error occurred while executing the command definition. See the inner exception for details.";

        [Fact]
        public void 資料庫逾時顯示固定訊息()
        {
            var timeout = CreateSqlException(-2, "Timeout expired.");

            Assert.Equal("資料庫忙碌，請稍後再試", timeout.GetUserMessage());
            Assert.Equal("資料庫忙碌，請稍後再試", new EntityCommandExecutionException(WrapperMessage, timeout).GetUserMessage());
        }

        [Fact]
        public void 其他資料庫錯誤顯示實際原因()
        {
            var error = CreateSqlException(208, "Invalid object name 'x'.");

            Assert.Equal("Invalid object name 'x'.", new EntityCommandExecutionException(WrapperMessage, error).GetUserMessage());
        }

        [Fact]
        public void 一般例外維持原訊息() => Assert.Equal("查詢失敗", new InvalidOperationException("查詢失敗", new Exception("內層")).GetUserMessage());

        /// <summary>SqlException 沒有公開的建構式，只能用反射建立。</summary>
        private static SqlException CreateSqlException(int number, string message)
        {
            const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Static | BindingFlags.NonPublic;
            var constructor = typeof(SqlError).GetConstructors(Hidden).OrderBy(item => item.GetParameters().Length).First();
            var values = new object[] { number, (byte)0, (byte)11, "server", message, "", 0 };
            var error = constructor.Invoke(constructor.GetParameters().Select((parameter, index) => index < values.Length ? values[index] : parameter.HasDefaultValue ? parameter.DefaultValue : null).ToArray());
            var errors = (SqlErrorCollection)Activator.CreateInstance(typeof(SqlErrorCollection), true);
            typeof(SqlErrorCollection).GetMethod("Add", Hidden).Invoke(errors, new[] { error });
            return (SqlException)typeof(SqlException).GetMethod("CreateException", Hidden, null, new[] { typeof(SqlErrorCollection), typeof(string) }, null).Invoke(null, new object[] { errors, "1.0" });
        }
    }
}
