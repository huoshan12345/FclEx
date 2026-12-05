namespace FclEx.Caching.Redis;

/// <summary>
/// Non-generic contract for Redis List operations that do not depend on the element value type.
/// </summary>
public interface IRedisList : IRedisCollection
{
    /// <summary>Returns the length of the list (<c>LLEN</c>).</summary>
    Task<long> LLenAsync(CancellationToken cancellationToken = default);

    /// <summary>Trims the list so that it contains only the specified range of elements (<c>LTRIM</c>).</summary>
    Task LTrimAsync(long start, long stop, CancellationToken cancellationToken = default);
}

/// <summary>
/// Strongly typed Redis List wrapper storing serialized elements of type <typeparamref name="T"/>.
/// </summary>
public interface IRedisList<T> : IRedisList, IRedisCollection<T>
{
    /// <summary>Returns the element at <paramref name="index"/> in the list (<c>LINDEX</c>).</summary>
    Task<CacheValue<T>> LIndexAsync(long index, CancellationToken cancellationToken = default);

    /// <summary>Removes and returns the first element of the list (<c>LPOP</c>).</summary>
    Task<CacheValue<T>> LPopAsync(CancellationToken cancellationToken = default);

    /// <summary>Removes and returns the last element of the list (<c>RPOP</c>).</summary>
    Task<CacheValue<T>> RPopAsync(CancellationToken cancellationToken = default);

    /// <summary>Prepends a single element to the head of the list (<c>LPUSH</c>).</summary>
    Task<long> LPushAsync(T value, CancellationToken cancellationToken = default);

    /// <summary>Prepends multiple elements to the head of the list (<c>LPUSH</c>).</summary>
    Task<long> LPushAsync(IEnumerable<T> values, CancellationToken cancellationToken = default);

    /// <summary>Prepends an element to the head of the list only if the list already exists (<c>LPUSHX</c>).</summary>
    Task<long> LPushXAsync(T value, CancellationToken cancellationToken = default);

    /// <summary>Appends a single element to the tail of the list (<c>RPUSH</c>).</summary>
    Task<long> RPushAsync(T value, CancellationToken cancellationToken = default);

    /// <summary>Appends multiple elements to the tail of the list (<c>RPUSH</c>).</summary>
    Task<long> RPushAsync(IEnumerable<T> values, CancellationToken cancellationToken = default);

    /// <summary>Appends an element to the tail of the list only if the list already exists (<c>RPUSHX</c>).</summary>
    Task<long> RPushXAsync(T value, CancellationToken cancellationToken = default);

    /// <summary>Returns the specified range of elements from the list (<c>LRANGE</c>).</summary>
    Task<IReadOnlyList<T>> LRangeAsync(long start = 0, long stop = -1, CancellationToken cancellationToken = default);

    /// <summary>Removes occurrences of <paramref name="value"/> from the list (<c>LREM</c>).</summary>
    Task<long> LRemAsync(long count, T value, CancellationToken cancellationToken = default);

    /// <summary>Sets the list element at <paramref name="index"/> to <paramref name="value"/> (<c>LSET</c>).</summary>
    Task LSetAsync(long index, T value, CancellationToken cancellationToken = default);

    /// <summary>Inserts <paramref name="value"/> before <paramref name="pivot"/> (<c>LINSERT BEFORE</c>).</summary>
    Task<long> LInsertBeforeAsync(T pivot, T value, CancellationToken cancellationToken = default);

    /// <summary>Inserts <paramref name="value"/> after <paramref name="pivot"/> (<c>LINSERT AFTER</c>).</summary>
    Task<long> LInsertAfterAsync(T pivot, T value, CancellationToken cancellationToken = default);
}
