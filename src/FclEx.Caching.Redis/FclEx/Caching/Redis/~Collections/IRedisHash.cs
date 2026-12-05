namespace FclEx.Caching.Redis;

/// <summary>
/// Non-generic contract for Redis Hash operations that do not depend on the element value type.
/// </summary>
public interface IRedisHash : IRedisCollection
{
    /// <summary>Checks whether <paramref name="field"/> exists in the hash (<c>HEXISTS</c>).</summary>
    Task<bool> HExistsAsync(string field, CancellationToken cancellationToken = default);

    /// <summary>Deletes a single field from the hash (<c>HDEL</c>).</summary>
    Task<bool> HDelAsync(string field, CancellationToken cancellationToken = default);

    /// <summary>Deletes the specified fields from the hash (<c>HDEL</c>). Does nothing and returns 0 when <paramref name="fields"/> is empty.</summary>
    Task<long> HDelAsync(IEnumerable<string> fields, CancellationToken cancellationToken = default);

    /// <summary>Increments the integer stored at <paramref name="field"/> by <paramref name="value"/> (<c>HINCRBY</c>).</summary>
    Task<long> HIncrByAsync(string field, long value = 1, CancellationToken cancellationToken = default);

    /// <summary>Increments the floating-point number stored at <paramref name="field"/> by <paramref name="value"/> (<c>HINCRBYFLOAT</c>).</summary>
    Task<double> HIncrByFloatAsync(string field, double value = 1, CancellationToken cancellationToken = default);

    /// <summary>Returns all field names in the hash (<c>HKEYS</c>).</summary>
    Task<IReadOnlyList<string>> HKeysAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the number of fields contained in the hash (<c>HLEN</c>).</summary>
    Task<long> HLenAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Strongly typed Redis Hash wrapper storing serialized values of type <typeparamref name="T"/>.
/// </summary>
public interface IRedisHash<T> : IRedisHash, IRedisCollection<T>
{
    /// <summary>Gets the value associated with <paramref name="field"/> (<c>HGET</c>).</summary>
    Task<CacheValue<T>> HGetAsync(string field, CancellationToken cancellationToken = default);

    /// <summary>Sets <paramref name="field"/> to <paramref name="value"/> (<c>HSET</c>). Returns <see langword="true"/> if the field is new.</summary>
    Task<bool> HSetAsync(string field, T value, CancellationToken cancellationToken = default);

    /// <summary>Sets <paramref name="field"/> to <paramref name="value"/> only if the field does not exist (<c>HSETNX</c>).</summary>
    Task<bool> HSetNXAsync(string field, T value, CancellationToken cancellationToken = default);

    /// <summary>Sets multiple fields in the hash (<c>HSET</c>/<c>HMSET</c>), optionally applying a TTL to the hash key.</summary>
    Task HMSetAsync(IEnumerable<KeyValuePair<string, T>> values, TimeSpan? expiration = null, CancellationToken cancellationToken = default);

    /// <summary>Returns all field-value pairs stored in the hash (<c>HGETALL</c>).</summary>
    Task<IReadOnlyDictionary<string, T>> HGetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns all values stored in the hash (<c>HVALS</c>).</summary>
    Task<IReadOnlyList<T>> HValsAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the values associated with the specified <paramref name="fields"/> (<c>HMGET</c>).</summary>
    Task<IReadOnlyDictionary<string, CacheValue<T>>> HMGetAsync(IEnumerable<string> fields, CancellationToken cancellationToken = default);
}
