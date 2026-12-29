using Service.Data;
using System;

namespace Service.Services.CustomerFreightPrice
{
    /// <summary>
    /// 一種可以複製給其他客戶的資料。
    /// </summary>
    /// <typeparam name="TEntity">資料表類別。</typeparam>
    public sealed class CustomerCopyKind<TEntity> where TEntity : CustomerPeriodEntity
    {
        /// <summary>
        /// 建立可複製的資料種類。
        /// </summary>
        /// <param name="name">資料名稱。</param>
        /// <param name="describe">內容的簡短說明。</param>
        /// <param name="clone">複製內容；客戶、起迄日期與建立資訊另外填入。</param>
        /// <param name="isSameKey">同一客戶的兩筆資料是否不可日期重疊；未提供時全部不可重疊。</param>
        public CustomerCopyKind(string name, Func<TEntity, string> describe, Func<TEntity, TEntity> clone, Func<TEntity, TEntity, bool> isSameKey = null)
        {
            Name = name;
            Describe = describe;
            Clone = clone;
            IsSameKey = isSameKey ?? ((left, right) => true);
        }

        /// <summary>
        /// 資料名稱。
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// 內容的簡短說明。
        /// </summary>
        public Func<TEntity, string> Describe { get; }

        /// <summary>
        /// 複製內容。
        /// </summary>
        public Func<TEntity, TEntity> Clone { get; }

        /// <summary>
        /// 同一客戶的兩筆資料是否不可日期重疊。
        /// </summary>
        public Func<TEntity, TEntity, bool> IsSameKey { get; }
    }
}
