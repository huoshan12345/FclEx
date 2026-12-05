namespace FclEx.Caching;

/// <summary>
/// Manages named cache namespaces and routes each cache to its configured <see cref="ICacheBackend"/>.
/// </summary>
public interface ICacheManager : IDisposable
{
    /// <summary>
    /// Gets the read-only manager options.
    /// </summary>
    IReadOnlyCacheManagerOptions Options { get; }

    /// <summary>
    /// Gets the name of the default backend used when a cache does not specify one.
    /// </summary>
    string DefaultBackendName { get; }

    /// <summary>
    /// Returns a snapshot of all caches created by this manager.
    /// </summary>
    IReadOnlyList<ICache> GetAllCaches();

    /// <summary>
    /// Gets or creates a strongly typed cache with the given <paramref name="name"/>.
    /// </summary>
    /// <typeparam name="T">The cached value type.</typeparam>
    /// <param name="name">The logical cache name.</param>
    /// <returns>The strongly typed cache instance.</returns>
    /// <exception cref="ArgumentException">A cache with <paramref name="name"/> already exists with a different value type.</exception>
    ICache<T> GetCache<T>(string name);

    /// <summary>
    /// Gets or creates a strongly typed synchronous cache with the given <paramref name="name"/>.
    /// </summary>
    /// <typeparam name="T">The cached value type.</typeparam>
    /// <param name="name">The logical cache name.</param>
    /// <returns>The strongly typed synchronous cache instance.</returns>
    /// <exception cref="NotSupportedException">The backend assigned to <paramref name="name"/> does not support synchronous operations.</exception>
    ISyncCache<T> GetSyncCache<T>(string name);

    /// <summary>
    /// Gets an existing cache with the given <paramref name="name"/>, or creates an untyped cache namespace for runtime-typed access.
    /// </summary>
    /// <param name="name">The logical cache name.</param>
    /// <returns>The cache instance.</returns>
    ICache GetCache(string name);

    /// <summary>
    /// Attempts to retrieve an already-created cache with the given <paramref name="name"/> without creating a new one.
    /// </summary>
    bool TryGetCache(string name, [NotNullWhen(true)] out ICache? cache);
}
