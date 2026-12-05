namespace FclEx.Caching;

/// <summary>
/// Read-only view of the resolved options for a named cache instance.
/// </summary>
public interface IReadOnlyCacheOptions
{
    /// <summary>
    /// Gets the logical cache name.
    /// </summary>
    string Name { get; }

    /// <summary>
    /// Gets the explicit backend name configured for this cache, or <see langword="null"/> to use the manager's default backend.
    /// </summary>
    string? BackendName { get; }

    /// <summary>
    /// Gets a value indicating whether keys and prefixes are normalized to lowercase.
    /// </summary>
    bool OnlyUseLowerCase { get; }

    /// <summary>
    /// Gets a value indicating whether the cache name is prepended as a key prefix.
    /// </summary>
    bool UsePrefix { get; }

    /// <summary>
    /// Gets a value indicating whether the global prefix from <see cref="IReadOnlyCacheManagerOptions.GlobalPrefix"/> is prepended before the cache prefix.
    /// </summary>
    bool UseGlobalPrefix { get; }

    /// <summary>
    /// Gets the cache-specific default expiration, or <see langword="null"/> to inherit from <see cref="IReadOnlyCacheManagerOptions.DefaultExpiration"/>.
    /// </summary>
    TimeSpan? DefaultExpiration { get; }

    /// <summary>
    /// Gets the cache-specific maximum random expiration jitter, or <see langword="null"/> to inherit from <see cref="IReadOnlyCacheManagerOptions.DefaultJitter"/>.
    /// </summary>
    TimeSpan? DefaultJitter { get; }

    /// <summary>
    /// Gets whether <see langword="null"/> values are cached by default for this cache, or <see langword="null"/> to inherit from <see cref="IReadOnlyCacheManagerOptions.CacheNullValues"/>.
    /// </summary>
    bool? CacheNullValues { get; }
}
