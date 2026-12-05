namespace FclEx.Caching.Redis;

internal abstract class RedisCollection<T> : IRedisCollection<T>
{
    protected readonly IRedisConnectionProvider ConnectionProvider;
    protected readonly ICacheSerializer Serializer;
    protected readonly IReadOnlyCacheManagerOptions ManagerOptions;
    protected readonly RedisCollectionOptions Options;

    public TimeSpan DefaultExpiration => Options.DefaultExpiration ?? ManagerOptions.DefaultExpiration;
    public string Name => Options.Name;
    public string Key { get; }
    public abstract RedisCollectionType CollectionType { get; }

    protected RedisCollection(
        IRedisConnectionProvider connectionProvider,
        ICacheSerializer serializer,
        IReadOnlyCacheManagerOptions managerOptions,
        RedisCollectionOptions frozenOptions)
    {
        ConnectionProvider = Check.NotNull(connectionProvider);
        Serializer = Check.NotNull(serializer);
        ManagerOptions = Check.NotNull(managerOptions);
        Options = Check.NotNull(frozenOptions);
        Key = BuildKey(frozenOptions, managerOptions);
    }

    private static string BuildKey(RedisCollectionOptions options, IReadOnlyCacheManagerOptions managerOptions)
    {
        var key = options.Name;
        if (options.UseGlobalPrefix)
            key = managerOptions.GlobalPrefix + managerOptions.Separator + key;

        if (options.OnlyUseLowerCase)
            key = key.ToLowerInvariant();

        return key;
    }

    protected Task<IDatabase> GetDatabaseAsync(CancellationToken cancellationToken)
        => ConnectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken);

    protected RedisValue SerializeValue(T value) => Serializer.Serialize(value);

    protected CacheValue<T> DeserializeValue(RedisValue value)
    {
        return value.IsNull
            ? CacheValue<T>.Miss
            : CacheValue<T>.Hit(Serializer.Deserialize<T>((ReadOnlyMemory<byte>)value)!);
    }

    protected T DeserializeRequired(RedisValue value)
    {
        return Serializer.Deserialize<T>((ReadOnlyMemory<byte>)value)!;
    }

    protected static Task<TResult> AwaitAsync<TResult>(Task<TResult> task, CancellationToken cancellationToken)
        => cancellationToken.CanBeCanceled ? task.WaitAsync(cancellationToken) : task;

    protected static Task AwaitAsync(Task task, CancellationToken cancellationToken)
        => cancellationToken.CanBeCanceled ? task.WaitAsync(cancellationToken) : task;

    public async Task<bool> KeyExistsAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.KeyExistsAsync(Key), cancellationToken).NoCapture();
    }

    public async Task<bool> KeyDeleteAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.KeyDeleteAsync(Key), cancellationToken).NoCapture();
    }

    public async Task<bool> KeyExpireAsync(TimeSpan? expiration, CancellationToken cancellationToken = default)
    {
        if (expiration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(expiration), expiration, "Expiration must be greater than TimeSpan.Zero.");

        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.KeyExpireAsync(Key, expiration), cancellationToken).NoCapture();
    }

    public async Task<TimeSpan?> KeyTimeToLiveAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.KeyTimeToLiveAsync(Key), cancellationToken).NoCapture();
    }
}
