using System.Data;
using System.Data.Common;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;

namespace EnjoyEveryday.Infrastructure.Data;

/// <summary>
/// Lightweight DbConnection / DbCommand wrapper that logs PostgreSQL queries exceeding the configured threshold.
/// </summary>
internal sealed class SlowQueryLoggingDbConnection : DbConnection
{
    private readonly DbConnection _inner;
    private readonly ILogger _logger;
    private readonly long _thresholdMs;

    public SlowQueryLoggingDbConnection(DbConnection inner, ILogger logger, long thresholdMs = 250)
    {
        _inner = inner ?? throw new ArgumentNullException(nameof(inner));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        _thresholdMs = thresholdMs;
    }

    [AllowNull]
    public override string ConnectionString
    {
        get => _inner.ConnectionString;
        set => _inner.ConnectionString = value;
    }

    public override string Database => _inner.Database;
    public override string DataSource => _inner.DataSource;
    public override string ServerVersion => _inner.ServerVersion;
    public override ConnectionState State => _inner.State;

    public override void ChangeDatabase(string databaseName) => _inner.ChangeDatabase(databaseName);
    public override void Close() => _inner.Close();
    public override Task CloseAsync() => _inner.CloseAsync();
    public override void Open() => _inner.Open();
    public override Task OpenAsync(CancellationToken cancellationToken) => _inner.OpenAsync(cancellationToken);

    protected override DbTransaction BeginDbTransaction(IsolationLevel isolationLevel) =>
        _inner.BeginTransaction(isolationLevel);

    protected override ValueTask<DbTransaction> BeginDbTransactionAsync(
        IsolationLevel isolationLevel, CancellationToken cancellationToken) =>
        _inner.BeginTransactionAsync(isolationLevel, cancellationToken);

    protected override DbCommand CreateDbCommand() =>
        new SlowQueryLoggingDbCommand(_inner.CreateCommand(), this, _logger, _thresholdMs);

    protected override void Dispose(bool disposing)
    {
        if (disposing) _inner.Dispose();
        base.Dispose(disposing);
    }

    public override ValueTask DisposeAsync() => _inner.DisposeAsync();
}

internal sealed class SlowQueryLoggingDbCommand : DbCommand
{
    private readonly DbCommand _inner;
    private DbConnection? _connection;
    private readonly ILogger _logger;
    private readonly long _thresholdMs;

    public SlowQueryLoggingDbCommand(DbCommand inner, DbConnection connection, ILogger logger, long thresholdMs)
    {
        _inner = inner;
        _connection = connection;
        _logger = logger;
        _thresholdMs = thresholdMs;
    }

    [AllowNull]
    public override string CommandText
    {
        get => _inner.CommandText;
        set => _inner.CommandText = value;
    }

    public override int CommandTimeout
    {
        get => _inner.CommandTimeout;
        set => _inner.CommandTimeout = value;
    }

    public override CommandType CommandType
    {
        get => _inner.CommandType;
        set => _inner.CommandType = value;
    }

    public override bool DesignTimeVisible
    {
        get => _inner.DesignTimeVisible;
        set => _inner.DesignTimeVisible = value;
    }

    public override UpdateRowSource UpdatedRowSource
    {
        get => _inner.UpdatedRowSource;
        set => _inner.UpdatedRowSource = value;
    }

    protected override DbConnection? DbConnection
    {
        get => _connection;
        set
        {
            _connection = value;
            _inner.Connection = value is SlowQueryLoggingDbConnection w ? null : value;
        }
    }

    protected override DbParameterCollection DbParameterCollection => _inner.Parameters;

    protected override DbTransaction? DbTransaction
    {
        get => _inner.Transaction;
        set => _inner.Transaction = value;
    }

    public override void Cancel() => _inner.Cancel();
    public override void Prepare() => _inner.Prepare();
    public override Task PrepareAsync(CancellationToken cancellationToken = default) => _inner.PrepareAsync(cancellationToken);
    protected override DbParameter CreateDbParameter() => _inner.CreateParameter();

    public override int ExecuteNonQuery()
    {
        var sw = Stopwatch.StartNew();
        try { return _inner.ExecuteNonQuery(); }
        finally { LogIfSlow(sw.ElapsedMilliseconds); }
    }

    public override async Task<int> ExecuteNonQueryAsync(CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        try { return await _inner.ExecuteNonQueryAsync(cancellationToken); }
        finally { LogIfSlow(sw.ElapsedMilliseconds); }
    }

    public override object? ExecuteScalar()
    {
        var sw = Stopwatch.StartNew();
        try { return _inner.ExecuteScalar(); }
        finally { LogIfSlow(sw.ElapsedMilliseconds); }
    }

    public override async Task<object?> ExecuteScalarAsync(CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        try { return await _inner.ExecuteScalarAsync(cancellationToken); }
        finally { LogIfSlow(sw.ElapsedMilliseconds); }
    }

    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior)
    {
        var sw = Stopwatch.StartNew();
        try { return _inner.ExecuteReader(behavior); }
        finally { LogIfSlow(sw.ElapsedMilliseconds); }
    }

    protected override async Task<DbDataReader> ExecuteDbDataReaderAsync(
        CommandBehavior behavior, CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        try { return await _inner.ExecuteReaderAsync(behavior, cancellationToken); }
        finally { LogIfSlow(sw.ElapsedMilliseconds); }
    }

    private void LogIfSlow(long elapsedMs)
    {
        if (elapsedMs < _thresholdMs) return;
        var sql = (_inner.CommandText ?? string.Empty).Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (sql.Length > 240) sql = sql[..240] + "...";
        _logger.LogWarning("Slow PostgreSQL query ({ElapsedMs}ms >= {ThresholdMs}ms): {CommandText}",
            elapsedMs, _thresholdMs, sql);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _inner.Dispose();
        base.Dispose(disposing);
    }

    public override ValueTask DisposeAsync() => _inner.DisposeAsync();
}
