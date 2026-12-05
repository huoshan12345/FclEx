namespace FclEx.Caching;

/// <summary>
/// In-memory <see cref="ICacheBackend"/> backed by <see cref="IMemoryCache"/>.
/// Stores objects directly without serialization and supports both synchronous and prefix-based operations.
/// </summary>
public sealed class MemoryCacheBackend : ISyncPrefixCacheBackend, IDisposable
{
    private const int StripeCount = 64;

    private readonly IMemoryCache _cache;
    private readonly MemoryCache? _ownedCache;
    private readonly ConcurrentDictionary<string, byte> _keys = new(StringComparer.Ordinal);
#if NET9_0_OR_GREATER
    private readonly Lock[] _stripes;
#else
    private readonly object[] _stripes;
#endif
    private int _disposed;

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public bool IsDistributed => false;

    /// <summary>
    /// Initializes a new <see cref="MemoryCacheBackend"/> owning an internal <see cref="MemoryCache"/> instance.
    /// </summary>
    /// <param name="name">The backend registration name. Defaults to <see cref="CacheBackendNames.Memory"/>.</param>
    /// <param name="options">Optional <see cref="MemoryCacheOptions"/> for the internal <see cref="MemoryCache"/>.</param>
    public MemoryCacheBackend(string name = CacheBackendNames.Memory, MemoryCacheOptions? options = null)
        : this(name, new MemoryCache(options ?? new MemoryCacheOptions()), ownsCache: true)
    {
    }

    /// <summary>
    /// Initializes a new <see cref="MemoryCacheBackend"/> wrapping an existing <see cref="IMemoryCache"/> instance.
    /// The caller retains ownership of <paramref name="memoryCache"/>.
    /// </summary>
    /// <param name="name">The backend registration name.</param>
    /// <param name="memoryCache">The underlying <see cref="IMemoryCache"/> instance.</param>
    public MemoryCacheBackend(string name, IMemoryCache memoryCache)
        : this(name, Check.NotNull(memoryCache), ownsCache: false)
    {
    }

    private MemoryCacheBackend(string name, IMemoryCache cache, bool ownsCache)
    {
        Name = Check.NotEmpty(name);
        _cache = cache;
        _ownedCache = ownsCache ? (MemoryCache)cache : null;

#if NET9_0_OR_GREATER
        _stripes = new Lock[StripeCount];
#else
        _stripes = new object[StripeCount];
#endif
        for (var i = 0; i < StripeCount; i++)
            _stripes[i] = new();
    }

    /// <inheritdoc />
    public CacheValue<T> Get<T>(string key)
    {
        Check.NotEmpty(key);
        if (!_cache.TryGetValue(key, out var raw))
            return CacheValue<T>.Miss;

        if (raw is null)
        {
            return default(T) is null
                ? CacheValue<T>.Null
                : throw new InvalidCastException($"Cached value for key '{key}' is null and cannot be cast to non-nullable type '{typeof(T)}'.");
        }

        return raw is T typed
            ? CacheValue<T>.Hit(typed)
            : throw new InvalidCastException($"Cached value for key '{key}' is of type '{raw.GetType()}' and cannot be cast to '{typeof(T)}'.");
    }

