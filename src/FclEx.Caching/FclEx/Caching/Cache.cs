namespace FclEx.Caching;

internal class Cache : ICache
{
#if !NET6_0_OR_GREATER
    [ThreadStatic]
    private static Random? _threadRandom;
#endif

    protected readonly ICacheBackend Backend;
    protected readonly IReadOnlyCacheManagerOptions ManagerOptions;
    protected readonly CacheOptions FrozenOptions;
    protected readonly KeyedAsyncLock KeyLock = new();

    public string Name => FrozenOptions.Name;
    public string Prefix { get; }
    public string BackendName => Backend.Name;
    public IReadOnlyCacheOptions Options => FrozenOptions;

    public Cache(
        ICacheBackend backend,
        IReadOnlyCacheManagerOptions managerOptions,
        CacheOptions frozenOptions)
    {
        Backend = Check.NotNull(backend);
        ManagerOptions = Check.NotNull(managerOptions);
        FrozenOptions = Check.NotNull(frozenOptions);
        Prefix = BuildPrefix(frozenOptions, managerOptions);
    }

    private static string BuildPrefix(CacheOptions options, IReadOnlyCacheManagerOptions managerOptions)
    {
        if (!options.UsePrefix)
            return string.Empty;

        var prefix = options.Name + managerOptions.Separator;
        if (options.UseGlobalPrefix)
        {
            prefix = managerOptions.GlobalPrefix + managerOptions.Separator + prefix;
        }

        if (options.OnlyUseLowerCase)
        {
            prefix = prefix.ToLowerInvariant();
        }

        return prefix;
    }

    protected string FormatKey(string key)
    {
        Check.NotEmpty(key);
        var normalized = FrozenOptions.OnlyUseLowerCase ? key.ToLowerInvariant() : key;
        return Prefix.Length == 0 ? normalized : Prefix + normalized;
    }

    protected TimeSpan ResolveExpiration(CacheEntryOptions? options)
    {
        var expiration = options?.Expiration ?? FrozenOptions.DefaultExpiration ?? ManagerOptions.DefaultExpiration;
        if (expiration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(options), expiration, "Expiration must be greater than TimeSpan.Zero.");

        var jitter = options?.Jitter ?? FrozenOptions.DefaultJitter ?? ManagerOptions.DefaultJitter;
        if (jitter < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(options), jitter, "Jitter cannot be negative.");

        if (jitter > TimeSpan.Zero)
        {
#if NET6_0_OR_GREATER
            var fraction = Random.Shared.NextDouble();
#else
            var fraction = (_threadRandom ??= new Random()).NextDouble();
#endif
            var extraTicks = (long)(jitter.Ticks * fraction);
            if (extraTicks > 0)
                expiration = expiration.Add(TimeSpan.FromTicks(extraTicks));
        }

        return expiration;
    }

    protected bool ShouldCacheNull(CacheEntryOptions? options)
    {
        return options?.CacheNullValue ?? FrozenOptions.CacheNullValues ?? ManagerOptions.CacheNullValues;
    }

    protected void EnsureValueAllowed(object? value, CacheEntryOptions? options, string paramName)
    {
        if (value is null && !ShouldCacheNull(options))
            throw new ArgumentNullException(paramName, "Null values cannot be cached unless CacheNullValues is enabled.");
    }

    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
        => Backend.ExistsAsync(FormatKey(key), cancellationToken);

    public Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default)
        => Backend.RemoveAsync(FormatKey(key), cancellationToken);

    public Task<long> RemoveManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        Check.NotNull(keys);
        return Backend.RemoveManyAsync(keys.Select(FormatKey), cancellationToken);
    }

    public Task ClearAsync(CancellationToken cancellationToken = default)
    {
        if (Backend is not IPrefixCacheBackend prefixBackend)
            throw new NotSupportedException($"Cache backend '{Backend.Name}' does not support clearing by prefix.");

        return prefixBackend.RemoveByPrefixAsync(Prefix, cancellationToken);
    }

    public Task<CacheValue<object?>> GetAsync(string key, Type valueType, CancellationToken cancellationToken = default)
        => Backend.GetAsync(FormatKey(key), valueType, cancellationToken);

    public Task SetAsync(string key, object? value, Type valueType, CacheEntryOptions? options = null, CancellationToken cancellationToken = default)
    {
        EnsureValueAllowed(value, options, nameof(value));
        return Backend.SetAsync(FormatKey(key), value, valueType, ResolveExpiration(options), cancellationToken);
    }
}

internal class SyncCache : Cache, ISyncCache
{
    protected readonly ISyncCacheBackend SyncBackend;

