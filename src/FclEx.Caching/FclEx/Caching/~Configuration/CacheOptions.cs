namespace FclEx.Caching;

/// <summary>
/// Configuration options for an individual named cache.
/// </summary>
public sealed class CacheOptions(string name) : IReadOnlyCacheOptions
{
    /// <inheritdoc />
    public string Name { get; } = Check.NotNull(name);

    /// <summary>
    /// Gets or sets the backend name to bind this cache to. When <see langword="null"/>, the cache manager's default backend is used.
    /// </summary>
    public string? BackendName { get; set; }

    /// <summary>
    /// Gets or sets whether keys and prefixes are normalized to lowercase using invariant culture. Defaults to <see langword="true"/>.
    /// </summary>
    public bool OnlyUseLowerCase { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the cache name is used as a key prefix. Defaults to <see langword="true"/>.
    /// </summary>
    public bool UsePrefix { get; set; } = true;

    /// <summary>
    /// Gets or sets whether <see cref="CacheManagerOptions.GlobalPrefix"/> is prepended before the cache prefix. Defaults to <see langword="false"/>.
    /// </summary>
    public bool UseGlobalPrefix { get; set; }

    /// <summary>
    /// Gets or sets the default expiration for entries in this cache. When <see langword="null"/>, <see cref="CacheManagerOptions.DefaultExpiration"/> is used.
    /// </summary>
    public TimeSpan? DefaultExpiration { get; set; }

    /// <summary>
    /// Gets or sets the maximum random jitter added to expirations for entries in this cache. When <see langword="null"/>, <see cref="CacheManagerOptions.DefaultJitter"/> is used.
    /// </summary>
    public TimeSpan? DefaultJitter { get; set; }

    /// <summary>
    /// Gets or sets whether <see langword="null"/> values should be stored in this cache. When <see langword="null"/>, <see cref="CacheManagerOptions.CacheNullValues"/> is used.
    /// </summary>
    public bool? CacheNullValues { get; set; }

    internal CacheOptions Freeze() => new(Name)
    {
        BackendName = BackendName,
        OnlyUseLowerCase = OnlyUseLowerCase,
        UsePrefix = UsePrefix,
        UseGlobalPrefix = UseGlobalPrefix,
        DefaultExpiration = DefaultExpiration,
        DefaultJitter = DefaultJitter,
        CacheNullValues = CacheNullValues,
    };
}
