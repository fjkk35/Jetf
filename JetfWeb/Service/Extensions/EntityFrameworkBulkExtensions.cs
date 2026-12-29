using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data;
using System.Data.Common;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;

namespace Service.Data
{
    /// <summary>
    /// 專案內使用的 EF Core bulk helper，避免依賴需授權的第三方 bulk methods。
    /// </summary>
    public static class EntityFrameworkBulkExtensions
    {
        private const string BulkOrderColumnName = "__BulkOrder";

        public static void BulkInsert<TEntity>(
            this DbContext context,
            IEnumerable<TEntity> entities,
            Action<BulkOperationOptions> optionsAction = null)
            where TEntity : class
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var rows = (entities ?? Enumerable.Empty<TEntity>()).ToList();
            if (rows.Count == 0)
            {
                return;
            }

            var options = new BulkOperationOptions();
            optionsAction?.Invoke(options);

            if (!(context.Database.GetDbConnection() is SqlConnection connection))
            {
                context.Set<TEntity>().AddRange(rows);
                context.SaveChanges();
                return;
            }

            if (options.AutoMapOutputDirection)
            {
                var identityMap = GetIdentityPropertyMap(typeof(TEntity));
                if (identityMap == null)
                {
                    context.Set<TEntity>().AddRange(rows);
                    context.SaveChanges();
                    return;
                }

                BulkInsertWithIdentityOutput(context, connection, rows, options, identityMap);
                return;
            }

            var shouldClose = connection.State == ConnectionState.Closed;
            var transaction = context.Database.CurrentTransaction?.GetDbTransaction() as SqlTransaction;

            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                var maps = GetInsertPropertyMaps(typeof(TEntity));
                var table = CreateDataTable(rows, maps);

                using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = GetTableName(typeof(TEntity));
                    bulkCopy.BatchSize = options.BatchSize;
                    bulkCopy.BulkCopyTimeout = context.Database.GetCommandTimeout() ?? options.TimeoutSeconds;

                    foreach (var map in maps)
                    {
                        bulkCopy.ColumnMappings.Add(map.Property.Name, map.ColumnName);
                    }

