namespace FclEx.Caching.Redis;

internal sealed class RedisList<T>(
    IRedisConnectionProvider connectionProvider,
    ICacheSerializer serializer,
    IReadOnlyCacheManagerOptions managerOptions,
    RedisCollectionOptions frozenOptions)
    : RedisCollection<T>(connectionProvider, serializer, managerOptions, frozenOptions), IRedisList<T>
{
    public override RedisCollectionType CollectionType => RedisCollectionType.List;

    public async Task<long> LLenAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.ListLengthAsync(Key), cancellationToken).NoCapture();
    }

    public async Task LTrimAsync(long start, long stop, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        await AwaitAsync(db.ListTrimAsync(Key, start, stop), cancellationToken).NoCapture();
    }

    public async Task<CacheValue<T>> LIndexAsync(long index, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var value = await AwaitAsync(db.ListGetByIndexAsync(Key, index), cancellationToken).NoCapture();
        return DeserializeValue(value);
    }

    public async Task<CacheValue<T>> LPopAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var value = await AwaitAsync(db.ListLeftPopAsync(Key), cancellationToken).NoCapture();
        return DeserializeValue(value);
    }

    public async Task<CacheValue<T>> RPopAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var value = await AwaitAsync(db.ListRightPopAsync(Key), cancellationToken).NoCapture();
        return DeserializeValue(value);
    }

    public async Task<long> LPushAsync(T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.ListLeftPushAsync(Key, SerializeValue(value)), cancellationToken).NoCapture();
    }

    public async Task<long> LPushAsync(IEnumerable<T> values, CancellationToken cancellationToken = default)
    {
        Check.NotNull(values);
        var serialized = values.Select(SerializeValue).ToArray();
        if (serialized.Length == 0)
            return await LLenAsync(cancellationToken).NoCapture();

        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.ListLeftPushAsync(Key, serialized), cancellationToken).NoCapture();
    }

    public async Task<long> LPushXAsync(T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.ListLeftPushAsync(Key, SerializeValue(value), When.Exists), cancellationToken).NoCapture();
    }

    public async Task<long> RPushAsync(T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.ListRightPushAsync(Key, SerializeValue(value)), cancellationToken).NoCapture();
    }

    public async Task<long> RPushAsync(IEnumerable<T> values, CancellationToken cancellationToken = default)
    {
        Check.NotNull(values);
        var serialized = values.Select(SerializeValue).ToArray();
        if (serialized.Length == 0)
            return await LLenAsync(cancellationToken).NoCapture();

        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.ListRightPushAsync(Key, serialized), cancellationToken).NoCapture();
    }

    public async Task<long> RPushXAsync(T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.ListRightPushAsync(Key, SerializeValue(value), When.Exists), cancellationToken).NoCapture();
    }

    public async Task<IReadOnlyList<T>> LRangeAsync(long start = 0, long stop = -1, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var values = await AwaitAsync(db.ListRangeAsync(Key, start, stop), cancellationToken).NoCapture();
        var result = new T[values.Length];
        for (var i = 0; i < values.Length; i++)
            result[i] = DeserializeRequired(values[i]);

        return result;
    }

    public async Task<long> LRemAsync(long count, T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.ListRemoveAsync(Key, SerializeValue(value), count), cancellationToken).NoCapture();
    }

    public async Task LSetAsync(long index, T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        await AwaitAsync(db.ListSetByIndexAsync(Key, index, SerializeValue(value)), cancellationToken).NoCapture();
    }

    public async Task<long> LInsertBeforeAsync(T pivot, T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.ListInsertBeforeAsync(Key, SerializeValue(pivot), SerializeValue(value)), cancellationToken).NoCapture();
    }

    public async Task<long> LInsertAfterAsync(T pivot, T value, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.ListInsertAfterAsync(Key, SerializeValue(pivot), SerializeValue(value)), cancellationToken).NoCapture();
    }
}
