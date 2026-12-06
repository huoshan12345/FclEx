namespace FclEx.Caching;

public class CacheTests : CachingTests
{
    public sealed record SampleModel(int Id, string Name);

    [Fact]
    public async Task Basic_Async_Test()
    {
        const string name = nameof(Basic_Async_Test);
        const string key = "KeyA";
        var cache = CacheManager.GetCache<string>(name);

        var receivedKey = string.Empty;
        var created = await cache.GetOrCreateAsync(key, (k, _) =>
        {
            receivedKey = k;
            return Task.FromResult("value-a");
        });
        Assert.Equal("value-a", created);
        Assert.Equal(key, receivedKey);

        var hit = await cache.GetAsync(key);
        Assert.True(hit.HasValue);
        Assert.Equal("value-a", hit.Value);
        Assert.True(await cache.ExistsAsync(key));

        Assert.False(await cache.TryAddAsync(key, "other"));
        Assert.True(await cache.TryAddAsync("KeyB", "value-b"));

        Assert.True(await cache.RemoveAsync(key));
        Assert.False(await cache.RemoveAsync(key));

        var miss = await cache.GetAsync(key);
        Assert.False(miss.HasValue);

        await cache.ClearAsync();
        Assert.False(await cache.ExistsAsync("KeyB"));
    }

    [Fact]
    public void SyncCache_MemoryBackend_Test()
    {
        const string name = nameof(SyncCache_MemoryBackend_Test);
        var cache = CacheManager.GetSyncCache<string>(name);

        var receivedKey = string.Empty;
        var value = cache.GetOrCreate("Item1", k =>
        {
            receivedKey = k;
            return "hello";
        });
        Assert.Equal("hello", value);
        Assert.Equal("Item1", receivedKey);

        var hit = cache.Get("Item1");
        Assert.True(hit.HasValue);
        Assert.Equal("hello", hit.Value);
        Assert.True(cache.TryGet("Item1", out var outVal));
        Assert.Equal("hello", outVal);

        Assert.False(cache.TryAdd("Item1", "new"));
        Assert.True(cache.Remove("Item1"));
        Assert.False(cache.Get("Item1").HasValue);
    }

    [Fact]
    public async Task GetOrCreateAsync_SingleFlight_CoalescesConcurrentCalls()
    {
        const string name = nameof(GetOrCreateAsync_SingleFlight_CoalescesConcurrentCalls);
        var cache = CacheManager.GetCache<int>(name);
        await cache.ClearAsync();

        var invocations = 0;
        var tasks = Enumerable.Range(0, 16)
            .Select(_ => cache.GetOrCreateAsync("shared-key", async (_, ct) =>
            {
                Interlocked.Increment(ref invocations);
                await Task.Delay(50, ct);
                return 42;
            }))
            .ToArray();

        var results = await Task.WhenAll(tasks);
        Assert.All(results, r => Assert.Equal(42, r));
        Assert.Equal(1, invocations);
    }

    [Fact]
    public async Task GetOrCreateAsync_FactoryThrows_DoesNotDeadlockSubsequentCalls()
    {
        const string name = nameof(GetOrCreateAsync_FactoryThrows_DoesNotDeadlockSubsequentCalls);
        var cache = CacheManager.GetCache<string>(name);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            cache.GetOrCreateAsync("err-key", (_, _) => Task.FromException<string>(new InvalidOperationException("boom"))));

