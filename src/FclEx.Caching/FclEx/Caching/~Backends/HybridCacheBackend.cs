namespace FclEx.Caching;

/// <summary>
/// Multi-level (L1 local + L2 distributed) <see cref="ICacheBackend"/> with optional cross-node
/// invalidation via <see cref="ICacheBackplane"/>.
/// </summary>
public sealed class HybridCacheBackend : IPrefixCacheBackend, IDisposable, IAsyncDisposable
{
    private readonly ICacheBackend _local;
    private readonly ICacheBackend _distributed;
    private readonly ICacheBackplane? _backplane;
    private readonly HybridCacheOptions _options;
    private readonly string _senderId = Guid.NewGuid().ToString("N");
    private readonly AsyncLock _subscribeLock = new();
    private volatile bool _subscribed;
    private int _disposed;

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public bool IsDistributed => _distributed.IsDistributed;

    /// <summary>
    /// Gets the unique instance identifier stamped on outgoing <see cref="CacheInvalidationMessage"/> broadcasts.
    /// </summary>
    public string SenderId => _senderId;

    /// <summary>
    /// Initializes a new <see cref="HybridCacheBackend"/> combining an L1 local backend, an L2 distributed backend,
    /// and an optional <see cref="ICacheBackplane"/>.
    /// </summary>
    public HybridCacheBackend(
        ICacheBackend localBackend,
        ICacheBackend distributedBackend,
        HybridCacheOptions? options = null,
        ICacheBackplane? backplane = null,
        string name = CacheBackendNames.Hybrid)
    {
        _local = Check.NotNull(localBackend);
        _distributed = Check.NotNull(distributedBackend);
        _options = (options ?? new HybridCacheOptions()).Freeze();
        _backplane = _options.EnableBackplane ? backplane : null;
        Name = Check.NotEmpty(name);
    }

    /// <summary>
    /// Explicitly establishes the backplane subscription if an <see cref="ICacheBackplane"/> is configured.
    /// Calling this method is optional; subscription also occurs lazily on the first cache operation.
    /// </summary>
    public Task InitializeAsync(CancellationToken cancellationToken = default)
    {
        return EnsureSubscribedAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<CacheValue<T>> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        var localValue = await _local.GetAsync<T>(key, cancellationToken).NoCapture();
        if (localValue.HasValue)
            return localValue;

        var distributedValue = await _distributed.GetAsync<T>(key, cancellationToken).NoCapture();
        if (distributedValue.HasValue && _options.WriteBackToLocalOnRead)
            await _local.SetAsync(key, distributedValue.Value!, _options.LocalExpiration, cancellationToken).NoCapture();

        return distributedValue;
    }

    /// <inheritdoc />
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        ValidateExpiration(expiration);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        await _distributed.SetAsync(key, value, expiration, cancellationToken).NoCapture();
        await _local.SetAsync(key, value, ResolveLocalExpiration(expiration), cancellationToken).NoCapture();
        await PublishRemoveKeysAsync([key], cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task<bool> TryAddAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        ValidateExpiration(expiration);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        var added = await _distributed.TryAddAsync(key, value, expiration, cancellationToken).NoCapture();
        if (!added)
            return false;

        await _local.SetAsync(key, value, ResolveLocalExpiration(expiration), cancellationToken).NoCapture();
        await PublishRemoveKeysAsync([key], cancellationToken).NoCapture();
        return true;
    }

    /// <inheritdoc />
    public async Task<CacheValue<object?>> GetAsync(string key, Type valueType, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        Check.NotNull(valueType);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        var localValue = await _local.GetAsync(key, valueType, cancellationToken).NoCapture();
        if (localValue.HasValue)
            return localValue;

        var distributedValue = await _distributed.GetAsync(key, valueType, cancellationToken).NoCapture();
        if (distributedValue.HasValue && _options.WriteBackToLocalOnRead)
            await _local.SetAsync(key, distributedValue.Value, valueType, _options.LocalExpiration, cancellationToken).NoCapture();

        return distributedValue;
    }

