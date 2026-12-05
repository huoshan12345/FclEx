namespace FclEx.Caching.Redis;

/// <summary>
/// Provides managed access to a <see cref="StackExchange.Redis.IConnectionMultiplexer"/>,
/// its configured <see cref="IDatabase"/>, and master <see cref="IServer"/> instances.
/// </summary>
public interface IRedisConnectionProvider : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Gets the resolved <see cref="ConfigurationOptions"/> when the connection is managed by this provider,
    /// or <see langword="null"/> when an external <see cref="RedisOptions.ConnectionFactory"/> is used.
    /// </summary>
    ConfigurationOptions? ConfigurationOptions { get; }

    /// <summary>
    /// Gets the Redis-level key prefix applied to databases returned by <see cref="GetDatabaseAsync"/>, if configured.
    /// </summary>
    string? KeyPrefix { get; }

    /// <summary>
    /// Asynchronously obtains the underlying <see cref="IConnectionMultiplexer"/>, establishing the connection lazily on first use.
    /// </summary>
    Task<IConnectionMultiplexer> GetConnectionAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously obtains an <see cref="IDatabase"/> (with <see cref="KeyPrefix"/> applied if configured).
    /// </summary>
    Task<IDatabase> GetDatabaseAsync(int? database = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Asynchronously returns all connected primary (non-replica) <see cref="IServer"/> endpoints.
    /// </summary>
    Task<IReadOnlyList<IServer>> GetMasterServersAsync(CancellationToken cancellationToken = default);
}