    /// <inheritdoc />
    public Task<CacheValue<T>> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Get<T>(key));
    }

    /// <inheritdoc />
    public CacheValue<object?> Get(string key, Type valueType)
    {
        Check.NotEmpty(key);
        Check.NotNull(valueType);
        if (!_cache.TryGetValue(key, out var raw))
            return CacheValue<object?>.Miss;

        if (raw is null)
        {
            var isNullable = !valueType.IsValueType || Nullable.GetUnderlyingType(valueType) is not null;
            return isNullable
                ? CacheValue<object?>.Null
                : throw new InvalidCastException($"Cached value for key '{key}' is null and cannot be cast to non-nullable type '{valueType}'.");
        }

        return valueType.IsInstanceOfType(raw)
            ? CacheValue<object?>.Hit(raw)
            : throw new InvalidCastException($"Cached value for key '{key}' is of type '{raw.GetType()}' and cannot be cast to '{valueType}'.");
    }

    /// <inheritdoc />
    public Task<CacheValue<object?>> GetAsync(string key, Type valueType, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Get(key, valueType));
    }

    /// <inheritdoc />
    public void Set<T>(string key, T value, TimeSpan? expiration = null)
    {
        Check.NotEmpty(key);
        ValidateExpiration(expiration);

        lock (GetStripe(key))
        {
            SetCore(key, value, expiration);
        }
    }

    /// <inheritdoc />
    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Set(key, value, expiration);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Set(string key, object? value, Type valueType, TimeSpan? expiration = null)
    {
        Check.NotEmpty(key);
        Check.NotNull(valueType);
        ValidateExpiration(expiration);

        lock (GetStripe(key))
        {
            SetCore(key, value, expiration);
        }
    }

    /// <inheritdoc />
    public Task SetAsync(string key, object? value, Type valueType, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Set(key, value, valueType, expiration);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public bool TryAdd<T>(string key, T value, TimeSpan? expiration = null)
    {
        Check.NotEmpty(key);
        ValidateExpiration(expiration);

        lock (GetStripe(key))
        {
            if (_cache.TryGetValue(key, out _))
                return false;

            SetCore(key, value, expiration);
            return true;
        }
    }

    /// <inheritdoc />
    public Task<bool> TryAddAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(TryAdd(key, value, expiration));
    }

    /// <inheritdoc />
    public bool Remove(string key)
    {
        Check.NotEmpty(key);

        lock (GetStripe(key))
        {
            var existed = _cache.TryGetValue(key, out _);
            if (existed)
                _cache.Remove(key);

            _keys.TryRemove(key, out _);
            return existed;
        }
    }

    /// <inheritdoc />
    public Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Remove(key));
    }

    /// <inheritdoc />
    public bool Exists(string key)
    {
        Check.NotEmpty(key);
        return _cache.TryGetValue(key, out _);
    }

    /// <inheritdoc />
    public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(Exists(key));
    }

    /// <inheritdoc />
    public IReadOnlyDictionary<string, CacheValue<T>> GetMany<T>(IEnumerable<string> keys)
    {
        Check.NotNull(keys);
        var result = new Dictionary<string, CacheValue<T>>(StringComparer.Ordinal);
        foreach (var key in keys)
        {
            Check.NotEmpty(key);
            if (!result.ContainsKey(key))
                result[key] = Get<T>(key);
        }
        return result;
    }

    /// <inheritdoc />
    public Task<IReadOnlyDictionary<string, CacheValue<T>>> GetManyAsync<T>(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(GetMany<T>(keys));
    }

    /// <inheritdoc />
    public void SetMany<T>(IEnumerable<KeyValuePair<string, T>> items, TimeSpan? expiration = null)
    {
        Check.NotNull(items);
        ValidateExpiration(expiration);

        foreach (var item in items)
        {
            Set(item.Key, item.Value, expiration);
        }
    }

    /// <inheritdoc />
    public Task SetManyAsync<T>(IEnumerable<KeyValuePair<string, T>> items, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        SetMany(items, expiration);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public long RemoveMany(IEnumerable<string> keys)
    {
        Check.NotNull(keys);
        long removed = 0;
        foreach (var key in keys)
        {
            if (Remove(key))
                removed++;
        }
        return removed;
    }

    /// <inheritdoc />
    public Task<long> RemoveManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(RemoveMany(keys));
    }

    /// <inheritdoc />
    public void RemoveByPrefix(string prefix)
    {
        Check.NotNull(prefix);

        if (prefix.Length == 0)
        {
            if (_ownedCache is not null)
            {
                _ownedCache.Clear();
                _keys.Clear();
                return;
            }

            foreach (var key in _keys.Keys)
            {
                Remove(key);
            }
            return;
        }

        foreach (var key in _keys.Keys)
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal))
                Remove(key);
        }
    }

    /// <inheritdoc />
    public Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        RemoveByPrefix(prefix);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        _keys.Clear();
        _ownedCache?.Dispose();
    }

    private void SetCore(string key, object? value, TimeSpan? expiration)
    {
        using var entry = _cache.CreateEntry(key);
        entry.Value = value;
        if (expiration is { } ttl)
            entry.AbsoluteExpirationRelativeToNow = ttl;

        entry.RegisterPostEvictionCallback(OnEntryEvicted, this);
        _keys[key] = 0;
    }

    private static void OnEntryEvicted(object key, object? value, EvictionReason reason, object? state)
    {
        if (reason == EvictionReason.Replaced || key is not string strKey || state is not MemoryCacheBackend backend)
            return;

        if (Volatile.Read(ref backend._disposed) != 0)
            return;

        lock (backend.GetStripe(strKey))
        {
            if (!backend._cache.TryGetValue(strKey, out _))
                backend._keys.TryRemove(strKey, out _);
        }
    }

#if NET9_0_OR_GREATER
    private Lock GetStripe(string key) => _stripes[(key.GetHashCode() & int.MaxValue) % StripeCount];
#else
    private object GetStripe(string key) => _stripes[(key.GetHashCode() & int.MaxValue) % StripeCount];
#endif

    private static void ValidateExpiration(TimeSpan? expiration)
    {
        if (expiration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(expiration), expiration, "Expiration must be greater than TimeSpan.Zero.");
    }
}
