namespace FclEx.Caching.Redis;

internal sealed class RedisSortedSet<T>(
    IRedisConnectionProvider connectionProvider,
    ICacheSerializer serializer,
    IReadOnlyCacheManagerOptions managerOptions,
    RedisCollectionOptions frozenOptions)
    : RedisCollection<T>(connectionProvider, serializer, managerOptions, frozenOptions), IRedisSortedSet<T>
    where T : notnull
{
    public override RedisCollectionType CollectionType => RedisCollectionType.SortedSet;

    public async Task<long> ZCardAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SortedSetLengthAsync(Key), cancellationToken).NoCapture();
    }

    public async Task<long> ZCountAsync(double min = double.NegativeInfinity, double max = double.PositiveInfinity, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SortedSetLengthAsync(Key, min, max), cancellationToken).NoCapture();
    }

    public async Task<long> ZLexCountAsync(string min, string max, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SortedSetLengthByValueAsync(Key, min, max), cancellationToken).NoCapture();
    }

    public async Task<long> ZRemRangeByScoreAsync(double min, double max, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SortedSetRemoveRangeByScoreAsync(Key, min, max), cancellationToken).NoCapture();
    }

    public async Task<bool> ZAddAsync(T member, double score, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SortedSetAddAsync(Key, SerializeValue(member), score), cancellationToken).NoCapture();
    }

    public async Task<long> ZAddAsync(IEnumerable<KeyValuePair<T, double>> members, CancellationToken cancellationToken = default)
    {
        Check.NotNull(members);
        var entries = members
            .Select(kv => new SortedSetEntry(SerializeValue(kv.Key), kv.Value))
            .ToArray();
        if (entries.Length == 0)
            return 0;

        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SortedSetAddAsync(Key, entries), cancellationToken).NoCapture();
    }

    public async Task<double> ZIncrByAsync(T member, double value = 1, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SortedSetIncrementAsync(Key, SerializeValue(member), value), cancellationToken).NoCapture();
    }

    public async Task<IReadOnlyList<T>> ZRangeAsync(long start = 0, long stop = -1, bool descending = false, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var order = descending ? Order.Descending : Order.Ascending;
        var values = await AwaitAsync(db.SortedSetRangeByRankAsync(Key, start, stop, order), cancellationToken).NoCapture();
        var result = new T[values.Length];
        for (var i = 0; i < values.Length; i++)
            result[i] = DeserializeRequired(values[i]);

        return result;
    }

    public async Task<IReadOnlyList<T>> ZRangeByScoreAsync(
        double min = double.NegativeInfinity,
        double max = double.PositiveInfinity,
        long skip = 0,
        long take = -1,
        bool descending = false,
        CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var order = descending ? Order.Descending : Order.Ascending;
        var values = await AwaitAsync(db.SortedSetRangeByScoreAsync(Key, min, max, Exclude.None, order, skip, take), cancellationToken).NoCapture();
        var result = new T[values.Length];
        for (var i = 0; i < values.Length; i++)
            result[i] = DeserializeRequired(values[i]);

        return result;
    }

    public async Task<long?> ZRankAsync(T member, bool descending = false, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var order = descending ? Order.Descending : Order.Ascending;
        return await AwaitAsync(db.SortedSetRankAsync(Key, SerializeValue(member), order), cancellationToken).NoCapture();
    }

    public async Task<bool> ZRemAsync(T member, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SortedSetRemoveAsync(Key, SerializeValue(member)), cancellationToken).NoCapture();
    }

    public async Task<long> ZRemAsync(IEnumerable<T> members, CancellationToken cancellationToken = default)
    {
        Check.NotNull(members);
        var serialized = members.Select(SerializeValue).ToArray();
        if (serialized.Length == 0)
            return 0;

        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SortedSetRemoveAsync(Key, serialized), cancellationToken).NoCapture();
    }

    public async Task<double?> ZScoreAsync(T member, CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.SortedSetScoreAsync(Key, SerializeValue(member)), cancellationToken).NoCapture();
    }
}
