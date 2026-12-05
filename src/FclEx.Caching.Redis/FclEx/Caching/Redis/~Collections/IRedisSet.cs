namespace FclEx.Caching.Redis;

/// <summary>
/// Non-generic contract for Redis Set operations that do not depend on the element value type.
/// </summary>
public interface IRedisSet : IRedisCollection
{
    /// <summary>Returns the number of elements in the set (<c>SCARD</c>).</summary>
    Task<long> SCardAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Strongly typed Redis Set wrapper storing serialized elements of type <typeparamref name="T"/>.
/// </summary>
public interface IRedisSet<T> : IRedisSet, IRedisCollection<T>
{
    /// <summary>Adds a single member to the set (<c>SADD</c>). Returns <see langword="true"/> if the member was newly added.</summary>
    Task<bool> SAddAsync(T value, CancellationToken cancellationToken = default);

    /// <summary>Adds multiple members to the set (<c>SADD</c>). Returns the number of newly added members.</summary>
    Task<long> SAddAsync(IEnumerable<T> values, CancellationToken cancellationToken = default);

    /// <summary>Determines whether <paramref name="value"/> is a member of the set (<c>SISMEMBER</c>).</summary>
    Task<bool> SIsMemberAsync(T value, CancellationToken cancellationToken = default);

    /// <summary>Returns all members of the set (<c>SMEMBERS</c>).</summary>
    Task<IReadOnlyList<T>> SMembersAsync(CancellationToken cancellationToken = default);

    /// <summary>Removes and returns a random member from the set (<c>SPOP</c>).</summary>
    Task<CacheValue<T>> SPopAsync(CancellationToken cancellationToken = default);

    /// <summary>Returns one or more random members from the set without removing them (<c>SRANDMEMBER</c>).</summary>
    Task<IReadOnlyList<T>> SRandMemberAsync(long count = 1, CancellationToken cancellationToken = default);

    /// <summary>Removes a single member from the set (<c>SREM</c>).</summary>
    Task<bool> SRemAsync(T value, CancellationToken cancellationToken = default);

    /// <summary>Removes the specified members from the set (<c>SREM</c>). Does nothing and returns 0 when <paramref name="values"/> is empty.</summary>
    Task<long> SRemAsync(IEnumerable<T> values, CancellationToken cancellationToken = default);
}
