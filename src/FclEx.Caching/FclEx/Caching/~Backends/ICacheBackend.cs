namespace FclEx.Caching;

/// <summary>
/// Low-level asynchronous storage contract implemented by concrete cache backends such as in-memory or Redis.
/// </summary>
public interface ICacheBackend
{
    /// <summary>
    /// Gets the unique name identifying this backend registration.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets a value indicating whether this backend stores entries outside the current process.
    /// </summary>
    bool IsDistributed { get; }

    /// <summary>
    /// Reads a strongly typed entry by its full storage key.
    /// </summary>
    Task<CacheValue<T>> GetAsync<T>(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes or overwrites a strongly typed entry.
    /// </summary>
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes a strongly typed entry only if the key does not already exist.
    /// </summary>
    /// <returns><see langword="true"/> if the entry was added; <see langword="false"/> if the key already existed.</returns>
    Task<bool> TryAddAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads an entry using a runtime <see cref="Type"/>.
    /// </summary>
    Task<CacheValue<object?>> GetAsync(string key, Type valueType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes or overwrites an entry using a runtime <see cref="Type"/>.
    /// </summary>
    Task SetAsync(string key, object? value, Type valueType, TimeSpan? expiration = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes an entry by its full storage key.
    /// </summary>
    /// <returns><see langword="true"/> if an existing entry was removed; otherwise, <see langword="false"/>.</returns>
    Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether an entry exists for the given full storage key.
    /// </summary>
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads multiple strongly typed entries in a single batch operation.
    /// </summary>
    Task<IReadOnlyDictionary<string, CacheValue<T>>> GetManyAsync<T>(IEnumerable<string> keys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes multiple strongly typed entries with a shared expiration.
    /// </summary>
    Task SetManyAsync<T>(IEnumerable<KeyValuePair<string, T>> items, TimeSpan? expiration = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes multiple entries by their full storage keys.
    /// </summary>
    /// <returns>The number of existing entries that were removed.</returns>
    Task<long> RemoveManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default);
}

/// <summary>
/// Optional capability interface for cache backends that support native, non-blocking synchronous operations
/// (such as in-memory caches).
/// </summary>
public interface ISyncCacheBackend : ICacheBackend
{
    /// <inheritdoc cref="ICacheBackend.GetAsync{T}(string, CancellationToken)" />
    CacheValue<T> Get<T>(string key);

    /// <inheritdoc cref="ICacheBackend.SetAsync{T}(string, T, TimeSpan?, CancellationToken)" />
    void Set<T>(string key, T value, TimeSpan? expiration = null);

    /// <inheritdoc cref="ICacheBackend.TryAddAsync{T}(string, T, TimeSpan?, CancellationToken)" />
    bool TryAdd<T>(string key, T value, TimeSpan? expiration = null);

    /// <inheritdoc cref="ICacheBackend.GetAsync(string, Type, CancellationToken)" />
    CacheValue<object?> Get(string key, Type valueType);

    /// <inheritdoc cref="ICacheBackend.SetAsync(string, object?, Type, TimeSpan?, CancellationToken)" />
    void Set(string key, object? value, Type valueType, TimeSpan? expiration = null);

    /// <inheritdoc cref="ICacheBackend.RemoveAsync(string, CancellationToken)" />
    bool Remove(string key);

    /// <inheritdoc cref="ICacheBackend.ExistsAsync(string, CancellationToken)" />
    bool Exists(string key);

    /// <inheritdoc cref="ICacheBackend.GetManyAsync{T}(IEnumerable{string}, CancellationToken)" />
    IReadOnlyDictionary<string, CacheValue<T>> GetMany<T>(IEnumerable<string> keys);

    /// <inheritdoc cref="ICacheBackend.SetManyAsync{T}(IEnumerable{KeyValuePair{string, T}}, TimeSpan?, CancellationToken)" />
    void SetMany<T>(IEnumerable<KeyValuePair<string, T>> items, TimeSpan? expiration = null);

    /// <inheritdoc cref="ICacheBackend.RemoveManyAsync(IEnumerable{string}, CancellationToken)" />
    long RemoveMany(IEnumerable<string> keys);
}

/// <summary>
/// Optional capability interface for cache backends that support removing all entries matching a key prefix.
/// </summary>
public interface IPrefixCacheBackend : ICacheBackend
{
    /// <summary>
    /// Removes all entries whose full storage key begins with <paramref name="prefix"/>.
    /// An empty prefix clears all entries managed by the backend.
    /// </summary>
    Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default);
}

/// <summary>
/// Optional capability interface for synchronous cache backends that support removing entries by key prefix.
/// </summary>
public interface ISyncPrefixCacheBackend : IPrefixCacheBackend, ISyncCacheBackend
{
    /// <inheritdoc cref="IPrefixCacheBackend.RemoveByPrefixAsync(string, CancellationToken)" />
    void RemoveByPrefix(string prefix);
}