    public SyncCache(
        ISyncCacheBackend backend,
        IReadOnlyCacheManagerOptions managerOptions,
        CacheOptions frozenOptions)
        : base(backend, managerOptions, frozenOptions)
    {
        SyncBackend = backend;
    }

    public bool Exists(string key) => SyncBackend.Exists(FormatKey(key));

    public bool Remove(string key) => SyncBackend.Remove(FormatKey(key));

    public long RemoveMany(IEnumerable<string> keys)
    {
        Check.NotNull(keys);
        return SyncBackend.RemoveMany(keys.Select(FormatKey));
    }

    public void Clear()
    {
        if (SyncBackend is not ISyncPrefixCacheBackend prefixBackend)
            throw new NotSupportedException($"Cache backend '{SyncBackend.Name}' does not support synchronous clearing by prefix.");

        prefixBackend.RemoveByPrefix(Prefix);
    }

    public CacheValue<object?> Get(string key, Type valueType)
        => SyncBackend.Get(FormatKey(key), valueType);

    public void Set(string key, object? value, Type valueType, CacheEntryOptions? options = null)
    {
        EnsureValueAllowed(value, options, nameof(value));
        SyncBackend.Set(FormatKey(key), value, valueType, ResolveExpiration(options));
    }
}

internal class Cache<T> : Cache, ICache<T>
{
    public Cache(
        ICacheBackend backend,
        IReadOnlyCacheManagerOptions managerOptions,
        CacheOptions frozenOptions)
        : base(backend, managerOptions, frozenOptions)
    {
    }

    public Task<CacheValue<T>> GetAsync(string key, CancellationToken cancellationToken = default)
        => Backend.GetAsync<T>(FormatKey(key), cancellationToken);

    public Task SetAsync(string key, T value, CacheEntryOptions? options = null, CancellationToken cancellationToken = default)
    {
        EnsureValueAllowed(value, options, nameof(value));
        return Backend.SetAsync(FormatKey(key), value, ResolveExpiration(options), cancellationToken);
    }

    public Task<bool> TryAddAsync(string key, T value, CacheEntryOptions? options = null, CancellationToken cancellationToken = default)
    {
        EnsureValueAllowed(value, options, nameof(value));
        return Backend.TryAddAsync(FormatKey(key), value, ResolveExpiration(options), cancellationToken);
    }

    public async Task<T> GetOrCreateAsync(
        string key,
        Func<string, CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(factory);
        var fullKey = FormatKey(key);

        var cached = await Backend.GetAsync<T>(fullKey, cancellationToken).NoCapture();
        if (cached.HasValue)
            return cached.Value!;

        using (await KeyLock.AcquireAsync(fullKey, cancellationToken).NoCapture())
        {
            cached = await Backend.GetAsync<T>(fullKey, cancellationToken).NoCapture();
            if (cached.HasValue)
                return cached.Value!;

            var value = await factory(key, cancellationToken).NoCapture();
            if (value is not null || ShouldCacheNull(options))
            {
                await Backend.SetAsync(fullKey, value, ResolveExpiration(options), cancellationToken).NoCapture();
            }

            return value;
        }
    }

    public async Task<IReadOnlyDictionary<string, CacheValue<T>>> GetManyAsync(
        IEnumerable<string> keys,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(keys);

        var keyMap = new List<(string OriginalKey, string FullKey)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var originalKey in keys)
        {
            if (seen.Add(originalKey))
                keyMap.Add((originalKey, FormatKey(originalKey)));
        }

        if (keyMap.Count == 0)
            return new Dictionary<string, CacheValue<T>>(StringComparer.Ordinal);

        var backendResult = await Backend.GetManyAsync<T>(keyMap.Select(static x => x.FullKey), cancellationToken).NoCapture();
        var result = new Dictionary<string, CacheValue<T>>(keyMap.Count, StringComparer.Ordinal);
        foreach (var (originalKey, fullKey) in keyMap)
        {
            result[originalKey] = backendResult.TryGetValue(fullKey, out var value)
                ? value
                : CacheValue<T>.Miss;
        }

        return result;
    }

    public Task SetManyAsync(
        IEnumerable<KeyValuePair<string, T>> items,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(items);
        var cacheNull = ShouldCacheNull(options);
        var expiration = ResolveExpiration(options);

        var formatted = new List<KeyValuePair<string, T>>();
        foreach (var item in items)
        {
            if (item.Value is null && !cacheNull)
                throw new ArgumentNullException(nameof(items), $"Null value for key '{item.Key}' cannot be cached unless CacheNullValues is enabled.");

            formatted.Add(new KeyValuePair<string, T>(FormatKey(item.Key), item.Value));
        }

        if (formatted.Count == 0)
            return Task.CompletedTask;

        return Backend.SetManyAsync(formatted, expiration, cancellationToken);
    }
}

