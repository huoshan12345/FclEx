namespace FclEx.Caching;

/// <summary>
/// Adapts <see cref="ICacheManager"/> to <see cref="IDistributedCache"/>, supporting absolute and sliding expirations
/// via a compact single-entry envelope.
/// </summary>
public sealed class DistributedCache : IDistributedCache
{
    /// <summary>
    /// The cache namespace used to store <see cref="IDistributedCache"/> entries.
    /// </summary>
    public const string CacheName = "DistributedCache";

    private readonly Lazy<ICache<DistributedCacheEntry>> _cache;
    private ICache<DistributedCacheEntry> Cache => _cache.Value;

    /// <summary>
    /// Initializes a new <see cref="DistributedCache"/> backed by <paramref name="cacheManager"/>.
    /// </summary>
    public DistributedCache(ICacheManager cacheManager)
    {
        Check.NotNull(cacheManager);
        _cache = new Lazy<ICache<DistributedCacheEntry>>(() => cacheManager.GetCache<DistributedCacheEntry>(CacheName), isThreadSafe: true);
    }

    /// <inheritdoc />
    public byte[]? Get(string key)
    {
        Check.NotEmpty(key);
        if (Cache is ISyncCache<DistributedCacheEntry> syncCache)
        {
            var result = syncCache.Get(key);
            if (!result.HasValue || result.Value is null)
                return null;

            var entry = result.Value;
            if (entry.SlidingExpirationTicks is { } slidingTicks)
            {
                var remaining = ComputeRemainingSlidingTtl(slidingTicks, entry.AbsoluteExpirationUtcTicks, DateTimeOffset.UtcNow);
                if (remaining <= TimeSpan.Zero)
                {
                    syncCache.Remove(key);
                    return null;
                }

                syncCache.Set(key, entry, remaining);
            }

            return entry.Value;
        }

        return GetAsync(key).GetAwaiter().GetResult();
    }

    /// <inheritdoc />
    public async Task<byte[]?> GetAsync(string key, CancellationToken token = default)
    {
        Check.NotEmpty(key);
        var result = await Cache.GetAsync(key, token).NoCapture();
        if (!result.HasValue || result.Value is null)
            return null;

        var entry = result.Value;
        if (entry.SlidingExpirationTicks is { } slidingTicks)
        {
            var remaining = ComputeRemainingSlidingTtl(slidingTicks, entry.AbsoluteExpirationUtcTicks, DateTimeOffset.UtcNow);
            if (remaining <= TimeSpan.Zero)
            {
                await Cache.RemoveAsync(key, token).NoCapture();
                return null;
            }

            await Cache.SetAsync(key, entry, remaining, token).NoCapture();
        }

        return entry.Value;
    }

    /// <inheritdoc />
    public void Set(string key, byte[] value, DistributedCacheEntryOptions options)
    {
        Check.NotEmpty(key);
        Check.NotNull(value);

        var (entry, ttl, alreadyExpired) = BuildEntry(value, options, DateTimeOffset.UtcNow);
        if (Cache is ISyncCache<DistributedCacheEntry> syncCache)
        {
            if (alreadyExpired)
            {
                syncCache.Remove(key);
                return;
            }

            syncCache.Set(key, entry, ttl);
            return;
        }

        SetAsync(key, value, options).GetAwaiter().GetResult();
    }

    /// <inheritdoc />
    public async Task SetAsync(string key, byte[] value, DistributedCacheEntryOptions options, CancellationToken token = default)
    {
        Check.NotEmpty(key);
        Check.NotNull(value);

        var (entry, ttl, alreadyExpired) = BuildEntry(value, options, DateTimeOffset.UtcNow);
        if (alreadyExpired)
        {
            await Cache.RemoveAsync(key, token).NoCapture();
            return;
        }

        await Cache.SetAsync(key, entry, ttl, token).NoCapture();
    }

