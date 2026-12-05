namespace FclEx.Caching;

/// <summary>
/// Default <see cref="ICacheManager"/> implementation managing named caches across one or more registered <see cref="ICacheBackend"/> instances.
/// </summary>
public sealed class CacheManager : ICacheManager
{
    private readonly CacheManagerOptions _options;
    private readonly Dictionary<string, ICacheBackend> _backends;
    private readonly ConcurrentDictionary<string, ICache> _caches = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public IReadOnlyCacheManagerOptions Options => _options;

    /// <inheritdoc />
    public string DefaultBackendName { get; }

    /// <summary>
    /// Initializes a new <see cref="CacheManager"/> with the registered cache backends and options.
    /// </summary>
    public CacheManager(
        IEnumerable<ICacheBackend> backends,
        IOptions<CacheManagerOptions> options)
    {
        Check.NotNull(backends);
        Check.NotNull(options);

        _options = options.Value;
        _backends = new Dictionary<string, ICacheBackend>(StringComparer.OrdinalIgnoreCase);
        ICacheBackend? firstBackend = null;
        foreach (var backend in backends)
        {
            firstBackend ??= backend;
            _backends[backend.Name] = backend;
        }

        if (_backends.Count == 0)
            throw new InvalidOperationException("At least one ICacheBackend must be registered.");

        if (!_options.DefaultBackendName.IsNullOrWhiteSpace())
        {
            if (!_backends.TryGetValue(_options.DefaultBackendName, out var configuredDefault))
                throw new InvalidOperationException($"Default cache backend '{_options.DefaultBackendName}' is not registered.");

            DefaultBackendName = configuredDefault.Name;
        }
        else if (_backends.TryGetValue(CacheBackendNames.Memory, out var memoryBackend))
        {
            DefaultBackendName = memoryBackend.Name;
        }
        else
        {
            DefaultBackendName = firstBackend!.Name;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _caches.Clear();
    }

    /// <inheritdoc />
    public IReadOnlyList<ICache> GetAllCaches()
    {
        return _caches.Values.ToList();
    }

    /// <inheritdoc />
    public ICache<T> GetCache<T>(string name)
    {
        Check.NotEmpty(name);
        var cache = _caches.GetOrAdd(name, CreateTypedCache<T>);
        if (cache is ICache<T> typed)
            return typed;

        var existingType = cache.GetType().GenericTypeArguments.FirstOrDefault();
        var message = existingType is null
            ? $"Cache '{name}' was already created as an untyped cache and cannot be retrieved as ICache<{typeof(T).ShortName()}>."
            : $"Cache '{name}' has value type '{existingType.ShortName()}', which does not match requested type '{typeof(T).ShortName()}'.";
        throw new ArgumentException(message, nameof(name));
    }

    /// <inheritdoc />
    public ISyncCache<T> GetSyncCache<T>(string name)
    {
        var cache = GetCache<T>(name);
        return cache is ISyncCache<T> syncCache
            ? syncCache
            : throw new NotSupportedException($"Cache '{name}' uses backend '{cache.BackendName}', which does not support synchronous operations.");
    }

    /// <inheritdoc />
    public ICache GetCache(string name)
    {
        Check.NotEmpty(name);
        return _caches.GetOrAdd(name, CreateUntypedCache);
    }

    /// <inheritdoc />
    public bool TryGetCache(string name, [NotNullWhen(true)] out ICache? cache)
    {
        Check.NotEmpty(name);
        return _caches.TryGetValue(name, out cache);
    }

    private ICache CreateTypedCache<T>(string name)
    {
        var cacheOptions = ResolveCacheOptions(name);
        var backend = ResolveBackend(cacheOptions);
        return backend is ISyncCacheBackend syncBackend
            ? new SyncCache<T>(syncBackend, _options, cacheOptions)
            : new Cache<T>(backend, _options, cacheOptions);
    }

    private ICache CreateUntypedCache(string name)
    {
        var cacheOptions = ResolveCacheOptions(name);
        var backend = ResolveBackend(cacheOptions);
        return backend is ISyncCacheBackend syncBackend
            ? new SyncCache(syncBackend, _options, cacheOptions)
            : new Cache(backend, _options, cacheOptions);
    }

    private CacheOptions ResolveCacheOptions(string name)
    {
        var cacheOptions = new CacheOptions(name);
        foreach (var configurator in _options.Configurators)
        {
            if (configurator.CacheName.IsNullOrEmpty() || string.Equals(configurator.CacheName, name, StringComparison.Ordinal))
                configurator.Action(cacheOptions);
        }
        return cacheOptions.Freeze();
    }

    private ICacheBackend ResolveBackend(CacheOptions cacheOptions)
    {
        var backendName = cacheOptions.BackendName.IsNullOrWhiteSpace()
            ? DefaultBackendName
            : cacheOptions.BackendName;

        return _backends.TryGetValue(backendName, out var backend)
            ? backend
            : throw new InvalidOperationException($"Cache backend '{backendName}' requested by cache '{cacheOptions.Name}' is not registered.");
    }
}
