using System.Data;
using Dapper;
using EhsMobileApi.Interfaces;
using Npgsql;

namespace EhsMobileApi.Data;

public class DatabaseContext : IDatabaseContext, IDisposable
{
    private readonly string _connectionString;
    private readonly object _initLock = new();
    private NpgsqlConnection? _scopeConnection;
    private Task<NpgsqlConnection>? _scopeConnectionTask;

    public DatabaseContext(string connectionString)
    {
        _connectionString = connectionString ?? throw new ArgumentNullException(nameof(connectionString));
    }

    public IDbConnection GetConnection()
    {
        return new NpgsqlConnection(_connectionString);
    }

    private async Task<IDbConnection> GetOrCreateScopeConnectionAsync()
    {
        Task<NpgsqlConnection>? task;
        lock (_initLock)
        {
            if (_scopeConnection != null)
            {
                return _scopeConnection;
            }

            _scopeConnectionTask ??= OpenScopeConnectionAsync();
            task = _scopeConnectionTask;
        }

        var connection = await task;
        return connection;
    }

    private async Task<NpgsqlConnection> OpenScopeConnectionAsync()
    {
        var connection = new NpgsqlConnection(_connectionString);
        await connection.OpenAsync();
        lock (_initLock)
        {
            _scopeConnection = connection;
        }

        return connection;
    }

    public async Task<T?> QueryFirstOrDefaultAsync<T>(string sql, object? parameters = null)
    {
        var connection = await GetOrCreateScopeConnectionAsync();
        return await connection.QueryFirstOrDefaultAsync<T>(sql, parameters);
    }

    public async Task<IEnumerable<T>> QueryAsync<T>(string sql, object? parameters = null)
    {
        var connection = await GetOrCreateScopeConnectionAsync();
        return await connection.QueryAsync<T>(sql, parameters);
    }

    public async Task<int> ExecuteAsync(string sql, object? parameters = null)
    {
        var connection = await GetOrCreateScopeConnectionAsync();
        return await connection.ExecuteAsync(sql, parameters);
    }

    public async Task<T?> ExecuteScalarAsync<T>(string sql, object? parameters = null)
    {
        var connection = await GetOrCreateScopeConnectionAsync();
        return await connection.ExecuteScalarAsync<T>(sql, parameters);
    }

    public void Dispose()
    {
        lock (_initLock)
        {
            _scopeConnection?.Dispose();
            _scopeConnection = null;
            _scopeConnectionTask = null;
        }
    }
}

