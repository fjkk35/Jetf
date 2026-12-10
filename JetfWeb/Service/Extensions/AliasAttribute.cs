using System;

namespace Service.Extensions
{
    /// <summary>
    /// enum 值的其他可接受名稱，例如簡體寫法；同一個值可標註多個。
    /// </summary>
    [AttributeUsage(AttributeTargets.Field, Inherited = false, AllowMultiple = true)]
    public sealed class AliasAttribute : Attribute
    {
        /// <summary>
        /// 建立 enum 值的其他可接受名稱。
        /// </summary>
        /// <param name="name">可接受的名稱。</param>
        public AliasAttribute(string name)
        {
            Name = name;
        }

        /// <summary>
        /// 可接受的名稱。
        /// </summary>
        public string Name { get; }
    }
}
