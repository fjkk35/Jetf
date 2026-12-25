using Dapper;
using System;
using System.Text;

namespace Service.Extensions
{
    public static class SqlBuilderExtensions
    {

        /// <summary>
        /// 條件成立時，新增不含參數的 WHERE 子句
        /// </summary>
        public static StringBuilder WhereIf(
            this StringBuilder sql,
            bool condition,
            string clause)
        {
            if (sql == null)
                throw new ArgumentNullException(nameof(sql));

            if (condition && !string.IsNullOrWhiteSpace(clause))
            {
                sql.AppendLine($"AND {clause}");
            }

            return sql;
        }

        /// <summary>
        /// 條件成立時，新增 WHERE 子句並加入參數
        /// </summary>
        public static StringBuilder WhereIf(
            this StringBuilder sql,
            bool condition,
            string clause,
            DynamicParameters parameters,
            Action<DynamicParameters> addParameters)
        {
            if (sql == null)
                throw new ArgumentNullException(nameof(sql));

            if (parameters == null)
                throw new ArgumentNullException(nameof(parameters));

            if (addParameters == null)
                throw new ArgumentNullException(nameof(addParameters));

            if (condition && !string.IsNullOrWhiteSpace(clause))
            {
                sql.AppendLine($"AND {clause}");
                addParameters(parameters);
            }

            return sql;
        }

    }
}
