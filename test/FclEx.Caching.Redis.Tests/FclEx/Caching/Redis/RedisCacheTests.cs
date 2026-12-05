namespace FclEx.Caching.Redis;

public class RedisCacheTests(RedisTestsFixture fixture) : RedisTests(fixture)
{
    public record TestModel(int Id, string? Name, int Age, int? CoinCount = null);

    private async Task TestAsync<T>(string key, T value)
    {
        key = Fixture.GetCacheFullName(key);
        await RedisBackend.RemoveAsync(key, CancellationToken);

        await RedisBackend.SetAsync(key, value, TimeSpan.FromMinutes(1), CancellationToken);

        var objNew = await RedisBackend.GetAsync<T>(key, CancellationToken);
        Assert.True(objNew.HasValue);
        Assert.Equal(value, objNew.Value);
    }

    [Fact]
    public void Type_And_SyncNotSupported_Test()
    {
        Assert.IsType<RedisCacheBackend>(RedisBackend);
        Assert.IsType<SystemTextJsonCacheSerializer>(CacheSerializer);
        Assert.Equal(RedisBackendNames.Redis, CacheManager.DefaultBackendName);

        Assert.Throws<NotSupportedException>(() => CacheManager.GetSyncCache<string>("sync-not-supported"));
    }

    [RetryFact]
    public async Task Basic_Test()
    {
        var name = Fixture.GetCacheFullName(nameof(Basic_Test));

        var cache = CacheManager.GetCache<string>(name);
        await cache.RemoveAsync(name, CancellationToken);

        var created = await cache.GetOrCreateAsync(name, (k, _) => Task.FromResult(k), cancellationToken: CancellationToken);
        Assert.Equal(name, created);

        var objNew = await cache.GetAsync(name, CancellationToken);
        Assert.True(objNew.HasValue);
        Assert.Equal(name, objNew.Value);

        Assert.False(await cache.TryAddAsync(name, "other", cancellationToken: CancellationToken));

        Assert.True(await cache.RemoveAsync(name, CancellationToken));
        var objRemoved = await cache.GetAsync(name, CancellationToken);
        Assert.False(objRemoved.HasValue);
    }

    [RetryFact]
    public async Task Serializer_Test()
    {
        var array = Enumerable.Range(1, 3)
            .Select(m => new TestModel(m, m.ToString("D8"), m))
            .ToArray();

        var sep = CacheManagerOptions.Separator;
        var tasks = array.SelectMany(m => new[]
        {
            TestAsync(nameof(TestModel) + sep + m.Name, m), // class
            TestAsync(nameof(TestModel.Name) + sep + m.Name, m.Name), // string
            TestAsync(nameof(TestModel.Age) + sep + m.Age, m.Age), // int
        });

        await Task.WhenAll(tasks);
    }

    [RetryFact]
    public async Task GetManyAsync_SetManyAsync_ClearAsync_Test()
    {
        var cache = CacheManager.GetCache<string>(Fixture.GetCacheFullName(nameof(GetManyAsync_SetManyAsync_ClearAsync_Test)));
        var keys = Enumerable.Range(1, 3).Select(m => "Key" + m).ToArray();
        await cache.RemoveManyAsync(keys, CancellationToken);

        foreach (var key in keys)
        {
            var exist = await cache.ExistsAsync(key, CancellationToken);
            Assert.False(exist, () => $"The key {key} should not exist.");
        }

        await cache.SetManyAsync(
            keys.ToDictionary(k => k, k => k + k),
            TimeSpan.FromHours(1),
            CancellationToken);

        var all = await cache.GetManyAsync(keys, CancellationToken);

        foreach (var key in keys)
        {
            Assert.True(all.TryGetValue(key, out var value), () => $"keys: {all.Keys.JoinWith(" ")}, cache prefix: {cache.Prefix}");
            Assert.True(value.HasValue, () => $"The value for key {key} should have a value.");
            Assert.Equal(key + key, value.Value);
        }

        await cache.ClearAsync(CancellationToken);
        foreach (var key in keys)
            Assert.False(await cache.ExistsAsync(key, CancellationToken));
    }
}
