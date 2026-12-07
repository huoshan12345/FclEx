namespace FclEx.Caching;

public class HybridCacheBackendTests
{
    private sealed class InProcessBackplane : ICacheBackplane
    {
        private readonly List<Func<CacheInvalidationMessage, Task>> _handlers = [];

        public Task SubscribeAsync(Func<CacheInvalidationMessage, Task> handler, CancellationToken cancellationToken = default)
        {
            lock (_handlers)
                _handlers.Add(handler);
            return Task.CompletedTask;
        }

        public async Task PublishAsync(CacheInvalidationMessage message, CancellationToken cancellationToken = default)
        {
            Func<CacheInvalidationMessage, Task>[] snapshot;
            lock (_handlers)
                snapshot = _handlers.ToArray();

            foreach (var handler in snapshot)
                await handler(message);
        }

        public void Dispose() { }
        public ValueTask DisposeAsync() => default;
    }

    [Fact]
    public async Task ReadBackfillsL1_And_L1HitSkipsL2()
    {
        using var l1 = new MemoryCacheBackend("l1");
        using var l2 = new MemoryCacheBackend("l2");
        await using var hybrid = new HybridCacheBackend(l1, l2, new HybridCacheOptions
        {
            LocalExpiration = TimeSpan.FromMinutes(1),
        });

        await l2.SetAsync("k1", "from-l2", TimeSpan.FromMinutes(5));
        Assert.False(l1.Exists("k1"));

        var first = await hybrid.GetAsync<string>("k1");
        Assert.True(first.HasValue);
        Assert.Equal("from-l2", first.Value);
        Assert.True(l1.Exists("k1"));

        // Remove from L2; subsequent read should still come from L1.
        l2.Remove("k1");
        var second = await hybrid.GetAsync<string>("k1");
        Assert.True(second.HasValue);
        Assert.Equal("from-l2", second.Value);
    }

    [Fact]
    public async Task Write_CapsLocalExpiration_ToHybridOption()
    {
        using var l1 = new MemoryCacheBackend("l1");
        using var l2 = new MemoryCacheBackend("l2");
        await using var hybrid = new HybridCacheBackend(l1, l2, new HybridCacheOptions
        {
            LocalExpiration = TimeSpan.FromMilliseconds(120),
        });

        await hybrid.SetAsync("k", "val", TimeSpan.FromMinutes(5));
        Assert.True(l1.Exists("k"));
        Assert.True(l2.Exists("k"));

        await Task.Delay(200);
        Assert.False(l1.Exists("k"));
        Assert.True(l2.Exists("k"));

        // Reading again repopulates L1 from L2.
        var val = await hybrid.GetAsync<string>("k");
        Assert.True(val.HasValue);
        Assert.Equal("val", val.Value);
        Assert.True(l1.Exists("k"));
    }

    [Fact]
    public async Task GetManyAsync_MergesL1AndL2_AndBackfillsMissingKeys()
    {
        using var l1 = new MemoryCacheBackend("l1");
        using var l2 = new MemoryCacheBackend("l2");
        await using var hybrid = new HybridCacheBackend(l1, l2);

        l1.Set("k1", "v1-l1", TimeSpan.FromMinutes(1));
        l2.Set("k2", "v2-l2", TimeSpan.FromMinutes(1));

        var result = await hybrid.GetManyAsync<string>(["k1", "k2", "k3"]);
        Assert.Equal("v1-l1", result["k1"].Value);
        Assert.Equal("v2-l2", result["k2"].Value);
        Assert.False(result["k3"].HasValue);
        Assert.True(l1.Exists("k2"));
    }

    [Fact]
    public async Task TryAddAsync_UsesL2AsSourceOfTruth()
    {
        using var l1 = new MemoryCacheBackend("l1");
        using var l2 = new MemoryCacheBackend("l2");
        await using var hybrid = new HybridCacheBackend(l1, l2);

        l2.Set("existing", "original", TimeSpan.FromMinutes(1));
        Assert.False(await hybrid.TryAddAsync("existing", "new", TimeSpan.FromMinutes(1)));
        Assert.Equal("original", l2.Get<string>("existing").Value);

        Assert.True(await hybrid.TryAddAsync("fresh", "created", TimeSpan.FromMinutes(1)));
        Assert.Equal("created", l1.Get<string>("fresh").Value);
        Assert.Equal("created", l2.Get<string>("fresh").Value);
    }

