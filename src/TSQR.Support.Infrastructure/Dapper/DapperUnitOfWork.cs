using Dapper;
using Npgsql;

namespace TSQR.Support.Infrastructure.Dapper;

public interface ISqlUnitOfWork : IUnitOfWork
{
    ISqlConnection Connection { get; }
}

public interface ISqlConnection : IDisposable
{
    Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null);
    Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null);
    Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null);
    Task<int> ExecuteAsync(string sql, object? parameters = null);
    T ExecuteScalar<T>(string sql, object? parameters = null);
    int Execute(string sql, object? parameters = null);
}

internal sealed class DapperConnection(NpgsqlConnection connection, NpgsqlTransaction? transaction) : ISqlConnection
{
    public Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null) =>
        SqlMapper.QueryAsync<T>(connection, sql, parameters, transaction);
    public async Task<T?> QuerySingleOrDefaultAsync<T>(string sql, object? parameters = null) =>
        await SqlMapper.QuerySingleOrDefaultAsync<T>(connection, sql, parameters, transaction);
    public Task<T> ExecuteScalarAsync<T>(string sql, object? parameters = null) =>
        SqlMapper.ExecuteScalarAsync<T>(connection, sql, parameters, transaction)!;
    public Task<int> ExecuteAsync(string sql, object? parameters = null) =>
        SqlMapper.ExecuteAsync(connection, sql, parameters, transaction);
    public T ExecuteScalar<T>(string sql, object? parameters = null) =>
        SqlMapper.ExecuteScalar<T>(connection, sql, parameters, transaction)!;
    public int Execute(string sql, object? parameters = null) =>
        SqlMapper.Execute(connection, sql, parameters, transaction);
    public void Dispose() { }
}

public sealed class DapperUnitOfWork(string connectionString) : ISqlUnitOfWork, IDisposable
{
    private readonly NpgsqlConnection _connection = new(connectionString);
    private NpgsqlTransaction? _transaction;
    private DapperConnection? _adapter;
    private bool _disposed;

    public ISqlConnection Connection
    {
        get
        {
            EnsureTransaction();
            return _adapter!;
        }
    }

    private void EnsureTransaction()
    {
        if (_transaction is not null) return;
        if (_connection.State != System.Data.ConnectionState.Open)
            _connection.Open();
        _transaction = _connection.BeginTransaction();
        _adapter = new DapperConnection(_connection, _transaction);
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        if (_transaction is null) EnsureTransaction();
        await _transaction!.CommitAsync(cancellationToken);
        _transaction.Dispose();
        _transaction = null;
        _adapter = new DapperConnection(_connection, null);
        return 0;
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            if (_transaction is not null)
            {
                try { _transaction.Rollback(); } catch { }
                _transaction.Dispose();
            }
            _connection.Dispose();
            _disposed = true;
        }
    }
}