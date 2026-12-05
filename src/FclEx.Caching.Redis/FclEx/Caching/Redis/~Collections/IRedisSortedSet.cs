namespace FclEx.Caching.Redis;

/// <summary>
/// Non-generic contract for Redis Sorted Set operations that do not depend on the member value type.
/// </summary>
public interface IRedisSortedSet : IRedisCollection
{
    /// <summary>Returns the number of elements in the sorted set (<c>ZCARD</c>).</summary>
    Task<long> ZCardAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns the number of elements with scores between <paramref name="min"/> and <paramref name="max"/> inclusive (<c>ZCOUNT</c>).</summary>
    Task<long> ZCountAsync(double min = double.NegativeInfinity, double max = double.PositiveInfinity, CancellationToken cancellationToken = default);

    /// <summary>Returns the number of elements in the sorted set with a lexicographical value between <paramref name="min"/> and <paramref name="max"/> (<c>ZLEXCOUNT</c>).</summary>
    Task<long> ZLexCountAsync(string min, string max, CancellationToken cancellationToken = default);

    /// <summary>Removes all elements with scores between <paramref name="min"/> and <paramref name="max"/> inclusive (<c>ZREMRANGEBYSCORE</c>).</summary>
    Task<long> ZRemRangeByScoreAsync(double min, double max, CancellationToken cancellationToken = default);
}

/// <summary>
/// Strongly typed Redis Sorted Set wrapper storing serialized members of type <typeparamref name="T"/>.
/// </summary>
public interface IRedisSortedSet<T> : IRedisSortedSet, IRedisCollection<T> where T : notnull
{
    /// <summary>Adds or updates a single member with <paramref name="score"/> (<c>ZADD</c>). Returns <see langword="true"/> if newly added.</summary>
    Task<bool> ZAddAsync(T member, double score, CancellationToken cancellationToken = default);

    /// <summary>Adds or updates multiple members with their scores (<c>ZADD</c>). Returns the number of newly added members.</summary>
    Task<long> ZAddAsync(IEnumerable<KeyValuePair<T, double>> members, CancellationToken cancellationToken = default);

    /// <summary>Increments the score of <paramref name="member"/> by <paramref name="value"/> (<c>ZINCRBY</c>).</summary>
    Task<double> ZIncrByAsync(T member, double value = 1, CancellationToken cancellationToken = default);

    /// <summary>Returns the specified range of members ordered by rank (<c>ZRANGE</c>).</summary>
    Task<IReadOnlyList<T>> ZRangeAsync(long start = 0, long stop = -1, bool descending = false, CancellationToken cancellationToken = default);

    /// <summary>Returns members whose score falls between <paramref name="min"/> and <paramref name="max"/> inclusive (<c>ZRANGEBYSCORE</c>).</summary>
    Task<IReadOnlyList<T>> ZRangeByScoreAsync(
        double min = double.NegativeInfinity,
        double max = double.PositiveInfinity,
        long skip = 0,
        long take = -1,
        bool descending = false,
        CancellationToken cancellationToken = default);

    /// <summary>Returns the 0-based rank of <paramref name="member"/>, or <see langword="null"/> if absent (<c>ZRANK</c> / <c>ZREVRANK</c>).</summary>
    Task<long?> ZRankAsync(T member, bool descending = false, CancellationToken cancellationToken = default);

    /// <summary>Removes a single member from the sorted set (<c>ZREM</c>).</summary>
    Task<bool> ZRemAsync(T member, CancellationToken cancellationToken = default);

    /// <summary>Removes the specified members from the sorted set (<c>ZREM</c>). Does nothing and returns 0 when <paramref name="members"/> is empty.</summary>
    Task<long> ZRemAsync(IEnumerable<T> members, CancellationToken cancellationToken = default);

    /// <summary>Returns the score of <paramref name="member"/>, or <see langword="null"/> if absent (<c>ZSCORE</c>).</summary>
    Task<double?> ZScoreAsync(T member, CancellationToken cancellationToken = default);
}
