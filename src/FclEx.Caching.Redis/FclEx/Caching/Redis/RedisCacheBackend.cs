namespace FclEx.Caching.Redis;

/// <summary>
/// Asynchronous Redis <see cref="ICacheBackend"/> implemented directly on top of <see cref="StackExchange.Redis"/>.
/// Stores values as serialized UTF-8/binary Redis strings with native TTL and supports prefix-based removal via <c>SCAN</c>.
/// </summary>
public sealed class RedisCacheBackend : IPrefixCacheBackend
{
    private const int ScanPageSize = 256;

    private readonly IRedisConnectionProvider _connectionProvider;
    private readonly ICacheSerializer _serializer;

    /// <inheritdoc />
    public string Name { get; }

    /// <inheritdoc />
    public bool IsDistributed => true;

    /// <summary>
    /// Initializes a new <see cref="RedisCacheBackend"/>.
    /// </summary>
    public RedisCacheBackend(
        IRedisConnectionProvider connectionProvider,
        ICacheSerializer serializer,
        string name = RedisBackendNames.Redis)
    {
        _connectionProvider = Check.NotNull(connectionProvider);
        _serializer = Check.NotNull(serializer);
        Name = Check.NotEmpty(name);
    }

    /// <inheritdoc />
    public async Task<CacheValue<T>> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        var db = await _connectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken).NoCapture();
        var value = await AwaitAsync(db.StringGetAsync(key), cancellationToken).NoCapture();
        return Deserialize<T>(value);
    }

    /// <inheritdoc />
    public async Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        ValidateExpiration(expiration);

        var db = await _connectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken).NoCapture();
        var payload = Serialize(value);
        await AwaitAsync(db.StringSetAsync(key, payload, ToExpiration(expiration)), cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task<bool> TryAddAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        ValidateExpiration(expiration);

        var db = await _connectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken).NoCapture();
        var payload = Serialize(value);
        return await AwaitAsync(db.StringSetAsync(key, payload, ToExpiration(expiration), When.NotExists), cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task<CacheValue<object?>> GetAsync(string key, Type valueType, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        Check.NotNull(valueType);

        var db = await _connectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken).NoCapture();
        var value = await AwaitAsync(db.StringGetAsync(key), cancellationToken).NoCapture();
        return value.IsNull
            ? CacheValue<object?>.Miss
            : CacheValue<object?>.Hit(_serializer.Deserialize((ReadOnlyMemory<byte>)value, valueType));
    }

    /// <inheritdoc />
    public async Task SetAsync(string key, object? value, Type valueType, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        Check.NotNull(valueType);
        ValidateExpiration(expiration);

        var db = await _connectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken).NoCapture();
        var payload = (RedisValue)_serializer.Serialize(value, valueType);
        await AwaitAsync(db.StringSetAsync(key, payload, ToExpiration(expiration)), cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        var db = await _connectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken).NoCapture();
        return await AwaitAsync(db.KeyDeleteAsync(key), cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default)
    {
        Check.NotEmpty(key);
        var db = await _connectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken).NoCapture();
        return await AwaitAsync(db.KeyExistsAsync(key), cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<string, CacheValue<T>>> GetManyAsync<T>(
        IEnumerable<string> keys,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(keys);

        var uniqueKeys = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in keys)
        {
            Check.NotEmpty(key);
            if (seen.Add(key))
                uniqueKeys.Add(key);
        }

        var result = new Dictionary<string, CacheValue<T>>(uniqueKeys.Count, StringComparer.Ordinal);
        if (uniqueKeys.Count == 0)
            return result;

        var db = await _connectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken).NoCapture();
        var redisKeys = new RedisKey[uniqueKeys.Count];
        for (var i = 0; i < uniqueKeys.Count; i++)
            redisKeys[i] = uniqueKeys[i];

        var values = await AwaitAsync(db.StringGetAsync(redisKeys), cancellationToken).NoCapture();
        for (var i = 0; i < uniqueKeys.Count; i++)
            result[uniqueKeys[i]] = Deserialize<T>(values[i]);

        return result;
    }

    /// <inheritdoc />
    public async Task SetManyAsync<T>(
        IEnumerable<KeyValuePair<string, T>> items,
        TimeSpan? expiration = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(items);
        ValidateExpiration(expiration);

        var entries = items as ICollection<KeyValuePair<string, T>> ?? items.ToList();
        if (entries.Count == 0)
            return;

        var db = await _connectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken).NoCapture();
        var batch = db.CreateBatch();
        var tasks = new List<Task<bool>>(entries.Count);

        foreach (var item in entries)
        {
            Check.NotEmpty(item.Key);
            tasks.Add(batch.StringSetAsync(item.Key, Serialize(item.Value), ToExpiration(expiration)));
        }

        batch.Execute();
        await AwaitAsync(Task.WhenAll(tasks), cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task<long> RemoveManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default)
    {
        Check.NotNull(keys);

        var redisKeys = new List<RedisKey>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var key in keys)
        {
            Check.NotEmpty(key);
            if (seen.Add(key))
                redisKeys.Add(key);
        }

        if (redisKeys.Count == 0)
            return 0;

        var db = await _connectionProvider.GetDatabaseAsync(cancellationToken: cancellationToken).NoCapture();
        return await AwaitAsync(db.KeyDeleteAsync(redisKeys.ToArray()), cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        Check.NotNull(prefix);

        var rawDb = _connectionProvider is RedisConnectionProvider concrete
            ? await concrete.GetRawDatabaseAsync(cancellationToken: cancellationToken).NoCapture()
            : (await _connectionProvider.GetConnectionAsync(cancellationToken).NoCapture()).GetDatabase();

        var fullPrefix = (_connectionProvider.KeyPrefix ?? string.Empty) + prefix;
        var pattern = EscapeGlob(fullPrefix) + "*";
        var masters = await _connectionProvider.GetMasterServersAsync(cancellationToken).NoCapture();

        var buffer = new List<RedisKey>(ScanPageSize);
        foreach (var server in masters)
        {
            await foreach (var key in server.KeysAsync(database: rawDb.Database, pattern: pattern, pageSize: ScanPageSize)
                .WithCancellation(cancellationToken)
                .ConfigureAwait(false))
            {
                buffer.Add(key);
                if (buffer.Count >= ScanPageSize)
                {
                    await AwaitAsync(rawDb.KeyDeleteAsync(buffer.ToArray()), cancellationToken).NoCapture();
                    buffer.Clear();
                }
            }
        }

        if (buffer.Count > 0)
        {
            await AwaitAsync(rawDb.KeyDeleteAsync(buffer.ToArray()), cancellationToken).NoCapture();
        }
    }

    private RedisValue Serialize<T>(T value) => _serializer.Serialize(value);

    private CacheValue<T> Deserialize<T>(RedisValue value)
    {
        return value.IsNull
            ? CacheValue<T>.Miss
            : CacheValue<T>.Hit(_serializer.Deserialize<T>((ReadOnlyMemory<byte>)value)!);
    }

    private static Task<TResult> AwaitAsync<TResult>(Task<TResult> task, CancellationToken cancellationToken)
    {
        return cancellationToken.CanBeCanceled ? task.WaitAsync(cancellationToken) : task;
    }

    private static Task AwaitAsync(Task task, CancellationToken cancellationToken)
    {
        return cancellationToken.CanBeCanceled ? task.WaitAsync(cancellationToken) : task;
    }

    private static Expiration ToExpiration(TimeSpan? expiration)
        => expiration is { } ttl ? ttl : Expiration.Default;

    private static void ValidateExpiration(TimeSpan? expiration)
    {
        if (expiration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(expiration), expiration, "Expiration must be greater than TimeSpan.Zero.");
    }

    private static string EscapeGlob(string value)
    {
        if (value.Length == 0)
            return value;

        StringBuilder? sb = null;
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (c is '*' or '?' or '[' or ']' or '\\')
            {
                sb ??= new StringBuilder(value.Length + 4).Append(value, 0, i);
                sb.Append('\\').Append(c);
            }
            else if (sb is not null)
            {
                sb.Append(c);
            }
        }

        return sb?.ToString() ?? value;
    }
}