    /// <inheritdoc />
    public void Refresh(string key)
    {
        Check.NotEmpty(key);
        if (Cache is ISyncCache<DistributedCacheEntry> syncCache)
        {
            var result = syncCache.Get(key);
            if (!result.HasValue || result.Value is not { SlidingExpirationTicks: { } slidingTicks } entry)
                return;

            var remaining = ComputeRemainingSlidingTtl(slidingTicks, entry.AbsoluteExpirationUtcTicks, DateTimeOffset.UtcNow);
            if (remaining <= TimeSpan.Zero)
                syncCache.Remove(key);
            else
                syncCache.Set(key, entry, remaining);
            return;
        }

        RefreshAsync(key).GetAwaiter().GetResult();
    }

    /// <inheritdoc />
    public async Task RefreshAsync(string key, CancellationToken token = default)
    {
        Check.NotEmpty(key);
        var result = await Cache.GetAsync(key, token).NoCapture();
        if (!result.HasValue || result.Value is not { SlidingExpirationTicks: { } slidingTicks } entry)
            return;

        var remaining = ComputeRemainingSlidingTtl(slidingTicks, entry.AbsoluteExpirationUtcTicks, DateTimeOffset.UtcNow);
        if (remaining <= TimeSpan.Zero)
            await Cache.RemoveAsync(key, token).NoCapture();
        else
            await Cache.SetAsync(key, entry, remaining, token).NoCapture();
    }

    /// <inheritdoc />
    public void Remove(string key)
    {
        Check.NotEmpty(key);
        if (Cache is ISyncCache<DistributedCacheEntry> syncCache)
        {
            syncCache.Remove(key);
            return;
        }

        RemoveAsync(key).GetAwaiter().GetResult();
    }

    /// <inheritdoc />
    public Task RemoveAsync(string key, CancellationToken token = default)
    {
        Check.NotEmpty(key);
        return Cache.RemoveAsync(key, token);
    }

    private static (DistributedCacheEntry Entry, TimeSpan? Ttl, bool AlreadyExpired) BuildEntry(
        byte[] value,
        DistributedCacheEntryOptions? options,
        DateTimeOffset now)
    {
        long? absoluteUtcTicks = null;
        TimeSpan? absoluteRemaining = null;
        if (options?.AbsoluteExpiration is { } absolute)
        {
            absoluteUtcTicks = absolute.UtcTicks;
            absoluteRemaining = absolute - now;
        }
        else if (options?.AbsoluteExpirationRelativeToNow is { } relative)
        {
            absoluteUtcTicks = (now + relative).UtcTicks;
            absoluteRemaining = relative;
        }

        var sliding = options?.SlidingExpiration;
        long? slidingTicks = sliding?.Ticks;

        TimeSpan? effectiveTtl;
        if (sliding is { } s && absoluteRemaining is { } a)
            effectiveTtl = s < a ? s : a;
        else
            effectiveTtl = sliding ?? absoluteRemaining;

        var entry = new DistributedCacheEntry
        {
            Value = value,
            SlidingExpirationTicks = slidingTicks,
            AbsoluteExpirationUtcTicks = absoluteUtcTicks,
        };

        return (entry, effectiveTtl, effectiveTtl <= TimeSpan.Zero);
    }

    private static TimeSpan ComputeRemainingSlidingTtl(long slidingTicks, long? absoluteUtcTicks, DateTimeOffset now)
    {
        var sliding = TimeSpan.FromTicks(slidingTicks);
        if (absoluteUtcTicks is not { } absTicks)
            return sliding;

        var absRemaining = new DateTimeOffset(absTicks, TimeSpan.Zero) - now;
        return absRemaining < sliding ? absRemaining : sliding;
    }

    internal sealed class DistributedCacheEntry
    {
        public byte[] Value { get; init; } = [];
        public long? SlidingExpirationTicks { get; init; }
        public long? AbsoluteExpirationUtcTicks { get; init; }
    }
}
