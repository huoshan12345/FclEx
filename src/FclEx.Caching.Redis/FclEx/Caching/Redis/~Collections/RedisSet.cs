namespace FclEx.Caching.Redis;

internal sealed class RedisSet<T>(
    IRedisConnectionProvider connectionProvider,
    ICacheSerializer serializer,
    IReadOnlyCacheManagerOptions managerOptions,
    RedisCollectionOptions frozenOptions)
    : RedisCollection<T>(connectionProvider, serializer, managerOptions, frozenOptions), IRedisSet<T>
{
    public override RedisCollectionType CollectionType => RedisCollectionType.Set;

    public async Task<long> SCardAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SetLengthAsync(Key), cancellationToken).NoCapture();
    }

    public async Task<bool> SAddAsync(T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SetAddAsync(Key, SerializeValue(value)), cancellationToken).NoCapture();
    }

    public async Task<long> SAddAsync(IEnumerable<T> values, CancellationToken cancellationToken = default)
    {
        Check.NotNull(values);
        var serialized = values.Select(SerializeValue).ToArray();
        if (serialized.Length == 0)
            return 0;

        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SetAddAsync(Key, serialized), cancellationToken).NoCapture();
    }

    public async Task<bool> SIsMemberAsync(T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SetContainsAsync(Key, SerializeValue(value)), cancellationToken).NoCapture();
    }

    public async Task<IReadOnlyList<T>> SMembersAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var members = await AwaitAsync(db.SetMembersAsync(Key), cancellationToken).NoCapture();
        var result = new T[members.Length];
        for (var i = 0; i < members.Length; i++)
            result[i] = DeserializeRequired(members[i]);

        return result;
    }

    public async Task<CacheValue<T>> SPopAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var value = await AwaitAsync(db.SetPopAsync(Key), cancellationToken).NoCapture();
        return DeserializeValue(value);
    }

    public async Task<IReadOnlyList<T>> SRandMemberAsync(long count = 1, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var members = await AwaitAsync(db.SetRandomMembersAsync(Key, count), cancellationToken).NoCapture();
        var result = new T[members.Length];
        for (var i = 0; i < members.Length; i++)
            result[i] = DeserializeRequired(members[i]);

        return result;
    }

    public async Task<bool> SRemAsync(T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SetRemoveAsync(Key, SerializeValue(value)), cancellationToken).NoCapture();
    }

    public async Task<long> SRemAsync(IEnumerable<T> values, CancellationToken cancellationToken = default)
    {
        Check.NotNull(values);
        var serialized = values.Select(SerializeValue).ToArray();
        if (serialized.Length == 0)
            return 0;

        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SetRemoveAsync(Key, serialized), cancellationToken).NoCapture();
    }
}