internal sealed class SyncCache<T> : Cache<T>, ISyncCache<T>
{
    private readonly ISyncCacheBackend _syncBackend;

    public SyncCache(
        ISyncCacheBackend backend,
        IReadOnlyCacheManagerOptions managerOptions,
        CacheOptions frozenOptions)
        : base(backend, managerOptions, frozenOptions)
    {
        _syncBackend = backend;
    }

    public bool Exists(string key) => _syncBackend.Exists(FormatKey(key));

    public bool Remove(string key) => _syncBackend.Remove(FormatKey(key));

    public long RemoveMany(IEnumerable<string> keys)
    {
        Check.NotNull(keys);
        return _syncBackend.RemoveMany(keys.Select(FormatKey));
    }

    public void Clear()
    {
        if (_syncBackend is not ISyncPrefixCacheBackend prefixBackend)
            throw new NotSupportedException($"Cache backend '{_syncBackend.Name}' does not support synchronous clearing by prefix.");

        prefixBackend.RemoveByPrefix(Prefix);
    }

    public CacheValue<object?> Get(string key, Type valueType)
        => _syncBackend.Get(FormatKey(key), valueType);

    public void Set(string key, object? value, Type valueType, CacheEntryOptions? options = null)
    {
        EnsureValueAllowed(value, options, nameof(value));
        _syncBackend.Set(FormatKey(key), value, valueType, ResolveExpiration(options));
    }

    public CacheValue<T> Get(string key) => _syncBackend.Get<T>(FormatKey(key));

    public void Set(string key, T value, CacheEntryOptions? options = null)
    {
        EnsureValueAllowed(value, options, nameof(value));
        _syncBackend.Set(FormatKey(key), value, ResolveExpiration(options));
    }

    public bool TryAdd(string key, T value, CacheEntryOptions? options = null)
    {
        EnsureValueAllowed(value, options, nameof(value));
        return _syncBackend.TryAdd(FormatKey(key), value, ResolveExpiration(options));
    }

    public T GetOrCreate(string key, Func<string, T> factory, CacheEntryOptions? options = null)
    {
        Check.NotNull(factory);
        var fullKey = FormatKey(key);

        var cached = _syncBackend.Get<T>(fullKey);
        if (cached.HasValue)
            return cached.Value!;

        using (KeyLock.Acquire(fullKey))
        {
            cached = _syncBackend.Get<T>(fullKey);
            if (cached.HasValue)
                return cached.Value!;

            var value = factory(key);
            if (value is not null || ShouldCacheNull(options))
            {
                _syncBackend.Set(fullKey, value, ResolveExpiration(options));
            }

            return value;
        }
    }

    public IReadOnlyDictionary<string, CacheValue<T>> GetMany(IEnumerable<string> keys)
    {
        Check.NotNull(keys);

        var keyMap = new List<(string OriginalKey, string FullKey)>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var originalKey in keys)
        {
            if (seen.Add(originalKey))
                keyMap.Add((originalKey, FormatKey(originalKey)));
        }

        if (keyMap.Count == 0)
            return new Dictionary<string, CacheValue<T>>(StringComparer.Ordinal);

        var backendResult = _syncBackend.GetMany<T>(keyMap.Select(static x => x.FullKey));
        var result = new Dictionary<string, CacheValue<T>>(keyMap.Count, StringComparer.Ordinal);
        foreach (var (originalKey, fullKey) in keyMap)
        {
            result[originalKey] = backendResult.TryGetValue(fullKey, out var value)
                ? value
                : CacheValue<T>.Miss;
        }

        return result;
    }

    public void SetMany(IEnumerable<KeyValuePair<string, T>> items, CacheEntryOptions? options = null)
    {
        Check.NotNull(items);
        var cacheNull = ShouldCacheNull(options);
        var expiration = ResolveExpiration(options);

        var formatted = new List<KeyValuePair<string, T>>();
        foreach (var item in items)
        {
            if (item.Value is null && !cacheNull)
                throw new ArgumentNullException(nameof(items), $"Null value for key '{item.Key}' cannot be cached unless CacheNullValues is enabled.");

            formatted.Add(new KeyValuePair<string, T>(FormatKey(item.Key), item.Value));
        }

        if (formatted.Count == 0)
            return;

        _syncBackend.SetMany(formatted, expiration);
    }
}
