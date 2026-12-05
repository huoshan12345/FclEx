namespace FclEx.Caching.Redis;

internal sealed class RedisHash<T>(
    IRedisConnectionProvider connectionProvider,
    ICacheSerializer serializer,
    IReadOnlyCacheManagerOptions managerOptions,
    RedisCollectionOptions frozenOptions)
    : RedisCollection<T>(connectionProvider, serializer, managerOptions, frozenOptions), IRedisHash<T>
{
    public override RedisCollectionType CollectionType => RedisCollectionType.Hash;

    public async Task<bool> HExistsAsync(string field, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(field);
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.HashExistsAsync(Key, field), cancellationToken).NoCapture();
    }

    public async Task<bool> HDelAsync(string field, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(field);
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.HashDeleteAsync(Key, field), cancellationToken).NoCapture();
    }

    public async Task<long> HDelAsync(IEnumerable<string> fields, CancellationToken cancellationToken = default)
    {
        Check.NotNull(fields);
        var redisFields = fields.Select(static f => (RedisValue)Check.NotEmpty(f)).ToArray();
        if (redisFields.Length == 0)
            return 0;

        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.HashDeleteAsync(Key, redisFields), cancellationToken).NoCapture();
    }

    public async Task<long> HIncrByAsync(string field, long value = 1, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(field);
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.HashIncrementAsync(Key, field, value), cancellationToken).NoCapture();
    }

    public async Task<double> HIncrByFloatAsync(string field, double value = 1, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(field);
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.HashIncrementAsync(Key, field, value), cancellationToken).NoCapture();
    }

    public async Task<IReadOnlyList<string>> HKeysAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var keys = await AwaitAsync(db.HashKeysAsync(Key), cancellationToken).NoCapture();
        var result = new string[keys.Length];
        for (var i = 0; i < keys.Length; i++)
            result[i] = keys[i].ToString();

        return result;
    }

    public async Task<long> HLenAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.HashLengthAsync(Key), cancellationToken).NoCapture();
    }

    public async Task<CacheValue<T>> HGetAsync(string field, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(field);
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var value = await AwaitAsync(db.HashGetAsync(Key, field), cancellationToken).NoCapture();
        return DeserializeValue(value);
    }

    public async Task<bool> HSetAsync(string field, T value, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(field);
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.HashSetAsync(Key, field, SerializeValue(value)), cancellationToken).NoCapture();
    }

    public async Task<bool> HSetNXAsync(string field, T value, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(field);
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        return await AwaitAsync(db.HashSetAsync(Key, field, SerializeValue(value), When.NotExists), cancellationToken).NoCapture();
    }

    public async Task HMSetAsync(IEnumerable<KeyValuePair<string, T>> values, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        Check.NotNull(values);
        if (expiration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(expiration), expiration, "Expiration must be greater than TimeSpan.Zero.");

        var entries = values
            .Select(kv => new HashEntry(Check.NotEmpty(kv.Key), SerializeValue(kv.Value)))
            .ToArray();
        if (entries.Length == 0)
            return;

        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        await AwaitAsync(db.HashSetAsync(Key, entries), cancellationToken).NoCapture();

        var ttl = expiration ?? Options.DefaultExpiration;
        if (ttl is { } resolvedTtl)
            await AwaitAsync(db.KeyExpireAsync(Key, resolvedTtl), cancellationToken).NoCapture();
    }

    public async Task<IReadOnlyDictionary<string, T>> HGetAllAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var entries = await AwaitAsync(db.HashGetAllAsync(Key), cancellationToken).NoCapture();
        var result = new Dictionary<string, T>(entries.Length, StringComparer.Ordinal);
        foreach (var entry in entries)
            result[entry.Name.ToString()] = DeserializeRequired(entry.Value);

        return result;
    }

    public async Task<IReadOnlyList<T>> HValsAsync(CancellationToken cancellationToken = default)
    {
        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var values = await AwaitAsync(db.HashValuesAsync(Key), cancellationToken).NoCapture();
        var result = new T[values.Length];
        for (var i = 0; i < values.Length; i++)
            result[i] = DeserializeRequired(values[i]);

        return result;
    }

    public async Task<IReadOnlyDictionary<string, CacheValue<T>>> HMGetAsync(IEnumerable<string> fields, CancellationToken cancellationToken = default)
    {
        Check.NotNull(fields);
        var uniqueFields = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var field in fields)
        {
            Check.NotEmpty(field);
            if (seen.Add(field))
                uniqueFields.Add(field);
        }

        var result = new Dictionary<string, CacheValue<T>>(uniqueFields.Count, StringComparer.Ordinal);
        if (uniqueFields.Count == 0)
            return result;

        var redisFields = new RedisValue[uniqueFields.Count];
        for (var i = 0; i < uniqueFields.Count; i++)
            redisFields[i] = uniqueFields[i];

        var db = await GetDatabaseAsync(cancellationToken).NoCapture();
        var values = await AwaitAsync(db.HashGetAsync(Key, redisFields), cancellationToken).NoCapture();
        for (var i = 0; i < uniqueFields.Count; i++)
            result[uniqueFields[i]] = DeserializeValue(values[i]);

        return result;
    }
}
