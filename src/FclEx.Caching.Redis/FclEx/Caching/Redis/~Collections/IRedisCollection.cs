namespace FclEx.Caching.Redis;

/// <summary>
/// Identifies the Redis data structure backing an <see cref="IRedisCollection"/>.
/// </summary>
public enum RedisCollectionType
{
    List = 0,
    Set = 1,
    SortedSet = 2,
    Hash = 3,
}

/// <summary>
/// Base contract for typed Redis collection wrappers exposing key metadata and common key-level operations.
/// </summary>
public interface IRedisCollection
{
    /// <summary>
    /// Gets the logical name of the collection.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the resolved Redis key storing this collection.
    /// </summary>
    string Key { get; }

    /// <summary>
    /// Gets the underlying Redis data structure type.
    /// </summary>
    RedisCollectionType CollectionType { get; }

    /// <summary>
    /// Checks whether the collection key exists in Redis (<c>EXISTS</c>).
    /// </summary>
    Task<bool> KeyExistsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Deletes the entire collection key from Redis (<c>DEL</c>).
    /// </summary>
    Task<bool> KeyDeleteAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Sets or clears the expiration on the collection key (<c>EXPIRE</c> / <c>PERSIST</c>).
    /// </summary>
    Task<bool> KeyExpireAsync(TimeSpan? expiration, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the remaining time-to-live of the collection key (<c>TTL</c>), or <see langword="null"/> if the key does not exist or has no expiration.
    /// </summary>
    Task<TimeSpan?> KeyTimeToLiveAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Marker interface for a strongly typed Redis collection storing elements of type <typeparamref name="T"/>.
/// </summary>
public interface IRedisCollection<T> : IRedisCollection;
