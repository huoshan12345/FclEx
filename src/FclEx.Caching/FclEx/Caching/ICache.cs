namespace FclEx.Caching;

/// <summary>
/// Represents a named, prefix-scoped asynchronous cache namespace.
/// </summary>
public interface ICache
{
    /// <summary>
    /// Gets the logical name of this cache.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the computed key prefix applied to every key in this cache.
    /// </summary>
    string Prefix { get; }

    /// <summary>
    /// Gets the name of the <see cref="ICacheBackend"/> backing this cache.
    /// </summary>
    string BackendName { get; }

    /// <summary>
    /// Gets the frozen options for this cache.
    /// </summary>
    IReadOnlyCacheOptions Options { get; }

    /// <summary>
    /// Checks whether an entry exists for <paramref name="key"/>.
    /// </summary>
    Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes the entry associated with <paramref name="key"/>.
    /// </summary>
    /// <returns><see langword="true"/> if an existing entry was removed; otherwise, <see langword="false"/>.</returns>
    Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes multiple entries by key.
    /// </summary>
    /// <returns>The number of existing entries that were removed.</returns>
    Task<long> RemoveManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Removes all entries belonging to this cache namespace.
    /// Requires the backing store to implement <see cref="IPrefixCacheBackend"/>.
    /// </summary>
    /// <exception cref="NotSupportedException">The underlying backend does not support prefix-based removal.</exception>
    Task ClearAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads an entry using a runtime <see cref="Type"/>.
    /// </summary>
    Task<CacheValue<object?>> GetAsync(string key, Type valueType, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes or overwrites an entry using a runtime <see cref="Type"/>.
    /// </summary>
    Task SetAsync(string key, object? value, Type valueType, CacheEntryOptions? options = null, CancellationToken cancellationToken = default);
}

/// <summary>
/// Represents a strongly typed, named asynchronous cache namespace.
/// </summary>
/// <typeparam name="T">The cached value type.</typeparam>
public interface ICache<T> : ICache
{
    /// <summary>
    /// Reads the entry associated with <paramref name="key"/>.
    /// </summary>
    Task<CacheValue<T>> GetAsync(string key, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes or overwrites the entry associated with <paramref name="key"/>.
    /// </summary>
    Task SetAsync(string key, T value, CacheEntryOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Adds the entry associated with <paramref name="key"/> only if the key does not already exist.
    /// </summary>
    /// <returns><see langword="true"/> if the entry was added; <see langword="false"/> if the key already existed.</returns>
    Task<bool> TryAddAsync(string key, T value, CacheEntryOptions? options = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the cached value for <paramref name="key"/>, or invokes <paramref name="factory"/> once per key
    /// (with in-process single-flight coalescing) to compute and cache the value on a miss.
    /// </summary>
    /// <param name="key">The unprefixed cache key.</param>
    /// <param name="factory">The factory invoked on a cache miss. Receives the original unprefixed <paramref name="key"/> and <paramref name="cancellationToken"/>.</param>
    /// <param name="options">Optional per-entry options overriding cache defaults.</param>
    /// <param name="cancellationToken">A token to cancel waiting or factory execution.</param>
    /// <returns>The cached or newly computed value.</returns>
    Task<T> GetOrCreateAsync(
        string key,
        Func<string, CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Reads multiple entries in a single batch operation, returning results keyed by the original unprefixed keys.
    /// </summary>
    Task<IReadOnlyDictionary<string, CacheValue<T>>> GetManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default);

    /// <summary>
    /// Writes multiple entries with shared entry options.
    /// </summary>
    Task SetManyAsync(IEnumerable<KeyValuePair<string, T>> items, CacheEntryOptions? options = null, CancellationToken cancellationToken = default);
}
