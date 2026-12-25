using System;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Service.Tests.Support
{
    /// <summary>
    /// 呼叫服務內的私有靜態計算方法，不需要為了測試更改正式程式的存取層級。
    /// </summary>
    internal static class Private
    {
        /// <summary>依名稱與參數型別呼叫靜態方法，並還原方法拋出的原始例外。</summary>
        public static object Call(Type type, string name, params object[] arguments)
        {
            var method = type.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                .SingleOrDefault(candidate => candidate.Name == name && Matches(candidate.GetParameters(), arguments));
            if (method == null)
                throw new MissingMethodException(type.FullName, name);

            try
            {
                return method.Invoke(null, arguments);
            }
            catch (TargetInvocationException ex)
            {
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }
        }

        /// <summary>呼叫靜態方法並轉為指定型別。</summary>
        public static T Call<T>(Type type, string name, params object[] arguments) => (T)Call(type, name, arguments);

        private static bool Matches(ParameterInfo[] parameters, object[] arguments)
        {
            return parameters.Length == arguments.Length && parameters.Zip(arguments, (parameter, argument) =>
                argument == null || parameter.IsOut || parameter.ParameterType.IsInstanceOfType(argument)).All(match => match);
        }
    }
}
