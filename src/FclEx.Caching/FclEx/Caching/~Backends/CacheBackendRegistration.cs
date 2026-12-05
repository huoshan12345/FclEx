namespace FclEx.Caching;

/// <summary>
/// Holds a named <see cref="ICacheBackend"/> factory so composite backends (such as <see cref="HybridCacheBackend"/>)
/// can resolve sibling backends by name without circular DI resolution.
/// </summary>
public sealed class CacheBackendRegistration
{
    private readonly Func<IServiceProvider, ICacheBackend> _factory;
#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif
    private ICacheBackend? _instance;

    /// <summary>
    /// Gets the registered backend name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Initializes a new <see cref="CacheBackendRegistration"/>.
    /// </summary>
    public CacheBackendRegistration(string name, Func<IServiceProvider, ICacheBackend> factory)
    {
        Name = Check.NotEmpty(name);
        _factory = Check.NotNull(factory);
    }

    /// <summary>
    /// Resolves and caches the singleton <see cref="ICacheBackend"/> instance.
    /// </summary>
    public ICacheBackend GetOrCreate(IServiceProvider serviceProvider)
    {
        Check.NotNull(serviceProvider);
        if (_instance is not null)
            return _instance;

        lock (_sync)
        {
            return _instance ??= _factory(serviceProvider);
        }
    }
}