    [Fact]
    public async Task Backplane_InvalidatesPeerL1_OnUpdateRemoveAndClear()
    {
        using var sharedL2 = new MemoryCacheBackend("l2");
        using var backplane = new InProcessBackplane();

        using var nodeAL1 = new MemoryCacheBackend("l1-a");
        using var nodeBL1 = new MemoryCacheBackend("l1-b");
        await using var nodeA = new HybridCacheBackend(nodeAL1, sharedL2, new HybridCacheOptions { LocalExpiration = TimeSpan.FromMinutes(5) }, backplane);
        await using var nodeB = new HybridCacheBackend(nodeBL1, sharedL2, new HybridCacheOptions { LocalExpiration = TimeSpan.FromMinutes(5) }, backplane);

        await nodeA.InitializeAsync();
        await nodeB.InitializeAsync();

        // Write from A, read into B's L1.
        await nodeA.SetAsync("ns:key1", "v1", TimeSpan.FromMinutes(5));
        Assert.Equal("v1", (await nodeB.GetAsync<string>("ns:key1")).Value);
        Assert.True(nodeAL1.Exists("ns:key1"));
        Assert.True(nodeBL1.Exists("ns:key1"));

        // Update from A -> A keeps its own L1 (ignores own SenderId), B's L1 is evicted.
        await nodeA.SetAsync("ns:key1", "v2", TimeSpan.FromMinutes(5));
        Assert.True(nodeAL1.Exists("ns:key1"));
        Assert.False(nodeBL1.Exists("ns:key1"));
        Assert.Equal("v2", (await nodeB.GetAsync<string>("ns:key1")).Value);

        // Remove from A -> B's L1 is evicted.
        await nodeA.RemoveAsync("ns:key1");
        Assert.False(nodeBL1.Exists("ns:key1"));
        Assert.False((await nodeB.GetAsync<string>("ns:key1")).HasValue);

        // Clear by prefix from A -> B's L1 entries under prefix are evicted.
        await nodeA.SetAsync("ns:a", "1", TimeSpan.FromMinutes(5));
        await nodeA.SetAsync("ns:b", "2", TimeSpan.FromMinutes(5));
        Assert.Equal("1", (await nodeB.GetAsync<string>("ns:a")).Value);
        Assert.Equal("2", (await nodeB.GetAsync<string>("ns:b")).Value);

        await nodeA.RemoveByPrefixAsync("ns:");
        Assert.False(nodeBL1.Exists("ns:a"));
        Assert.False(nodeBL1.Exists("ns:b"));
    }

    [Fact]
    public async Task DI_UseHybrid_ResolvesWithoutCircularDependency()
    {
        using var sp = new ServiceCollection()
            .AddFclExCaching(caching =>
            {
                caching.AddMemoryBackend("l2");
                caching.UseHybrid(CacheBackendNames.Memory, "l2", o => o.LocalExpiration = TimeSpan.FromSeconds(10));
            })
            .BuildServiceProvider();

        var manager = sp.GetRequiredService<ICacheManager>();
        Assert.Equal(CacheBackendNames.Hybrid, manager.DefaultBackendName);

        var cache = manager.GetCache<string>("hybrid-di-test");
        await cache.SetAsync("k", "v");
        var hit = await cache.GetAsync("k");
        Assert.True(hit.HasValue);
        Assert.Equal("v", hit.Value);
    }

    [Fact]
    public async Task EmptyKey_IsAllowed_And_NullKey_Throws_Test()
    {
        using var sharedL2 = new MemoryCacheBackend("l2");
        using var backplane = new InProcessBackplane();
        using var nodeAL1 = new MemoryCacheBackend("l1-a");
        using var nodeBL1 = new MemoryCacheBackend("l1-b");

        await using var nodeA = new HybridCacheBackend(nodeAL1, sharedL2, new HybridCacheOptions { LocalExpiration = TimeSpan.FromMinutes(5) }, backplane);
        await using var nodeB = new HybridCacheBackend(nodeBL1, sharedL2, new HybridCacheOptions { LocalExpiration = TimeSpan.FromMinutes(5) }, backplane);

        await nodeA.InitializeAsync();
        await nodeB.InitializeAsync();

        Assert.True(await nodeA.TryAddAsync(string.Empty, "v1", TimeSpan.FromMinutes(5)));
        Assert.True(await nodeB.ExistsAsync(string.Empty));
        Assert.Equal("v1", (await nodeB.GetAsync<string>(string.Empty)).Value);
        Assert.True(nodeBL1.Exists(string.Empty));

        await nodeA.SetAsync(string.Empty, "v2", TimeSpan.FromMinutes(5));
        Assert.False(nodeBL1.Exists(string.Empty));
        Assert.Equal("v2", (await nodeB.GetManyAsync<string>([string.Empty]))[string.Empty].Value);

        Assert.True(await nodeA.RemoveAsync(string.Empty));
        Assert.False(nodeBL1.Exists(string.Empty));
        Assert.False((await nodeB.GetAsync<string>(string.Empty)).HasValue);

        await Assert.ThrowsAsync<ArgumentNullException>(() => nodeA.GetAsync<string>(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nodeA.SetAsync(null!, "v", TimeSpan.FromMinutes(1)));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nodeA.ExistsAsync(null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nodeA.RemoveAsync(null!));
    }
}
