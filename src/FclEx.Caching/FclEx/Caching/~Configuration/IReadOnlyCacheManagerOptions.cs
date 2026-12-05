namespace FclEx.Caching;

/// <summary>
/// Read-only view of global cache manager options.
/// </summary>
public interface IReadOnlyCacheManagerOptions
{
    /// <summary>
    /// Gets the separator inserted between prefix segments and keys.
    /// </summary>
    char? Separator { get; }

    /// <summary>
    /// Gets the fallback expiration applied when neither the entry nor the cache specifies one.
    /// </summary>
    TimeSpan DefaultExpiration { get; }

    /// <summary>
    /// Gets the fallback maximum random jitter added to expirations to mitigate synchronized expiry spikes.
    /// </summary>
    TimeSpan DefaultJitter { get; }

    /// <summary>
    /// Gets whether <see langword="null"/> values are cached by default.
    /// </summary>
    bool CacheNullValues { get; }

    /// <summary>
    /// Gets the global prefix prepended to caches with <see cref="IReadOnlyCacheOptions.UseGlobalPrefix"/> enabled.
    /// </summary>
    string GlobalPrefix { get; }

    /// <summary>
    /// Gets the default backend name used when a cache does not specify <see cref="IReadOnlyCacheOptions.BackendName"/>.
    /// </summary>
    string? DefaultBackendName { get; }
}