                    bulkCopy.WriteToServer(table);
                }
            }
            finally
            {
                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }

        private static void BulkInsertWithIdentityOutput<TEntity>(
            DbContext context,
            SqlConnection connection,
            List<TEntity> rows,
            BulkOperationOptions options,
            PropertyMap identityMap)
            where TEntity : class
        {
            var maps = GetInsertPropertyMaps(typeof(TEntity));
            if (maps.Count == 0)
            {
                context.Set<TEntity>().AddRange(rows);
                context.SaveChanges();
                return;
            }

            var table = CreateOrderedDataTable(rows, maps);
            var tempTableName = "#BulkInsert_" + Guid.NewGuid().ToString("N");
            var shouldClose = connection.State == ConnectionState.Closed;
            var transaction = context.Database.CurrentTransaction?.GetDbTransaction() as SqlTransaction;
            var timeout = context.Database.GetCommandTimeout() ?? options.TimeoutSeconds;

            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                using (var command = new SqlCommand(CreateBulkInsertTempTableSql(tempTableName, maps), connection, transaction))
                {
                    command.CommandTimeout = timeout;
                    command.ExecuteNonQuery();
                }

                using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = tempTableName;
                    bulkCopy.BatchSize = options.BatchSize;
                    bulkCopy.BulkCopyTimeout = timeout;
                    bulkCopy.ColumnMappings.Add(BulkOrderColumnName, BulkOrderColumnName);

                    foreach (var map in maps)
                    {
                        bulkCopy.ColumnMappings.Add(map.Property.Name, map.Property.Name);
                    }

                    bulkCopy.WriteToServer(table);
                }

                using (var command = new SqlCommand(CreateBulkInsertOutputSql(typeof(TEntity), tempTableName, maps, identityMap), connection, transaction))
                {
                    command.CommandTimeout = timeout;
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            var rowIndex = reader.GetInt32(0);
                            SetPropertyValue(identityMap.Property, rows[rowIndex], reader.GetValue(1));
                        }
                    }
                }
            }
            finally
            {
                TryDropTempTable(connection, transaction, tempTableName);

                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }

        public static void BulkUpdate<TEntity>(this DbContext context, IEnumerable<TEntity> entities)
            where TEntity : class
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            var rows = (entities ?? Enumerable.Empty<TEntity>()).ToList();
            if (rows.Count == 0)
            {
                return;
            }

            if (context.Database.GetDbConnection() is SqlConnection connection)
            {
                BulkUpdateWithTempTable(context, connection, rows);
                return;
            }

            UpdateWithChangeTracker(context, rows);
        }

        public static int DeleteByColumnValues<TEntity, TValue>(
            this DbContext context,
            IEnumerable<TValue> values,
            Expression<Func<TEntity, TValue>> columnExpression,
            int batchSize = 1000)
            where TEntity : class
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (columnExpression == null)
            {
                throw new ArgumentNullException(nameof(columnExpression));
            }

            if (batchSize <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(batchSize), "Batch size must be greater than 0.");
            }

            var rows = (values ?? Enumerable.Empty<TValue>())
                .Distinct()
                .ToList();
            if (rows.Count == 0)
            {
                return 0;
            }

            if (!(context.Database.GetDbConnection() is SqlConnection connection))
            {
                throw new NotSupportedException("DeleteByColumnValues only supports SQL Server connections.");
            }

            var tableName = GetTableName(typeof(TEntity));
            var columnName = QuoteIdentifier(GetColumnName(columnExpression));
            var valueColumnName = "Value";
            var tempTableName = "#DeleteByColumnValues_" + Guid.NewGuid().ToString("N");
            var shouldClose = connection.State == ConnectionState.Closed;
            var transaction = context.Database.CurrentTransaction?.GetDbTransaction() as SqlTransaction;

            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                using (var command = new SqlCommand(CreateDeleteTempTableSql<TValue>(tempTableName, valueColumnName), connection, transaction))
                {
                    command.CommandTimeout = context.Database.GetCommandTimeout() ?? 600;
                    command.ExecuteNonQuery();
                }

                var table = CreateSingleColumnDataTable(rows, valueColumnName);
                using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = tempTableName;
                    bulkCopy.BatchSize = batchSize;
                    bulkCopy.BulkCopyTimeout = context.Database.GetCommandTimeout() ?? 600;
                    bulkCopy.ColumnMappings.Add(valueColumnName, valueColumnName);
                    bulkCopy.WriteToServer(table);
                }

                using (var command = new SqlCommand(CreateDeleteByColumnValuesSql(tableName, columnName, tempTableName, valueColumnName), connection, transaction))
                {
                    command.CommandTimeout = context.Database.GetCommandTimeout() ?? 600;
                    return command.ExecuteNonQuery();
                }
            }
            finally
            {
                TryDropTempTable(connection, transaction, tempTableName);

                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }

        public static int DeleteWhere<TEntity>(this DbContext context, IQueryable<TEntity> source)
            where TEntity : class
        {
            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (!(context.Database.GetDbConnection() is SqlConnection connection))
            {
                throw new NotSupportedException("DeleteWhere only supports SQL Server connections.");
            }

            var keyMaps = GetKeyPropertyMaps(typeof(TEntity));
            var shouldClose = connection.State == ConnectionState.Closed;
            var transaction = context.Database.CurrentTransaction?.GetDbTransaction() as SqlTransaction;

            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                using (var sourceCommand = source.CreateDbCommand())
                using (var command = new SqlCommand(CreateDeleteWhereSql(typeof(TEntity), sourceCommand.CommandText, keyMaps), connection, transaction))
                {
                    command.CommandTimeout = context.Database.GetCommandTimeout() ?? 600;
                    command.Parameters.AddRange(TakeSqlParameters(sourceCommand));
                    return command.ExecuteNonQuery();
                }
            }
            finally
            {
                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }

        private static void BulkUpdateWithTempTable<TEntity>(DbContext context, SqlConnection connection, List<TEntity> rows)
            where TEntity : class
        {
            var entityType = typeof(TEntity);
            var keyMaps = GetKeyPropertyMaps(entityType);
            var updateMaps = GetUpdatePropertyMaps(entityType, keyMaps);

            if (updateMaps.Count == 0)
            {
                return;
            }

            var maps = keyMaps.Concat(updateMaps).ToList();
            var table = CreateDataTable(rows, maps);
            var tempTableName = "#BulkUpdate_" + Guid.NewGuid().ToString("N");
            var shouldClose = connection.State == ConnectionState.Closed;
            var transaction = context.Database.CurrentTransaction?.GetDbTransaction() as SqlTransaction;

            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                using (var command = new SqlCommand(CreateBulkUpdateTempTableSql(tempTableName, maps), connection, transaction))
                {
                    command.CommandTimeout = context.Database.GetCommandTimeout() ?? 600;
                    command.ExecuteNonQuery();
                }

                using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = tempTableName;
                    bulkCopy.BatchSize = 5000;
                    bulkCopy.BulkCopyTimeout = context.Database.GetCommandTimeout() ?? 600;

                    foreach (var map in maps)
                    {
                        bulkCopy.ColumnMappings.Add(map.Property.Name, map.Property.Name);
                    }

                    bulkCopy.WriteToServer(table);
                }

                using (var command = new SqlCommand(CreateBulkUpdateSql(entityType, tempTableName, keyMaps, updateMaps), connection, transaction))
                {
                    command.CommandTimeout = context.Database.GetCommandTimeout() ?? 600;
                    command.ExecuteNonQuery();
                }

                foreach (var row in rows)
                {
                    var entry = context.Entry(row);
                    if (entry.State != EntityState.Detached)
                    {
                        // 已寫入資料庫，把目前的值當成原始值，避免之後 SaveChanges 再更新一次。
                        entry.OriginalValues.SetValues(entry.CurrentValues);
                        entry.State = EntityState.Unchanged;
                    }
                }
            }
            finally
            {
                TryDropTempTable(connection, transaction, tempTableName);

                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }

        private static void UpdateWithChangeTracker<TEntity>(DbContext context, List<TEntity> rows)
            where TEntity : class
        {
            var set = context.Set<TEntity>();
            var autoDetectChangesEnabled = context.ChangeTracker.AutoDetectChangesEnabled;
            context.ChangeTracker.AutoDetectChangesEnabled = false;

            try
            {
                foreach (var row in rows)
                {
                    var entry = context.Entry(row);
                    if (entry.State == EntityState.Detached)
                    {
                        set.Attach(row);
                    }

                    context.Entry(row).State = EntityState.Modified;
                }

                context.SaveChanges();
            }
            finally
            {
                context.ChangeTracker.AutoDetectChangesEnabled = autoDetectChangesEnabled;
            }
        }

        public static List<TEntity> WhereBulkContains<TEntity, TContains>(
            this IQueryable<TEntity> source,
            DbContext context,
            IEnumerable<TContains> containsItems,
            Expression<Func<TEntity, object>> entityKeyExpression,
            Expression<Func<TContains, object>> containsKeyExpression,
            Action<BulkContainsOptions> optionsAction = null)
            where TEntity : class
        {
            var selectMaps = GetSelectablePropertyMaps(typeof(TEntity)).Where(map => map.Property.CanWrite).ToList();
            var projector = CreateEntityProjector<TEntity>(selectMaps);

            return WhereBulkContainsCore(
                source,
                context,
                containsItems,
                entityKeyExpression,
                containsKeyExpression,
                selectMaps,
                optionsAction,
                (connection, transaction, sql, parameters, timeout) => ExecuteBulkContainsProjectionQuery(
                    connection,
                    transaction,
                    sql,
                    parameters,
                    timeout,
                    selectMaps,
                    projector));
        }

        /// <summary>
        /// 使用暫存表批次比對資料，並只從資料庫取回投影所需的欄位。
        /// </summary>
        /// <typeparam name="TEntity">資料表實體型別。</typeparam>
        /// <typeparam name="TContains">批次比對資料型別。</typeparam>
        /// <typeparam name="TResult">查詢結果型別。</typeparam>
        /// <param name="source">要套用批次比對的 Entity Framework 查詢。</param>
        /// <param name="context">查詢使用的資料庫內容。</param>
        /// <param name="containsItems">要寫入暫存表的批次比對資料。</param>
        /// <param name="entityKeyExpression">實體的比對欄位。</param>
        /// <param name="containsKeyExpression">批次資料的比對欄位。</param>
        /// <param name="selectExpression">指定要取回的實體欄位及結果投影。</param>
        /// <param name="optionsAction">批次查詢選項。</param>
        /// <returns>只包含指定投影的查詢結果。</returns>
        /// <remarks>
        /// SQL 只取回投影中直接使用的已對應簡單型別欄位；投影內的運算會在欄位讀回後由 .NET 執行。
        /// </remarks>
        public static List<TResult> WhereBulkContains<TEntity, TContains, TResult>(
            this IQueryable<TEntity> source,
            DbContext context,
            IEnumerable<TContains> containsItems,
            Expression<Func<TEntity, object>> entityKeyExpression,
            Expression<Func<TContains, object>> containsKeyExpression,
            Expression<Func<TEntity, TResult>> selectExpression,
            Action<BulkContainsOptions> optionsAction = null)
            where TEntity : class
        {
            if (selectExpression == null)
            {
                throw new ArgumentNullException(nameof(selectExpression));
            }

            List<PropertyMap> selectMaps;
            var projector = CreateBulkContainsProjector(selectExpression, out selectMaps);

            return WhereBulkContainsCore(
                source,
                context,
                containsItems,
                entityKeyExpression,
                containsKeyExpression,
                selectMaps,
                optionsAction,
                (connection, transaction, sql, parameters, timeout) => ExecuteBulkContainsProjectionQuery(
                    connection,
                    transaction,
                    sql,
                    parameters,
                    timeout,
                    selectMaps,
                    projector));
        }

        private static List<TResult> WhereBulkContainsCore<TEntity, TContains, TResult>(
            IQueryable<TEntity> source,
            DbContext context,
            IEnumerable<TContains> containsItems,
            Expression<Func<TEntity, object>> entityKeyExpression,
            Expression<Func<TContains, object>> containsKeyExpression,
            List<PropertyMap> selectMaps,
            Action<BulkContainsOptions> optionsAction,
            Func<SqlConnection, SqlTransaction, string, SqlParameter[], int, List<TResult>> queryExecutor)
            where TEntity : class
        {
            if (source == null)
            {
                throw new ArgumentNullException(nameof(source));
            }

            if (context == null)
            {
                throw new ArgumentNullException(nameof(context));
            }

            if (entityKeyExpression == null)
            {
                throw new ArgumentNullException(nameof(entityKeyExpression));
            }

            if (containsKeyExpression == null)
            {
                throw new ArgumentNullException(nameof(containsKeyExpression));
            }

            var rows = (containsItems ?? Enumerable.Empty<TContains>()).ToList();
            if (rows.Count == 0)
            {
                return new List<TResult>();
            }

            var options = new BulkContainsOptions();
            optionsAction?.Invoke(options);

            var maps = CreateBulkContainsKeyMaps(entityKeyExpression, containsKeyExpression);
            var table = CreateBulkContainsTable(rows, maps);
            if (table.Rows.Count == 0)
            {
                return new List<TResult>();
            }

            var tempTableName = "#BulkContains_" + Guid.NewGuid().ToString("N");
            string sql;
            SqlParameter[] parameters;
            // 開啟連線前先轉成 SQL，無法轉換的查詢可以立即發現。
            using (var sourceCommand = source.CreateDbCommand())
            {
                sql = CreateBulkContainsQuerySql(sourceCommand.CommandText, tempTableName, maps, selectMaps);
                parameters = TakeSqlParameters(sourceCommand);
            }

            var connection = (SqlConnection)context.Database.GetDbConnection();
            var shouldClose = connection.State == ConnectionState.Closed;
            var transaction = context.Database.CurrentTransaction?.GetDbTransaction() as SqlTransaction;

            if (shouldClose)
            {
                connection.Open();
            }

            try
            {
                using (var command = new SqlCommand(CreateBulkContainsTempTableSql(tempTableName, maps), connection, transaction))
                {
                    command.ExecuteNonQuery();
                }

                using (var bulkCopy = new SqlBulkCopy(connection, SqlBulkCopyOptions.Default, transaction))
                {
                    bulkCopy.DestinationTableName = tempTableName;
                    bulkCopy.BatchSize = options.BatchSize;
                    bulkCopy.BulkCopyTimeout = context.Database.GetCommandTimeout() ?? options.TimeoutSeconds;

                    foreach (var map in maps)
                    {
                        bulkCopy.ColumnMappings.Add(map.TempColumnName, map.TempColumnName);
                    }

                    bulkCopy.WriteToServer(table);
                }

                return queryExecutor(
                    connection,
                    transaction,
                    sql,
                    parameters,
                    context.Database.GetCommandTimeout() ?? options.TimeoutSeconds);
            }
            finally
            {
                TryDropTempTable(connection, transaction, tempTableName);

                if (shouldClose)
                {
                    connection.Close();
                }
            }
        }

        private static List<TResult> ExecuteBulkContainsProjectionQuery<TResult>(
            SqlConnection connection,
            SqlTransaction transaction,
            string sql,
            SqlParameter[] parameters,
            int timeout,
            List<PropertyMap> selectMaps,
            Func<object[], TResult> projector)
        {
            var results = new List<TResult>();

            using (var command = new SqlCommand(sql, connection, transaction))
            {
                command.CommandTimeout = timeout;
                if (parameters.Length > 0)
                {
                    command.Parameters.AddRange(parameters);
                }

                using (var reader = command.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        var values = new object[selectMaps.Count];
                        for (var index = 0; index < selectMaps.Count; index++)
                        {
                            var property = selectMaps[index].Property;
                            values[index] = ConvertBulkContainsValue(reader.IsDBNull(index) ? null : reader.GetValue(index), property.PropertyType);
                            if (values[index] == null && property.PropertyType.IsValueType && Nullable.GetUnderlyingType(property.PropertyType) == null)
                            {
                                throw new InvalidOperationException($"{property.DeclaringType.Name}.{property.Name} 不允許空值，但資料庫中的資料是 NULL。");
                            }
                        }

                        results.Add(projector(values));
                    }
                }
            }

            return results;
        }

        private static DataTable CreateDataTable<TEntity>(IEnumerable<TEntity> rows, List<PropertyMap> maps)
            where TEntity : class
        {
            var table = new DataTable();

            foreach (var map in maps)
            {
                var propertyType = Nullable.GetUnderlyingType(map.Property.PropertyType) ?? map.Property.PropertyType;
                table.Columns.Add(map.Property.Name, propertyType);
            }

            foreach (var row in rows)
            {
                var values = maps
                    .Select(map => map.Property.GetValue(row) ?? DBNull.Value)
                    .ToArray();
                table.Rows.Add(values);
            }

            return table;
        }

        private static DataTable CreateOrderedDataTable<TEntity>(IEnumerable<TEntity> rows, List<PropertyMap> maps)
            where TEntity : class
        {
            var table = new DataTable();
            table.Columns.Add(BulkOrderColumnName, typeof(int));

            foreach (var map in maps)
            {
                var propertyType = Nullable.GetUnderlyingType(map.Property.PropertyType) ?? map.Property.PropertyType;
                table.Columns.Add(map.Property.Name, propertyType);
            }

            var rowIndex = 0;
            foreach (var row in rows)
            {
                var values = new object[maps.Count + 1];
                values[0] = rowIndex++;

                for (var index = 0; index < maps.Count; index++)
                {
                    values[index + 1] = maps[index].Property.GetValue(row) ?? DBNull.Value;
                }

                table.Rows.Add(values);
            }

            return table;
        }

        private static DataTable CreateSingleColumnDataTable<TValue>(IEnumerable<TValue> rows, string columnName)
        {
            var table = new DataTable();
            table.Columns.Add(columnName, GetDataColumnType(typeof(TValue)));

            foreach (var row in rows)
            {
                table.Rows.Add(row == null ? DBNull.Value : (object)row);
            }

            return table;
        }

        private static DataTable CreateBulkContainsTable<TContains>(
            IEnumerable<TContains> rows,
            List<BulkContainsKeyMap<TContains>> maps)
        {
            var table = new DataTable();
            foreach (var map in maps)
            {
                table.Columns.Add(map.TempColumnName, map.DataColumnType);
            }

            var signatures = new HashSet<string>();
            foreach (var row in rows)
            {
                var values = maps.Select(map => map.ValueAccessor(row)).ToArray();
                var signature = string.Join(
                    "\u001f",
                    values.Select(value => value == null ? "\u0000" : Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)));

                if (!signatures.Add(signature))
                {
                    continue;
                }

                table.Rows.Add(values.Select(value => value ?? DBNull.Value).ToArray());
            }

            return table;
        }

        private static List<BulkContainsKeyMap<TContains>> CreateBulkContainsKeyMaps<TEntity, TContains>(
            Expression<Func<TEntity, object>> entityKeyExpression,
            Expression<Func<TContains, object>> containsKeyExpression)
        {
            var entityExpressions = GetKeyExpressions(entityKeyExpression.Body);
            var containsExpressions = GetKeyExpressions(containsKeyExpression.Body);

            if (entityExpressions.Count != containsExpressions.Count)
            {
                throw new ArgumentException("Entity key and contains key must have the same number of fields.");
            }

            var maps = new List<BulkContainsKeyMap<TContains>>();
            for (var index = 0; index < entityExpressions.Count; index++)
            {
                var entityMember = GetMemberExpression(entityExpressions[index]);
                var entityProperty = entityMember.Member as PropertyInfo;
                if (entityProperty == null)
                {
                    throw new ArgumentException("Entity key fields must be public properties.");
                }

                var containsExpression = containsExpressions[index];
                var accessor = Expression.Lambda<Func<TContains, object>>(
                    Expression.Convert(containsExpression, typeof(object)),
                    containsKeyExpression.Parameters[0]).Compile();
                var keyType = Nullable.GetUnderlyingType(containsExpression.Type) ?? containsExpression.Type;

                maps.Add(new BulkContainsKeyMap<TContains>
                {
                    EntityColumnName = entityProperty.GetCustomAttribute<ColumnAttribute>()?.Name ?? entityProperty.Name,
                    TempColumnName = "Key" + index,
                    SqlColumnType = GetSqlColumnType(keyType),
                    DataColumnType = GetDataColumnType(keyType),
                    ValueAccessor = accessor
                });
            }

            return maps;
        }

        private static Func<object[], TResult> CreateBulkContainsProjector<TEntity, TResult>(
            Expression<Func<TEntity, TResult>> selectExpression,
            out List<PropertyMap> selectMaps)
        {
            var valuesParameter = Expression.Parameter(typeof(object[]), "values");
            var visitor = new BulkContainsProjectionVisitor<TEntity>(
                selectExpression.Parameters[0],
                valuesParameter,
                GetSelectablePropertyMaps(typeof(TEntity)));
            var projectionBody = visitor.Visit(selectExpression.Body);

            selectMaps = visitor.SelectMaps;
            return Expression.Lambda<Func<object[], TResult>>(projectionBody, valuesParameter).Compile();
        }

        /// <summary>建立把查詢結果各欄位填入實體的方法，欄位順序與 selectMaps 相同。</summary>
        private static Func<object[], TEntity> CreateEntityProjector<TEntity>(List<PropertyMap> selectMaps)
        {
            var valuesParameter = Expression.Parameter(typeof(object[]), "values");
            var bindings = selectMaps.Select((map, index) => Expression.Bind(
                map.Property,
                Expression.Convert(Expression.ArrayIndex(valuesParameter, Expression.Constant(index)), map.Property.PropertyType)));

            return Expression.Lambda<Func<object[], TEntity>>(
                Expression.MemberInit(Expression.New(typeof(TEntity)), bindings), valuesParameter).Compile();
        }

        internal static object ConvertBulkContainsValue(object value, Type targetType)
        {
            if (value == null || value == DBNull.Value)
            {
                return null;
            }

            var actualType = Nullable.GetUnderlyingType(targetType) ?? targetType;
            if (actualType.IsInstanceOfType(value))
            {
                return value;
            }

            if (actualType.IsEnum)
            {
                return value is string
                    ? Enum.Parse(actualType, (string)value)
                    : Enum.ToObject(actualType, value);
            }

            if (actualType == typeof(Guid))
            {
                return new Guid(Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture));
            }

            // SQL Server 的 date 欄位讀回來是 DateTime。
            if (actualType == typeof(DateOnly) && value is DateTime dateTime)
            {
                return DateOnly.FromDateTime(dateTime);
            }

            if (actualType == typeof(DateTimeOffset))
            {
                return DateTimeOffset.Parse(
                    Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture),
                    System.Globalization.CultureInfo.InvariantCulture);
            }

            return Convert.ChangeType(value, actualType, System.Globalization.CultureInfo.InvariantCulture);
        }

        private static List<Expression> GetKeyExpressions(Expression expression)
        {
            expression = RemoveConvert(expression);

            var newExpression = expression as NewExpression;
            if (newExpression != null)
            {
                return newExpression.Arguments.Select(RemoveConvert).ToList();
            }

            var memberInit = expression as MemberInitExpression;
            if (memberInit != null)
            {
                return memberInit.Bindings
                    .OfType<MemberAssignment>()
                    .Select(binding => RemoveConvert(binding.Expression))
                    .ToList();
            }

            return new List<Expression> { expression };
        }

        private static MemberExpression GetMemberExpression(Expression expression)
        {
            var memberExpression = RemoveConvert(expression) as MemberExpression;
            if (memberExpression == null)
            {
                throw new ArgumentException("Key expressions must be simple member access expressions.");
            }

            return memberExpression;
        }

        private static string GetColumnName<TEntity, TValue>(Expression<Func<TEntity, TValue>> columnExpression)
        {
            var memberExpression = GetMemberExpression(columnExpression.Body);
            var property = memberExpression.Member as PropertyInfo;
            if (property == null)
            {
                throw new ArgumentException("Column expression must point to a public property.", nameof(columnExpression));
            }

            if (property.GetCustomAttribute<NotMappedAttribute>() != null)
            {
                throw new ArgumentException("Column expression cannot point to a NotMapped property.", nameof(columnExpression));
            }

            return property.GetCustomAttribute<ColumnAttribute>()?.Name ?? property.Name;
        }

        private static Expression RemoveConvert(Expression expression)
        {
            while (expression.NodeType == ExpressionType.Convert || expression.NodeType == ExpressionType.ConvertChecked)
            {
                expression = ((UnaryExpression)expression).Operand;
            }

            return expression;
        }

        private static string CreateBulkUpdateTempTableSql(string tempTableName, IEnumerable<PropertyMap> maps)
        {
            var columns = maps
                .Select(map => $"{QuoteIdentifier(map.Property.Name)} {GetSqlColumnType(map.Property.PropertyType)} null");

            return $"create table {QuoteIdentifier(tempTableName)} ({string.Join(", ", columns)})";
        }

        private static string CreateBulkInsertTempTableSql(string tempTableName, IEnumerable<PropertyMap> maps)
        {
            var columns = new[] { $"{QuoteIdentifier(BulkOrderColumnName)} int not null" }
                .Concat(maps.Select(map => $"{QuoteIdentifier(map.Property.Name)} {GetSqlColumnType(map.Property.PropertyType)} null"));

            return $"create table {QuoteIdentifier(tempTableName)} ({string.Join(", ", columns)})";
        }

        private static string CreateBulkInsertOutputSql(
            Type entityType,
            string tempTableName,
            IEnumerable<PropertyMap> maps,
            PropertyMap identityMap)
        {
            var insertMaps = maps.ToList();
            var sourceColumns = new[] { QuoteIdentifier(BulkOrderColumnName) }
                .Concat(insertMaps.Select(map => QuoteIdentifier(map.Property.Name)));
            var targetColumns = insertMaps.Select(map => QuoteIdentifier(map.ColumnName));
            var sourceValues = insertMaps.Select(map => $"[Source].{QuoteIdentifier(map.Property.Name)}");
            var identityColumnName = QuoteIdentifier(identityMap.ColumnName);

            return $@"
declare @Output table (
    {QuoteIdentifier(BulkOrderColumnName)} int not null,
    {identityColumnName} {GetSqlColumnType(identityMap.Property.PropertyType)} not null
);

merge into {GetTableName(entityType)} as [Target]
using (
    select {string.Join(", ", sourceColumns)}
    from {QuoteIdentifier(tempTableName)}
) as [Source]
on 1 = 0
when not matched then
    insert ({string.Join(", ", targetColumns)})
    values ({string.Join(", ", sourceValues)})
output [Source].{QuoteIdentifier(BulkOrderColumnName)}, inserted.{identityColumnName}
into @Output;

select {QuoteIdentifier(BulkOrderColumnName)}, {identityColumnName}
from @Output
order by {QuoteIdentifier(BulkOrderColumnName)}";
        }

        private static string CreateBulkUpdateSql(
            Type entityType,
            string tempTableName,
            IEnumerable<PropertyMap> keyMaps,
            IEnumerable<PropertyMap> updateMaps)
        {
            var assignments = updateMaps.Select(map =>
                $"[Target].{QuoteIdentifier(map.ColumnName)} = [Source].{QuoteIdentifier(map.Property.Name)}");
            var joinConditions = keyMaps.Select(map =>
                $"[Target].{QuoteIdentifier(map.ColumnName)} = [Source].{QuoteIdentifier(map.Property.Name)}");

            return $@"
update [Target]
set {string.Join(", ", assignments)}
from {GetTableName(entityType)} as [Target]
inner join {QuoteIdentifier(tempTableName)} as [Source]
    on {string.Join(" and ", joinConditions)}";
        }

        private static string CreateBulkContainsTempTableSql<TContains>(
            string tempTableName,
            IEnumerable<BulkContainsKeyMap<TContains>> maps)
        {
            var columns = maps
                .Select(map => $"{QuoteIdentifier(map.TempColumnName)} {map.SqlColumnType} null");

            return $"create table {QuoteIdentifier(tempTableName)} ({string.Join(", ", columns)})";
        }

        private static string CreateBulkContainsQuerySql<TContains>(
            string sourceSql,
            string tempTableName,
            IEnumerable<BulkContainsKeyMap<TContains>> maps,
            IEnumerable<PropertyMap> selectMaps)
        {
            var selectColumns = selectMaps
                .Select(map => $"[BulkSource].{QuoteIdentifier(map.ColumnName)} as {QuoteIdentifier(map.Property.Name)}")
                .DefaultIfEmpty("cast(1 as bit) as [__BulkProjection]");
            var joinConditions = maps.Select(map =>
                $"(([BulkSource].{QuoteIdentifier(map.EntityColumnName)} = [BulkKeys].{QuoteIdentifier(map.TempColumnName)}) or ([BulkSource].{QuoteIdentifier(map.EntityColumnName)} is null and [BulkKeys].{QuoteIdentifier(map.TempColumnName)} is null))");

            return $@"
select {string.Join(", ", selectColumns)}
from (
{sourceSql}
) as [BulkSource]
inner join {QuoteIdentifier(tempTableName)} as [BulkKeys]
    on {string.Join(" and ", joinConditions)}";
        }

        /// <summary>取出查詢的參數。參數一次只能屬於一個指令，因此先從原指令移除。</summary>
        private static SqlParameter[] TakeSqlParameters(DbCommand sourceCommand)
        {
            var parameters = sourceCommand.Parameters.Cast<SqlParameter>().ToArray();
            sourceCommand.Parameters.Clear();
            return parameters;
        }

        private static string CreateDropTempTableSql(string tempTableName)
        {
            return $"if object_id('tempdb..{tempTableName}') is not null drop table {QuoteIdentifier(tempTableName)}";
        }

        private static void TryDropTempTable(SqlConnection connection, SqlTransaction transaction, string tempTableName)
        {
            try
            {
                if (connection == null || connection.State != ConnectionState.Open)
                {
                    return;
                }

                using (var command = new SqlCommand(CreateDropTempTableSql(tempTableName), connection, transaction))
                {
                    command.ExecuteNonQuery();
                }
            }
            catch (SqlException)
            {
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }

        private static string CreateDeleteTempTableSql<TValue>(string tempTableName, string valueColumnName)
        {
            return $"create table {QuoteIdentifier(tempTableName)} ({QuoteIdentifier(valueColumnName)} {GetSqlColumnType(typeof(TValue))} null)";
        }

        private static string CreateDeleteByColumnValuesSql(
            string tableName,
            string columnName,
            string tempTableName,
            string valueColumnName)
        {
            var sourceColumnName = QuoteIdentifier(valueColumnName);

            return $@"
delete [Target]
from {tableName} as [Target]
where exists (
    select 1
    from {QuoteIdentifier(tempTableName)} as [Source]
    where ([Target].{columnName} = [Source].{sourceColumnName})
        or ([Target].{columnName} is null and [Source].{sourceColumnName} is null)
)";
        }

        private static string CreateDeleteWhereSql(
            Type entityType,
            string sourceSql,
            IEnumerable<PropertyMap> keyMaps)
        {
            var joinConditions = keyMaps.Select(map =>
                $"[Target].{QuoteIdentifier(map.ColumnName)} = [BulkSource].{QuoteIdentifier(map.ColumnName)}");

            return $@"
delete [Target]
from {GetTableName(entityType)} as [Target]
where exists (
    select 1
    from (
{sourceSql}
    ) as [BulkSource]
    where {string.Join(" and ", joinConditions)}
)";
        }

        private static string QuoteIdentifier(string identifier)
        {
            return "[" + identifier.Replace("]", "]]") + "]";
        }

        private static void SetPropertyValue(PropertyInfo property, object row, object value)
        {
            if (value == null || value == DBNull.Value)
            {
                property.SetValue(row, null);
                return;
            }

            var propertyType = Nullable.GetUnderlyingType(property.PropertyType) ?? property.PropertyType;
            property.SetValue(row, Convert.ChangeType(value, propertyType));
        }

        private static Type GetDataColumnType(Type type)
        {
            var actualType = Nullable.GetUnderlyingType(type) ?? type;
            return actualType.IsEnum ? Enum.GetUnderlyingType(actualType) : actualType;
        }

        internal static string GetSqlColumnType(Type type)
        {
            var actualType = GetDataColumnType(type);

            if (actualType == typeof(string))
            {
                return "nvarchar(4000)";
            }

            if (actualType == typeof(int))
            {
                return "int";
            }

            if (actualType == typeof(long))
            {
                return "bigint";
            }

            if (actualType == typeof(short))
            {
                return "smallint";
            }

            if (actualType == typeof(byte))
            {
                return "tinyint";
            }

            if (actualType == typeof(bool))
            {
                return "bit";
            }

            if (actualType == typeof(DateTime))
            {
                return "datetime2";
            }

            if (actualType == typeof(DateOnly))
            {
                return "date";
            }

            if (actualType == typeof(DateTimeOffset))
            {
                return "datetimeoffset";
            }

            if (actualType == typeof(Guid))
            {
                return "uniqueidentifier";
            }

            if (actualType == typeof(decimal))
            {
                return "decimal(38, 10)";
            }

            if (actualType == typeof(double))
            {
                return "float";
            }

            if (actualType == typeof(float))
            {
                return "real";
            }

            if (actualType == typeof(byte[]))
            {
                return "varbinary(max)";
            }

            return "nvarchar(4000)";
        }

        private static List<PropertyMap> GetInsertPropertyMaps(Type entityType)
        {
            return entityType
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(property => property.CanRead)
                .Where(property => property.GetCustomAttribute<NotMappedAttribute>() == null)
                .Where(property => !IsIdentityColumn(property))
                .Where(property => IsSimpleType(property.PropertyType))
                .Select(property => new PropertyMap
                {
                    Property = property,
                    ColumnName = property.GetCustomAttribute<ColumnAttribute>()?.Name ?? property.Name
                })
                .ToList();
        }

        private static PropertyMap GetIdentityPropertyMap(Type entityType)
        {
            var property = entityType
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(candidate =>
                    candidate.CanWrite
                    && candidate.GetCustomAttribute<NotMappedAttribute>() == null
                    && IsIdentityColumn(candidate)
                    && IsSimpleType(candidate.PropertyType));

            if (property == null)
            {
                return null;
            }

            return new PropertyMap
            {
                Property = property,
                ColumnName = property.GetCustomAttribute<ColumnAttribute>()?.Name ?? property.Name
            };
        }

        private static List<PropertyMap> GetKeyPropertyMaps(Type entityType)
        {
            var maps = entityType
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(property => property.CanRead)
                .Where(property => property.GetCustomAttribute<NotMappedAttribute>() == null)
                .Where(property => property.GetCustomAttribute<KeyAttribute>() != null)
                .Select(property => new PropertyMap
                {
                    Property = property,
                    ColumnName = property.GetCustomAttribute<ColumnAttribute>()?.Name ?? property.Name
                })
                .ToList();

            if (maps.Count > 0)
            {
                return maps;
            }

            var fallbackKey = entityType
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .FirstOrDefault(property => string.Equals(property.Name, "Id", StringComparison.OrdinalIgnoreCase))
                ?? entityType
                    .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                    .FirstOrDefault(property => string.Equals(property.Name, entityType.Name + "Id", StringComparison.OrdinalIgnoreCase));

            if (fallbackKey == null)
            {
                throw new InvalidOperationException($"BulkUpdate could not find a key property for {entityType.Name}.");
            }

            return new List<PropertyMap>
            {
                new PropertyMap
                {
                    Property = fallbackKey,
                    ColumnName = fallbackKey.GetCustomAttribute<ColumnAttribute>()?.Name ?? fallbackKey.Name
                }
            };
        }

        private static List<PropertyMap> GetUpdatePropertyMaps(Type entityType, IEnumerable<PropertyMap> keyMaps)
        {
            var keyProperties = new HashSet<string>(keyMaps.Select(map => map.Property.Name), StringComparer.OrdinalIgnoreCase);

            return entityType
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(property => property.CanRead)
                .Where(property => property.GetCustomAttribute<NotMappedAttribute>() == null)
                .Where(property => !keyProperties.Contains(property.Name))
                .Where(property => !IsDatabaseGeneratedColumn(property))
                .Where(property => IsSimpleType(property.PropertyType))
                .Select(property => new PropertyMap
                {
                    Property = property,
                    ColumnName = property.GetCustomAttribute<ColumnAttribute>()?.Name ?? property.Name
                })
                .ToList();
        }

        private static List<PropertyMap> GetSelectablePropertyMaps(Type entityType)
        {
            return entityType
                .GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Where(property => property.CanRead)
                .Where(property => property.GetCustomAttribute<NotMappedAttribute>() == null)
                .Where(property => IsSimpleType(property.PropertyType))
                .Select(property => new PropertyMap
                {
                    Property = property,
                    ColumnName = property.GetCustomAttribute<ColumnAttribute>()?.Name ?? property.Name
                })
                .ToList();
        }

        private static bool IsIdentityColumn(PropertyInfo property)
        {
            var databaseGenerated = property.GetCustomAttribute<DatabaseGeneratedAttribute>();
            return databaseGenerated?.DatabaseGeneratedOption == DatabaseGeneratedOption.Identity;
        }

        private static bool IsDatabaseGeneratedColumn(PropertyInfo property)
        {
            var databaseGenerated = property.GetCustomAttribute<DatabaseGeneratedAttribute>();
            return databaseGenerated?.DatabaseGeneratedOption == DatabaseGeneratedOption.Identity
                || databaseGenerated?.DatabaseGeneratedOption == DatabaseGeneratedOption.Computed;
        }

        /// <summary>批次方法是否支援此欄位型別。不支援的欄位會被略過，不會讀取也不會寫入。</summary>
        internal static bool IsSimpleType(Type type)
        {
            var actualType = Nullable.GetUnderlyingType(type) ?? type;
            return actualType.IsPrimitive
                || actualType.IsEnum
                || actualType == typeof(string)
                || actualType == typeof(decimal)
                || actualType == typeof(DateTime)
                || actualType == typeof(DateOnly)
                || actualType == typeof(Guid)
                || actualType == typeof(byte[]);
        }

        private static string GetTableName(Type entityType)
        {
            var table = entityType.GetCustomAttribute<TableAttribute>();
            var schema = string.IsNullOrWhiteSpace(table?.Schema) ? "dbo" : table.Schema;
            var name = string.IsNullOrWhiteSpace(table?.Name) ? entityType.Name : table.Name;
            return $"[{schema}].[{name}]";
        }

        private sealed class PropertyMap
        {
            public PropertyInfo Property { get; set; }

            public string ColumnName { get; set; }
        }

        private sealed class BulkContainsProjectionVisitor<TEntity> : ExpressionVisitor
        {
            private readonly ParameterExpression _entityParameter;
            private readonly ParameterExpression _valuesParameter;
            private readonly List<PropertyMap> _availableMaps;
            private readonly List<PropertyMap> _selectMaps = new List<PropertyMap>();

            public BulkContainsProjectionVisitor(
                ParameterExpression entityParameter,
                ParameterExpression valuesParameter,
                List<PropertyMap> availableMaps)
            {
                _entityParameter = entityParameter;
                _valuesParameter = valuesParameter;
                _availableMaps = availableMaps;
            }

            public List<PropertyMap> SelectMaps => _selectMaps;

            protected override Expression VisitMember(MemberExpression node)
            {
                if (node.Expression != null && RemoveConvert(node.Expression) == _entityParameter)
                {
                    var property = node.Member as PropertyInfo;
                    if (property == null)
                    {
                        throw new ArgumentException("Select expression fields must be public properties.", "selectExpression");
                    }

                    var map = _availableMaps.FirstOrDefault(candidate => candidate.Property == property);
                    if (map == null)
                    {
                        throw new ArgumentException(
                            $"Select expression property '{property.Name}' must be a mapped simple property.",
                            "selectExpression");
                    }

                    var index = _selectMaps.FindIndex(candidate => candidate.Property == property);
                    if (index < 0)
                    {
                        index = _selectMaps.Count;
                        _selectMaps.Add(map);
                    }

                    return Expression.Convert(
                        Expression.ArrayIndex(_valuesParameter, Expression.Constant(index)),
                        node.Type);
                }

                return base.VisitMember(node);
            }

            protected override Expression VisitParameter(ParameterExpression node)
            {
                if (node == _entityParameter)
                {
                    throw new ArgumentException(
                        "Select expression must reference explicit mapped fields instead of the entire entity.",
                        "selectExpression");
                }

                return base.VisitParameter(node);
            }
        }

        private sealed class BulkContainsKeyMap<TContains>
        {
            public string EntityColumnName { get; set; }

            public string TempColumnName { get; set; }

            public string SqlColumnType { get; set; }

            public Type DataColumnType { get; set; }

            public Func<TContains, object> ValueAccessor { get; set; }
        }
    }

    public sealed class BulkOperationOptions
    {
        public bool AutoMapOutputDirection { get; set; }

        public int BatchSize { get; set; } = 5000;

        public int TimeoutSeconds { get; set; } = 600;
    }

    public sealed class BulkContainsOptions
    {
        public int BatchSize { get; set; } = 5000;

        public int TimeoutSeconds { get; set; } = 600;
    }
}
