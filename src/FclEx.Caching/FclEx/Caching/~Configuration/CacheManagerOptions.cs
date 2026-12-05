namespace FclEx.Caching;

/// <summary>
/// Global configuration options for <see cref="ICacheManager"/> and the named caches it creates.
/// </summary>
public sealed class CacheManagerOptions : IReadOnlyCacheManagerOptions
{
    private readonly Lazy<string> _defaultGlobalPrefix = new(
        () => (Assembly.GetEntryAssembly() ?? typeof(ICache).Assembly).GetName().Name!.ToLowerInvariant(),
        isThreadSafe: true);

    /// <summary>
    /// Gets or sets the separator inserted between prefix segments and keys. Defaults to <c>':'</c>.
    /// </summary>
    public char? Separator { get; set; } = ':';

    /// <summary>
    /// Gets or sets the default entry expiration applied when neither the entry nor the cache specifies one.
    /// Defaults to 1 day.
    /// </summary>
    public TimeSpan DefaultExpiration { get; set; } = TimeSpan.FromDays(1);

    /// <summary>
    /// Gets or sets the default maximum random jitter added to expirations. Defaults to <see cref="TimeSpan.Zero"/> (no jitter).
    /// </summary>
    public TimeSpan DefaultJitter { get; set; } = TimeSpan.Zero;

    /// <summary>
    /// Gets or sets whether <see langword="null"/> values are cached by default. Defaults to <see langword="false"/>.
    /// </summary>
    public bool CacheNullValues { get; set; }

    /// <summary>
    /// Gets or sets the default backend name used when a cache does not specify one.
    /// When <see langword="null"/>, the cache manager selects the default registered backend.
    /// </summary>
    public string? DefaultBackendName { get; set; }

    /// <summary>
    /// Gets the list of cache configurators executed when a named cache is created.
    /// </summary>
    public List<ICacheConfigurator> Configurators { get; } = [];

    /// <summary>
    /// Gets or sets the global prefix prepended when <see cref="CacheOptions.UseGlobalPrefix"/> is <see langword="true"/>.
    /// Defaults lazily to the lowercased entry assembly name.
    /// </summary>
    public string GlobalPrefix
    {
        get => field ??= _defaultGlobalPrefix.Value;
        set => field = Check.NotNull(value);
    }

    /// <summary>
    /// Registers a configurator applied when the cache with <paramref name="name"/> is created.
    /// </summary>
    public CacheManagerOptions Configure(string name, Action<CacheOptions> action)
    {
        Check.NotEmpty(name);
        Check.NotNull(action);
        Configurators.Add(new CacheConfigurator(name, action));
        return this;
    }

    /// <summary>
    /// Registers a configurator applied to every cache created by the manager.
    /// </summary>
    public CacheManagerOptions ConfigureAll(Action<CacheOptions> action)
    {
        Check.NotNull(action);
        Configurators.Add(new CacheConfigurator(action));
        return this;
    }

    /// <summary>
    /// Convenience method that sets the default expiration for the cache named <paramref name="name"/>.
    /// </summary>
    public CacheManagerOptions SetCacheExpireTime(string name, TimeSpan expiration)
    {
        return Configure(name, o => o.DefaultExpiration = expiration);
    }
}
