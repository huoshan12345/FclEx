namespace FclEx.Caching.Redis;

/// <summary>
/// Manages named typed Redis collection wrappers (List, Set, SortedSet, Hash) and exposes the underlying <see cref="IRedisConnectionProvider"/>.
/// </summary>
public interface IRedisManager : IDisposable
{
    /// <summary>
    /// Gets the connection provider backing collections created by this manager.
    /// </summary>
    IRedisConnectionProvider ConnectionProvider { get; }

    /// <summary>
    /// Returns a snapshot of all typed Redis collections created by this manager.
    /// </summary>
    IReadOnlyList<IRedisCollection> GetAllCollections();

    /// <summary>
    /// Gets or creates a typed Redis List wrapper with the given <paramref name="name"/>.
    /// </summary>
    IRedisList<T> GetList<T>(string name) where T : notnull;

    /// <summary>
    /// Gets or creates a typed Redis Set wrapper with the given <paramref name="name"/>.
    /// </summary>
    IRedisSet<T> GetSet<T>(string name) where T : notnull;

    /// <summary>
    /// Gets or creates a typed Redis Hash wrapper with the given <paramref name="name"/>.
    /// </summary>
    IRedisHash<T> GetHash<T>(string name) where T : notnull;

    /// <summary>
    /// Gets or creates a typed Redis Sorted Set wrapper with the given <paramref name="name"/>.
    /// </summary>
    IRedisSortedSet<T> GetSortedSet<T>(string name) where T : notnull;
}
