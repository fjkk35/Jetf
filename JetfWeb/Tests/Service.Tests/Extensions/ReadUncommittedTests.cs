using Service.Data;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Xunit;

namespace Service.Tests.Extensions
{
    /// <summary>不等待鎖定的查詢：隔離層級的設定與還原。以假連線記錄執行順序，不連線到資料庫。</summary>
    public sealed class ReadUncommittedTests
    {
        private const string Uncommitted = "SET TRANSACTION ISOLATION LEVEL READ UNCOMMITTED";
        private const string Committed = "SET TRANSACTION ISOLATION LEVEL READ COMMITTED";

        private readonly FakeConnection _connection = new FakeConnection();

        [Fact]
        public void 查詢後還原隔離層級並關閉連線()
        {
            Assert.Equal(5, EntityFrameworkReadUncommittedExtensions.RunReadUncommitted(_connection, () => Query(5)));

            Assert.Equal(new[] { "Open", Uncommitted, "Query", Committed, "Close" }, _connection.Steps);
        }

        [Fact]
        public void 查詢失敗仍還原並保留原本的例外()
        {
            var error = Assert.Throws<InvalidOperationException>(() => EntityFrameworkReadUncommittedExtensions.RunReadUncommitted<int>(_connection, () => throw new InvalidOperationException("逾時")));

            Assert.Equal("逾時", error.Message);
            Assert.Equal(new[] { "Open", Uncommitted, Committed, "Close" }, _connection.Steps);
        }

        [Fact]
        public void 原本已開啟的連線保持開啟()
        {
            _connection.Open();
            _connection.Steps.Clear();

            EntityFrameworkReadUncommittedExtensions.RunReadUncommitted(_connection, () => Query(1));

            Assert.Equal(new[] { Uncommitted, "Query", Committed }, _connection.Steps);
            Assert.Equal(ConnectionState.Open, _connection.State);
        }

        [Fact]
        public void 查詢期間中斷的連線不還原()
        {
            Assert.Throws<InvalidOperationException>(() => EntityFrameworkReadUncommittedExtensions.RunReadUncommitted<int>(_connection, () =>
            {
                _connection.Break();
                throw new InvalidOperationException("連線中斷");
            }));

            Assert.DoesNotContain(Committed, _connection.Steps);
        }

        private int Query(int value)
        {
            _connection.Steps.Add("Query");
            return value;
        }

        private sealed class FakeConnection : DbConnection
        {
            private ConnectionState _state = ConnectionState.Closed;

            public List<string> Steps { get; } = new List<string>();

            public override string ConnectionString { get; set; }

            public override string Database => "";

            public override string DataSource => "";

            public override string ServerVersion => "";

            public override ConnectionState State => _state;

            public void Break() => _state = ConnectionState.Broken;

            public override void Open()
            {
                Steps.Add("Open");
                _state = ConnectionState.Open;
            }

            public override void Close()
            {
                Steps.Add("Close");
                _state = ConnectionState.Closed;
            }

            public override void ChangeDatabase(string databaseName) => throw new NotSupportedException();

            protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) => throw new NotSupportedException();

            protected override DbCommand CreateDbCommand() => new FakeCommand(this);
        }

        private sealed class FakeCommand : DbCommand
        {
            private readonly FakeConnection _owner;

            public FakeCommand(FakeConnection owner) => _owner = owner;

            public override string CommandText { get; set; }

            public override int CommandTimeout { get; set; }

            public override CommandType CommandType { get; set; }

            public override bool DesignTimeVisible { get; set; }

            public override UpdateRowSource UpdatedRowSource { get; set; }

            protected override DbConnection DbConnection { get; set; }

            protected override DbParameterCollection DbParameterCollection => throw new NotSupportedException();

            protected override DbTransaction DbTransaction { get; set; }

            public override void Cancel() => throw new NotSupportedException();

            public override int ExecuteNonQuery()
            {
                _owner.Steps.Add(CommandText);
                return 0;
            }

            public override object ExecuteScalar() => throw new NotSupportedException();

            public override void Prepare() => throw new NotSupportedException();

            protected override DbParameter CreateDbParameter() => throw new NotSupportedException();

            protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) => throw new NotSupportedException();
        }
    }
}
