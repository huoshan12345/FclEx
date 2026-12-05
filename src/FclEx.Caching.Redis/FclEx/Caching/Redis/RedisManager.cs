namespace FclEx.Caching.Redis;

/// <summary>
/// Default <see cref="IRedisManager"/> implementation managing named typed Redis collections.
/// </summary>
public sealed class RedisManager : IRedisManager
{
    private readonly ConcurrentDictionary<string, IRedisCollection> _collections = new(StringComparer.Ordinal);
    private readonly IRedisConnectionProvider _connectionProvider;
    private readonly ICacheSerializer _serializer;
    private readonly RedisOptions _redisOptions;
    private readonly CacheManagerOptions _managerOptions;

    /// <inheritdoc />
    public IRedisConnectionProvider ConnectionProvider => _connectionProvider;

    /// <summary>
    /// Initializes a new <see cref="RedisManager"/>.
    /// </summary>
    public RedisManager(
        IRedisConnectionProvider connectionProvider,
        ICacheSerializer serializer,
        IOptions<RedisOptions> redisOptions,
        IOptions<CacheManagerOptions> managerOptions)
    {
        _connectionProvider = Check.NotNull(connectionProvider);
        _serializer = Check.NotNull(serializer);
        _redisOptions = Check.NotNull(redisOptions).Value;
        _managerOptions = Check.NotNull(managerOptions).Value;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _collections.Clear();
    }

    /// <inheritdoc />
    public IReadOnlyList<IRedisCollection> GetAllCollections()
    {
        return _collections.Values.ToList();
    }

    /// <inheritdoc />
    public IRedisList<T> GetList<T>(string name) where T : notnull
        => GetCollection<T, IRedisList<T>>(name, RedisCollectionType.List);

    /// <inheritdoc />
    public IRedisSet<T> GetSet<T>(string name) where T : notnull
        => GetCollection<T, IRedisSet<T>>(name, RedisCollectionType.Set);

    /// <inheritdoc />
    public IRedisSortedSet<T> GetSortedSet<T>(string name) where T : notnull
        => GetCollection<T, IRedisSortedSet<T>>(name, RedisCollectionType.SortedSet);

    /// <inheritdoc />
    public IRedisHash<T> GetHash<T>(string name) where T : notnull
        => GetCollection<T, IRedisHash<T>>(name, RedisCollectionType.Hash);

    private TCol GetCollection<T, TCol>(string name, RedisCollectionType collectionType)
        where T : notnull
        where TCol : IRedisCollection<T>
    {
        Check.NotEmpty(name);
        var existing = _collections.GetOrAdd(name, k => CreateCollection<T>(k, collectionType));
        if (existing is TCol typed)
            return typed;

        var existingType = existing.GetType();
        if (existing.CollectionType != collectionType)
        {
            throw new ArgumentException(
                $"Redis collection '{name}' is registered as {existing.CollectionType}, not {collectionType}.",
                nameof(name));
        }

        var existingElementType = existingType.GenericTypeArguments.FirstOrDefault();
        throw new ArgumentException(
            $"Redis collection '{name}' has element type '{existingElementType?.ShortName()}', which does not match requested type '{typeof(T).ShortName()}'.",
            nameof(name));
    }

    private IRedisCollection<T> CreateCollection<T>(string name, RedisCollectionType type) where T : notnull
    {
        var options = ResolveCollectionOptions(name);
        return type switch
        {
            RedisCollectionType.List => new RedisList<T>(_connectionProvider, _serializer, _managerOptions, options),
            RedisCollectionType.Set => new RedisSet<T>(_connectionProvider, _serializer, _managerOptions, options),
            RedisCollectionType.SortedSet => new RedisSortedSet<T>(_connectionProvider, _serializer, _managerOptions, options),
            RedisCollectionType.Hash => new RedisHash<T>(_connectionProvider, _serializer, _managerOptions, options),
            _ => throw new ArgumentOutOfRangeException(nameof(type), type, null),
        };
    }

    private RedisCollectionOptions ResolveCollectionOptions(string name)
    {
        var options = new RedisCollectionOptions(name);
        foreach (var configurator in _redisOptions.CollectionConfigurators)
        {
            if (configurator.Name.IsNullOrEmpty() || string.Equals(configurator.Name, name, StringComparison.Ordinal))
                configurator.Action(options);
        }
        return options.Freeze();
    }
}
