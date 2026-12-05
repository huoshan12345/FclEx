namespace FclEx.Caching.Redis;

/// <summary>
/// Configuration options for an individual typed Redis collection.
/// </summary>
public sealed class RedisCollectionOptions
{
    internal RedisCollectionOptions(string name)
    {
        Name = Check.NotEmpty(name);
    }

    /// <summary>
    /// Gets the logical name of the collection.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets or sets whether <see cref="IReadOnlyCacheManagerOptions.GlobalPrefix"/> (and separator) is prepended to the Redis key.
    /// Defaults to <see langword="false"/>.
    /// </summary>
    public bool UseGlobalPrefix { get; set; }

    /// <summary>
    /// Gets or sets whether the resulting Redis key is normalized to lowercase. Defaults to <see langword="false"/>.
    /// </summary>
    public bool OnlyUseLowerCase { get; set; }

    /// <summary>
    /// Gets or sets the default expiration applied by operations that accept an optional TTL (such as <see cref="IRedisHash{T}.HMSetAsync"/>).
    /// </summary>
    public TimeSpan? DefaultExpiration { get; set; }

    internal RedisCollectionOptions Freeze() => new(Name)
    {
        UseGlobalPrefix = UseGlobalPrefix,
        OnlyUseLowerCase = OnlyUseLowerCase,
        DefaultExpiration = DefaultExpiration,
    };
}