        var recovered = await cache.GetOrCreateAsync("err-key", (_, _) => Task.FromResult("ok"));
        Assert.Equal("ok", recovered);
    }

    [Fact]
    public async Task NullCaching_Policy_Test()
    {
        var services = new ServiceCollection()
            .AddFclExCaching(caching =>
            {
                caching.ConfigureCache("no-nulls", c => c.CacheNullValues = false);
                caching.ConfigureCache("allow-nulls", c => c.CacheNullValues = true);
            })
            .BuildServiceProvider();

        var manager = services.GetRequiredService<ICacheManager>();

        var noNullCache = manager.GetCache<string?>("no-nulls");
        await Assert.ThrowsAsync<ArgumentNullException>(() => noNullCache.SetAsync("k1", null));

        var calls = 0;
        var v1 = await noNullCache.GetOrCreateAsync("k2", (_, _) =>
        {
            calls++;
            return Task.FromResult<string?>(null);
        });
        var v2 = await noNullCache.GetOrCreateAsync("k2", (_, _) =>
        {
            calls++;
            return Task.FromResult<string?>(null);
        });
        Assert.Null(v1);
        Assert.Null(v2);
        Assert.Equal(2, calls);

        var allowNullCache = manager.GetCache<string?>("allow-nulls");
        var allowCalls = 0;
        var a1 = await allowNullCache.GetOrCreateAsync("k3", (_, _) =>
        {
            allowCalls++;
            return Task.FromResult<string?>(null);
        });
        var a2 = await allowNullCache.GetOrCreateAsync("k3", (_, _) =>
        {
            allowCalls++;
            return Task.FromResult<string?>(null);
        });
        Assert.Null(a1);
        Assert.Null(a2);
        Assert.Equal(1, allowCalls);

        var lookup = await allowNullCache.GetAsync("k3");
        Assert.True(lookup.HasValue);
        Assert.True(lookup.IsNull);
        Assert.Null(lookup.Value);
    }

    [Fact]
    public async Task GetManyAsync_PreservesOriginalCallerKeys()
    {
        var cache = CacheManager.GetCache<string>(nameof(GetManyAsync_PreservesOriginalCallerKeys));
        await cache.SetManyAsync(new Dictionary<string, string>
        {
            ["MixedKey1"] = "v1",
            ["MixedKey2"] = "v2",
        });

        var result = await cache.GetManyAsync(["MixedKey1", "MixedKey2", "MissingKey"]);
        Assert.True(result["MixedKey1"].HasValue);
        Assert.Equal("v1", result["MixedKey1"].Value);
        Assert.True(result["MixedKey2"].HasValue);
        Assert.Equal("v2", result["MixedKey2"].Value);
        Assert.False(result["MissingKey"].HasValue);
    }

    [Fact]
    public async Task UntypedCache_RuntimeType_Test()
    {
        var cache = CacheManager.GetCache(nameof(UntypedCache_RuntimeType_Test));
        var model = new SampleModel(7, "alpha");

        await cache.SetAsync("m1", model, typeof(SampleModel));
        var hit = await cache.GetAsync("m1", typeof(SampleModel));

        Assert.True(hit.HasValue);
        Assert.Equal(model, hit.Value);
    }

    [Fact]
    public async Task MultiBackend_Routing_Test()
    {
        var services = new ServiceCollection()
            .AddFclExCaching(caching =>
            {
                caching.ConfigureCache("secondary-cache", c => c.BackendName = "secondary");
                caching.AddMemoryBackend("secondary");
            })
            .BuildServiceProvider();

        var manager = services.GetRequiredService<ICacheManager>();
        var primary = manager.GetCache<string>("primary-cache");
        var secondary = manager.GetCache<string>("secondary-cache");

        Assert.Equal(CacheBackendNames.Memory, primary.BackendName);
        Assert.Equal("secondary", secondary.BackendName);

        await primary.SetAsync("k", "p");
        await secondary.SetAsync("k", "s");

        Assert.Equal("p", (await primary.GetAsync("k")).Value);
        Assert.Equal("s", (await secondary.GetAsync("k")).Value);

        await secondary.ClearAsync();
        Assert.True((await primary.GetAsync("k")).HasValue);
        Assert.False((await secondary.GetAsync("k")).HasValue);
    }

    [Fact]
    public void SystemTextJsonCacheSerializer_Roundtrip_And_RelaxedEscaping_Test()
    {
        var serializer = SystemTextJsonCacheSerializer.Default;
        var model = new SampleModel(1, "中文测试");

        var bytes = serializer.Serialize(model);
        var json = System.Text.Encoding.UTF8.GetString(bytes.ToArray());
        Assert.Contains("中文测试", json);

        var roundtripped = serializer.Deserialize<SampleModel>(bytes);
        Assert.Equal(model, roundtripped);

        var nullBytes = serializer.Serialize<string?>(null);
        Assert.Null(serializer.Deserialize<string?>(nullBytes));
    }

    [Fact]
    public async Task TryGetAsync_Miss_ReturnsMissWithoutThrowing()
    {
        var cache = CacheManager.GetCache<string>(nameof(TryGetAsync_Miss_ReturnsMissWithoutThrowing));
        var miss = await cache.TryGetAsync("does-not-exist");
        Assert.False(miss.HasValue);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task EmptyKey_IsAllowed_And_NullKey_Throws_Test(bool usePrefix)
    {
        var services = new ServiceCollection()
            .AddFclExCaching(caching =>
            {
                caching.ConfigureCache("empty-key-cache", c => c.UsePrefix = usePrefix);
            })
            .BuildServiceProvider();

        var manager = services.GetRequiredService<ICacheManager>();
        var cache = manager.GetSyncCache<string>("empty-key-cache");

        // Async operations with empty key
        Assert.False(await cache.ExistsAsync(string.Empty));
        var created = await cache.GetOrCreateAsync(string.Empty, (k, _) => Task.FromResult($"val:{k}"));
        Assert.Equal("val:", created);
        Assert.True(await cache.ExistsAsync(string.Empty));
        Assert.Equal("val:", (await cache.GetAsync(string.Empty)).Value);
        Assert.False(await cache.TryAddAsync(string.Empty, "other"));

        var untypedHit = await cache.GetAsync(string.Empty, typeof(string));
        Assert.True(untypedHit.HasValue);
        Assert.Equal("val:", untypedHit.Value);

        await cache.SetAsync(string.Empty, "updated", typeof(string));
        Assert.Equal("updated", (await cache.GetAsync(string.Empty)).Value);

        var many = await cache.GetManyAsync([string.Empty, "missing"]);
        Assert.Equal("updated", many[string.Empty].Value);
        Assert.False(many["missing"].HasValue);

        Assert.Equal(1, await cache.RemoveManyAsync([string.Empty]));
        Assert.False(await cache.ExistsAsync(string.Empty));

        await cache.SetManyAsync(new Dictionary<string, string> { [string.Empty] = "batch" });
        Assert.Equal("batch", (await cache.GetAsync(string.Empty)).Value);
        Assert.True(await cache.RemoveAsync(string.Empty));

        // Sync operations with empty key
        Assert.True(cache.TryAdd(string.Empty, "sync-val"));
        Assert.True(cache.Exists(string.Empty));
        Assert.Equal("sync-val", cache.Get(string.Empty).Value);
        Assert.Equal("sync-val", cache.Get(string.Empty, typeof(string)).Value);
        cache.Set(string.Empty, "sync-updated");
        Assert.Equal("sync-updated", cache.GetMany([string.Empty])[string.Empty].Value);
        Assert.True(cache.Remove(string.Empty));
        Assert.Equal("from-factory", cache.GetOrCreate(string.Empty, _ => "from-factory"));
        Assert.Equal(1, cache.RemoveMany([string.Empty]));

        // Null key still throws ArgumentNullException
        await Assert.ThrowsAsync<ArgumentNullException>(() => cache.GetAsync(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => cache.SetAsync(null!, "v"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => cache.ExistsAsync(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => cache.RemoveAsync(null!));
        Assert.Throws<ArgumentNullException>(() => cache.Get(null!));
        Assert.Throws<ArgumentNullException>(() => cache.Set(null!, "v"));
    }
}
