namespace FclEx.Caching;

/// <summary>
/// Fault-tolerant <see cref="OperationResult{T}"/> helpers on <see cref="ICacheManager"/>.
/// Cache read/write failures degrade gracefully without failing the operation, and failed factory results are never cached.
/// </summary>
public static class CacheManagerExtensions
{
    /// <summary>
    /// Attempts to retrieve a cached value for <paramref name="cacheKey"/> in <paramref name="cacheName"/>,
    /// invoking <paramref name="factory"/> on a miss and caching the value only when the factory succeeds.
    /// </summary>
    public static Task<OperationResult<T>> GetOrCreateAsync<T>(
        this ICacheManager cacheManager,
        string cacheName,
        string cacheKey,
        Func<CancellationToken, Task<OperationResult<T>>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(cacheManager);
        Check.NotNull(factory);

        return Operation.ExecuteAsync(async ct =>
        {
            var cache = cacheManager.GetCache<T>(cacheName);
            var cached = await cache.TryGetAsync(cacheKey, ct).NoCapture();
            if (cached.HasValue)
                return Operation.Success(cached.Value!);

            var result = await factory(ct).NoCapture();
            if (result.IsSuccess)
                await cache.TrySetAsync(cacheKey, result.Value!, options, ct).NoCapture();

            return result;
        }, cancellationToken: cancellationToken);
    }

    /// <inheritdoc cref="GetOrCreateAsync{T}(ICacheManager, string, string, Func{CancellationToken, Task{OperationResult{T}}}, CacheEntryOptions?, CancellationToken)" />
    public static Task<OperationResult<T>> GetOrCreateAsync<T>(
        this ICacheManager cacheManager,
        string cacheName,
        string cacheKey,
        Func<Task<OperationResult<T>>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(factory);
        return cacheManager.GetOrCreateAsync(cacheName, cacheKey, _ => factory(), options, cancellationToken);
    }

    /// <summary>
    /// Attempts to retrieve a cached value for <paramref name="cacheKey"/> in <paramref name="cacheName"/>,
    /// invoking <paramref name="factory"/> on a miss and caching its result when it completes without throwing.
    /// </summary>
    public static Task<OperationResult<T>> GetOrCreateAsync<T>(
        this ICacheManager cacheManager,
        string cacheName,
        string cacheKey,
        Func<CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(factory);
        return cacheManager.GetOrCreateAsync(
            cacheName,
            cacheKey,
            ct => Operation.ExecuteAsync(factory, cancellationToken: ct),
            options,
            cancellationToken);
    }

    /// <inheritdoc cref="GetOrCreateAsync{T}(ICacheManager, string, string, Func{CancellationToken, Task{T}}, CacheEntryOptions?, CancellationToken)" />
    public static Task<OperationResult<T>> GetOrCreateAsync<T>(
        this ICacheManager cacheManager,
        string cacheName,
        string cacheKey,
        Func<Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(factory);
        return cacheManager.GetOrCreateAsync(cacheName, cacheKey, _ => factory(), options, cancellationToken);
    }

    /// <summary>
    /// Invokes <paramref name="factory"/> and writes its value to <paramref name="cacheName"/> under <paramref name="cacheKey"/>
    /// only when the factory succeeds.
    /// </summary>
    public static Task<OperationResult<T>> SetAsync<T>(
        this ICacheManager cacheManager,
        string cacheName,
        string cacheKey,
        Func<CancellationToken, Task<OperationResult<T>>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(cacheManager);
        Check.NotNull(factory);

        return Operation.ExecuteAsync(async ct =>
        {
            var cache = cacheManager.GetCache<T>(cacheName);
            var result = await factory(ct).NoCapture();
            if (result.IsSuccess)
                await cache.TrySetAsync(cacheKey, result.Value!, options, ct).NoCapture();

            return result;
        }, cancellationToken: cancellationToken);
    }

    /// <inheritdoc cref="SetAsync{T}(ICacheManager, string, string, Func{CancellationToken, Task{OperationResult{T}}}, CacheEntryOptions?, CancellationToken)" />
    public static Task<OperationResult<T>> SetAsync<T>(
        this ICacheManager cacheManager,
        string cacheName,
        string cacheKey,
        Func<Task<OperationResult<T>>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(factory);
        return cacheManager.SetAsync(cacheName, cacheKey, _ => factory(), options, cancellationToken);
    }

    /// <summary>
    /// Invokes <paramref name="factory"/> and writes its return value to <paramref name="cacheName"/> under <paramref name="cacheKey"/>
    /// when it completes without throwing.
    /// </summary>
    public static Task<OperationResult<T>> SetAsync<T>(
        this ICacheManager cacheManager,
        string cacheName,
        string cacheKey,
        Func<CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(factory);
        return cacheManager.SetAsync(
            cacheName,
            cacheKey,
            ct => Operation.ExecuteAsync(factory, cancellationToken: ct),
            options,
            cancellationToken);
    }

    /// <inheritdoc cref="SetAsync{T}(ICacheManager, string, string, Func{CancellationToken, Task{T}}, CacheEntryOptions?, CancellationToken)" />
    public static Task<OperationResult<T>> SetAsync<T>(
        this ICacheManager cacheManager,
        string cacheName,
        string cacheKey,
        Func<Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(factory);
        return cacheManager.SetAsync(cacheName, cacheKey, _ => factory(), options, cancellationToken);
    }
}