    /// <inheritdoc />
    public async Task SetAsync(string key, object? value, Type valueType, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        Check.NotNull(valueType);
        ValidateExpiration(expiration);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        await _distributed.SetAsync(key, value, valueType, expiration, cancellationToken).NoCapture();
        await _local.SetAsync(key, value, valueType, ResolveLocalExpiration(expiration), cancellationToken).NoCapture();
        await PublishRemoveKeysAsync([key], cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        var removedDist = await _distributed.RemoveAsync(key, cancellationToken).NoCapture();
        var removedLocal = await _local.RemoveAsync(key, cancellationToken).NoCapture();
        await PublishRemoveKeysAsync([key], cancellationToken).NoCapture();
        return removedDist || removedLocal;
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        if (await _local.ExistsAsync(key, cancellationToken).NoCapture())
            return true;

        return await _distributed.ExistsAsync(key, cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, CacheValue<T>>> GetManyAsync<T>(
        IEnumerable<string> keys,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(keys);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        var uniqueKeys = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in keys)
        {
            Check.NotEmpty(key);
            if (seen.Add(key))
                uniqueKeys.Add(key);
        }

        if (uniqueKeys.Count == 0)
            return new Dictionary<string, CacheValue<T>>(StringComparer.Ordinal);

        var localResult = await _local.GetManyAsync<T>(uniqueKeys, cancellationToken).NoCapture();
        var result = new Dictionary<string, CacheValue<T>>(uniqueKeys.Count, StringComparer.Ordinal);
        List<string>? missingKeys = null;

        foreach (var key in uniqueKeys)
        {
            if (localResult.TryGetValue(key, out var val) && val.HasValue)
            {
                result[key] = val;
            }
            else
            {
                missingKeys ??= [];
                missingKeys.Add(key);
            }
        }

        if (missingKeys is null)
            return result;

        var distResult = await _distributed.GetManyAsync<T>(missingKeys, cancellationToken).NoCapture();
        List<KeyValuePair<string, T>>? toBackfill = null;

        foreach (var key in missingKeys)
        {
            var val = distResult.TryGetValue(key, out var distVal) ? distVal : CacheValue<T>.Miss;
            result[key] = val;
            if (val.HasValue && _options.WriteBackToLocalOnRead)
            {
                toBackfill ??= [];
                toBackfill.Add(new KeyValuePair<string, T>(key, val.Value!));
            }
        }

        if (toBackfill is not null)
            await _local.SetManyAsync(toBackfill, _options.LocalExpiration, cancellationToken).NoCapture();

        return result;
    }

    /// <inheritdoc />
    public async Task SetManyAsync<T>(
        IEnumerable<KeyValuePair<string, T>> items,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(items);
        ValidateExpiration(expiration);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        var entries = items as ICollection<KeyValuePair<string, T>> ?? items.ToList();
        if (entries.Count == 0)
            return;

        await _distributed.SetManyAsync(entries, expiration, cancellationToken).NoCapture();
        await _local.SetManyAsync(entries, ResolveLocalExpiration(expiration), cancellationToken).NoCapture();
        await PublishRemoveKeysAsync(entries.Select(static x => x.Key).Distinct(StringComparer.Ordinal).ToArray(), cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task<long> RemoveManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        Check.NotNull(keys);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        var uniqueKeys = keys.Distinct(StringComparer.Ordinal).ToArray();
        if (uniqueKeys.Length == 0)
            return 0;

        var removedDist = await _distributed.RemoveManyAsync(uniqueKeys, cancellationToken).NoCapture();
        var removedLocal = await _local.RemoveManyAsync(uniqueKeys, cancellationToken).NoCapture();
        await PublishRemoveKeysAsync(uniqueKeys, cancellationToken).NoCapture();
        return removedDist > removedLocal ? removedDist : removedLocal;
    }

    /// <inheritdoc />
    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        Check.NotNull(prefix);
        await EnsureSubscribedAsync(cancellationToken).NoCapture();

        if (_distributed is not IPrefixCacheBackend distPrefix)
            throw new NotSupportedException($"Distributed cache backend '{_distributed.Name}' does not support removing by prefix.");

        await distPrefix.RemoveByPrefixAsync(prefix, cancellationToken).NoCapture();

        if (_local is IPrefixCacheBackend localPrefix)
            await localPrefix.RemoveByPrefixAsync(prefix, cancellationToken).NoCapture();

        await PublishRemoveByPrefixAsync(prefix, cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Interlocked.Exchange(ref _disposed, 1);
    }

    /// <inheritdoc />
    public ValueTask DisposeAsync()
    {
        Interlocked.Exchange(ref _disposed, 1);
        return default;
    }

    private TimeSpan ResolveLocalExpiration(TimeSpan? expiration)
    {
        return expiration is { } exp && exp < _options.LocalExpiration
            ? exp
            : _options.LocalExpiration;
    }

    private Task EnsureSubscribedAsync(CancellationToken cancellationToken)
    {
        if (_backplane is null || _subscribed)
            return Task.CompletedTask;

        return EnsureSubscribedCoreAsync(cancellationToken);
    }

    private async Task EnsureSubscribedCoreAsync(CancellationToken cancellationToken)
    {
        using (await _subscribeLock.AcquireAsync(cancellationToken).ConfigureAwait(false))
        {
            if (_subscribed || _backplane is null || Volatile.Read(ref _disposed) != 0)
                return;

            try
            {
                await _backplane.SubscribeAsync(OnBackplaneMessageAsync, cancellationToken).NoCapture();
                _subscribed = true;
            }
            catch
            {
                if (_options.ThrowOnBackplaneError)
                    throw;
            }
        }
    }

    private Task PublishRemoveKeysAsync(string[] keys, CancellationToken cancellationToken)
    {
        if (_backplane is null || keys.Length == 0)
            return Task.CompletedTask;

        return PublishCoreAsync(new CacheInvalidationMessage
        {
            SenderId = _senderId,
            Kind = CacheInvalidationKind.RemoveKeys,
            Keys = keys,
        }, cancellationToken);
    }

    private Task PublishRemoveByPrefixAsync(string prefix, CancellationToken cancellationToken)
    {
        if (_backplane is null)
            return Task.CompletedTask;

        return PublishCoreAsync(new CacheInvalidationMessage
        {
            SenderId = _senderId,
            Kind = CacheInvalidationKind.RemoveByPrefix,
            Prefix = prefix,
        }, cancellationToken);
    }

    private async Task PublishCoreAsync(CacheInvalidationMessage message, CancellationToken cancellationToken)
    {
        try
        {
            await _backplane!.PublishAsync(message, cancellationToken).NoCapture();
        }
        catch
        {
            if (_options.ThrowOnBackplaneError)
                throw;
        }
    }

    private async Task OnBackplaneMessageAsync(CacheInvalidationMessage message)
    {
        if (Volatile.Read(ref _disposed) != 0)
            return;

        if (string.Equals(message.SenderId, _senderId, StringComparison.Ordinal))
            return;

        switch (message.Kind)
        {
            case CacheInvalidationKind.RemoveKeys when message.Keys.Length > 0:
                await _local.RemoveManyAsync(message.Keys).NoCapture();
                break;

            case CacheInvalidationKind.RemoveByPrefix when message.Prefix is not null && _local is IPrefixCacheBackend localPrefix:
                await localPrefix.RemoveByPrefixAsync(message.Prefix).NoCapture();
                break;
        }
    }

    private static void ValidateExpiration(TimeSpan? expiration)
    {
        if (expiration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(expiration), expiration, "Expiration must be greater than TimeSpan.Zero.");
    }
}
