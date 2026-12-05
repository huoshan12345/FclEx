namespace FclEx.Caching;

/// <summary>
/// Represents a named cache namespace backed by an <see cref="ISyncCacheBackend"/>,
/// exposing native synchronous operations in addition to asynchronous operations.
/// </summary>
public interface ISyncCache : ICache
{
    /// <inheritdoc cref="ICache.ExistsAsync(string, CancellationToken)" />
    bool Exists(string key);

    /// <inheritdoc cref="ICache.RemoveAsync(string, CancellationToken)" />
    bool Remove(string key);

    /// <inheritdoc cref="ICache.RemoveManyAsync(IEnumerable{string}, CancellationToken)" />
    long RemoveMany(IEnumerable<string> keys);

    /// <inheritdoc cref="ICache.ClearAsync(CancellationToken)" />
    void Clear();

    /// <inheritdoc cref="ICache.GetAsync(string, Type, CancellationToken)" />
    CacheValue<object?> Get(string key, Type valueType);

    /// <inheritdoc cref="ICache.SetAsync(string, object?, Type, CacheEntryOptions?, CancellationToken)" />
    void Set(string key, object? value, Type valueType, CacheEntryOptions? options = null);
}

/// <summary>
/// Represents a strongly typed named cache namespace backed by an <see cref="ISyncCacheBackend"/>,
/// exposing native synchronous operations in addition to asynchronous operations.
/// </summary>
/// <typeparam name="T">The cached value type.</typeparam>
public interface ISyncCache<T> : ICache<T>, ISyncCache
{
    /// <inheritdoc cref="ICache{T}.GetAsync(string, CancellationToken)" />
    CacheValue<T> Get(string key);

    /// <inheritdoc cref="ICache{T}.SetAsync(string, T, CacheEntryOptions?, CancellationToken)" />
    void Set(string key, T value, CacheEntryOptions? options = null);

    /// <inheritdoc cref="ICache{T}.TryAddAsync(string, T, CacheEntryOptions?, CancellationToken)" />
    bool TryAdd(string key, T value, CacheEntryOptions? options = null);

    /// <summary>
    /// Synchronously gets the cached value for <paramref name="key"/>, or invokes <paramref name="factory"/>
    /// once per key to compute and cache the value on a miss.
    /// </summary>
    /// <param name="key">The unprefixed cache key.</param>
    /// <param name="factory">The factory invoked on a cache miss. Receives the original unprefixed <paramref name="key"/>.</param>
    /// <param name="options">Optional per-entry options overriding cache defaults.</param>
    /// <returns>The cached or newly computed value.</returns>
    T GetOrCreate(string key, Func<string, T> factory, CacheEntryOptions? options = null);

    /// <inheritdoc cref="ICache{T}.GetManyAsync(IEnumerable{string}, CancellationToken)" />
    IReadOnlyDictionary<string, CacheValue<T>> GetMany(IEnumerable<string> keys);

    /// <inheritdoc cref="ICache{T}.SetManyAsync(IEnumerable{KeyValuePair{string, T}}, CacheEntryOptions?, CancellationToken)" />
    void SetMany(IEnumerable<KeyValuePair<string, T>> items, CacheEntryOptions? options = null);
}
