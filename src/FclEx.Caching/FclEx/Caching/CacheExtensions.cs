namespace FclEx.Caching;

/// <summary>
/// Convenience and fault-tolerant extension methods for <see cref="ICache"/>, <see cref="ICache{T}"/>, and <see cref="ISyncCache{T}"/>.
/// </summary>
public static class CacheExtensions
{
    /// <summary>
    /// Gets the cached value for <paramref name="key"/>, or invokes <paramref name="factory"/> to compute and cache it on a miss.
    /// </summary>
    public static Task<T> GetOrCreateAsync<T>(
        this ICache<T> cache,
        string key,
        Func<CancellationToken, Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(cache);
        Check.NotNull(factory);
        return cache.GetOrCreateAsync(key, (_, ct) => factory(ct), options, cancellationToken);
    }

    /// <summary>
    /// Gets the cached value for <paramref name="key"/>, or invokes <paramref name="factory"/> to compute and cache it on a miss.
    /// </summary>
    public static Task<T> GetOrCreateAsync<T>(
        this ICache<T> cache,
        string key,
        Func<Task<T>> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(cache);
        Check.NotNull(factory);
        return cache.GetOrCreateAsync(key, (_, _) => factory(), options, cancellationToken);
    }

    /// <summary>
    /// Gets the cached value for <paramref name="key"/>, or invokes synchronous <paramref name="factory"/> to compute and cache it on a miss.
    /// </summary>
    public static Task<T> GetOrCreateAsync<T>(
        this ICache<T> cache,
        string key,
        Func<string, T> factory,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(cache);
        Check.NotNull(factory);
        return cache.GetOrCreateAsync(key, (k, _) => Task.FromResult(factory(k)), options, cancellationToken);
    }

    /// <summary>
    /// Gets the cached value for <paramref name="key"/>, or returns <paramref name="defaultValue"/> on a cache miss.
    /// </summary>
    public static async Task<T> GetOrDefaultAsync<T>(
        this ICache<T> cache,
        string key,
        T defaultValue = default!,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(cache);
        var result = await cache.GetAsync(key, cancellationToken).NoCapture();
        return result.GetValueOrDefault(defaultValue);
    }

    /// <summary>
    /// Attempts to read a value from the cache, returning <see cref="CacheValue{T}.Miss"/> if the backend fails or times out.
    /// </summary>
    public static async Task<CacheValue<T>> TryGetAsync<T>(
        this ICache<T> cache,
        string key,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(cache);
        var (success, value, _, _) = await Operation.ExecuteAsync(
            t => cache.GetAsync(key, t),
            cancellationToken: cancellationToken).NoCapture();

        return success ? value : CacheValue<T>.Miss;
    }

    /// <summary>
    /// Attempts to read a runtime-typed value from the cache, returning <see cref="CacheValue{T}.Miss"/> if the backend fails or times out.
    /// </summary>
    public static async Task<CacheValue<object?>> TryGetAsync(
        this ICache cache,
        string key,
        Type valueType,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(cache);
        var (success, value, _, _) = await Operation.ExecuteAsync(
            t => cache.GetAsync(key, valueType, t),
            cancellationToken: cancellationToken).NoCapture();

        return success ? value : CacheValue<object?>.Miss;
    }

    /// <summary>
    /// Attempts to write a value to the cache, returning <see langword="false"/> if the backend fails or times out.
    /// </summary>
    public static async Task<bool> TrySetAsync<T>(
        this ICache<T> cache,
        string key,
        T value,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(cache);
        var result = await Operation.ExecuteAsync(
            t => cache.SetAsync(key, value, options, t),
            cancellationToken: cancellationToken).NoCapture();

        return result.IsSuccess;
    }

    /// <summary>
    /// Attempts to write a runtime-typed value to the cache, returning <see langword="false"/> if the backend fails or times out.
    /// </summary>
    public static async Task<bool> TrySetAsync(
        this ICache cache,
        string key,
        object? value,
        Type valueType,
        CacheEntryOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(cache);
        var result = await Operation.ExecuteAsync(
            t => cache.SetAsync(key, value, valueType, options, t),
            cancellationToken: cancellationToken).NoCapture();

        return result.IsSuccess;
    }

    /// <summary>
    /// Synchronously attempts to read a value from a synchronous cache, returning <see langword="false"/> on miss or backend failure.
    /// </summary>
    public static bool TryGet<T>(this ISyncCache<T> cache, string key, [MaybeNullWhen(false)] out T value)
    {
        Check.NotNull(cache);
        value = default;
        var (success, result, _, _) = Operation.Execute(() => cache.Get(key));
        if (!success || !result.HasValue)
            return false;

        value = result.Value!;
        return true;
    }

    /// <summary>
    /// Synchronously attempts to write a value to a synchronous cache, returning <see langword="false"/> on backend failure.
    /// </summary>
    public static bool TrySet<T>(this ISyncCache<T> cache, string key, T value, CacheEntryOptions? options = null)
    {
        Check.NotNull(cache);
        var result = Operation.Execute(() => cache.Set(key, value, options));
        return result.IsSuccess;
    }
}
