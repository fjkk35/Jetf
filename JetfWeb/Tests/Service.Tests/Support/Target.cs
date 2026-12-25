using Service.Data;
using Service.Services;
using System;
using System.Linq;
using System.Reflection;
using System.Runtime.ExceptionServices;

namespace Service.Tests.Support
{
    /// <summary>建立服務並呼叫不需要資料庫的執行個體方法。</summary>
    internal static class Target
    {
        /// <summary>依建構式建立服務；DbContext 使用不會連線的測試設定，登入者為固定測試帳號，其他介面給 null。</summary>
        public static object Create(Type type)
        {
            if (type == typeof(JetfDbContext)) return TestDatabase.Jetf();
            if (type == typeof(DataCenterDbContext)) return TestDatabase.DataCenter();
            if (type == typeof(ICurrentUser)) return new FakeCurrentUser();
            if (type.IsInterface || type.IsAbstract || type == typeof(string)) return null;
            if (type.IsValueType) return Activator.CreateInstance(type);

            var constructor = type.GetConstructors(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)
                .OrderBy(candidate => candidate.GetParameters().Length)
                .First();
            return constructor.Invoke(constructor.GetParameters().Select(parameter => CreateDependency(parameter.ParameterType)).ToArray());
        }

        /// <summary>外部系統的用戶端需要正式設定才能建立，測試不會用到，因此給 null。</summary>
        private static object CreateDependency(Type type)
        {
            try
            {
                return Create(type);
            }
            catch (TargetInvocationException)
            {
                return null;
            }
        }

        /// <summary>建立服務並呼叫公開或私有方法，還原方法拋出的原始例外。</summary>
        public static object Call<TService>(string name, params object[] arguments) => Call(Create(typeof(TService)), name, arguments);

        /// <summary>呼叫既有服務的公開或私有方法。</summary>
        public static object Call(object service, string name, params object[] arguments)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var method = service.GetType().GetMethods(flags).Single(candidate =>
                candidate.Name == name && candidate.GetParameters().Length == arguments.Length &&
                candidate.GetParameters().Zip(arguments, (parameter, argument) =>
                    argument == null || parameter.IsOut || parameter.ParameterType.IsInstanceOfType(argument)).All(match => match));
            return Invoke(method, method.IsStatic ? null : service, arguments);
        }

        /// <summary>執行方法並還原原始例外。</summary>
        public static object Invoke(MethodInfo method, object target, object[] arguments)
        {
            try
            {
                return method.Invoke(target, arguments);
            }
            catch (TargetInvocationException ex)
            {
                ExceptionDispatchInfo.Capture(ex.InnerException).Throw();
                throw;
            }
        }
    }
}
