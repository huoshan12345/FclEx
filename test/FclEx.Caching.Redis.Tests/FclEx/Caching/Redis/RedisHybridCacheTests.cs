using Microsoft.Extensions.Configuration;

namespace FclEx.Caching.Redis;

public class RedisHybridCacheTests(RedisTestsFixture fixture) : RedisTests(fixture)
{
    private ServiceProvider CreateHybridNode(string channelName)
    {
        var config = CoreTestsFixture.Config.GetSection("Redis").Get<RedisConfig>()!;

        return new ServiceCollection()
            .AddFclExCachingWithRedisHybrid(
                redis =>
                {
                    redis.Database = Environment.Version.Major;
                    redis.ConfigureConnection(cfg =>
                    {
                        cfg.EndPoints.Add(config.Host, config.Port);
                        if (!config.UserName.IsNullOrEmpty())
                            cfg.User = config.UserName;
                        if (!config.Password.IsNullOrEmpty())
                            cfg.Password = config.Password;
                    });
                },
                hybrid => hybrid.LocalExpiration = TimeSpan.FromMinutes(5),
                backplaneChannel: channelName)
            .BuildServiceProvider();
    }

    private static async Task<bool> WaitUntilAsync(Func<Task<bool>> predicate, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var deadline = DateTimeOffset.UtcNow + timeout;
        while (DateTimeOffset.UtcNow < deadline)
        {
            if (await predicate())
                return true;

            await Task.Delay(25, cancellationToken);
        }

        return await predicate();
    }

    [RetryFact]
    public async Task TwoNodes_RedisPubSubBackplane_SynchronizesL1Invalidation()
    {
        var channel = $"fclex:test:hybrid:{Guid.NewGuid():N}";
        var cacheName = Fixture.GetCacheFullName(nameof(TwoNodes_RedisPubSubBackplane_SynchronizesL1Invalidation));

        await using var nodeA = CreateHybridNode(channel);
        await using var nodeB = CreateHybridNode(channel);

        var hybridA = nodeA.GetServices<ICacheBackend>().OfType<HybridCacheBackend>().Single();
        var hybridB = nodeB.GetServices<ICacheBackend>().OfType<HybridCacheBackend>().Single();
        await hybridA.InitializeAsync(CancellationToken);
        await hybridB.InitializeAsync(CancellationToken);

        var managerA = nodeA.GetRequiredService<ICacheManager>();
        var managerB = nodeB.GetRequiredService<ICacheManager>();
        Assert.Equal(CacheBackendNames.Hybrid, managerA.DefaultBackendName);

        var cacheA = managerA.GetCache<string>(cacheName);
        var cacheB = managerB.GetCache<string>(cacheName);
        await cacheA.ClearAsync(CancellationToken);

        // Node A writes v1; Node B reads it into its L1.
        await cacheA.SetAsync("item", "v1", TimeSpan.FromMinutes(5), CancellationToken);
        var initialB = await cacheB.GetAsync("item", CancellationToken);
        Assert.True(initialB.HasValue);
        Assert.Equal("v1", initialB.Value);

        // Node A updates to v2 -> Redis Pub/Sub invalidates Node B's L1.
        await cacheA.SetAsync("item", "v2", TimeSpan.FromMinutes(5), CancellationToken);
        var sawV2 = await WaitUntilAsync(
            async () => (await cacheB.GetAsync("item", CancellationToken)).Value == "v2",
            TimeSpan.FromSeconds(3),
            CancellationToken);
        Assert.True(sawV2, "Node B did not observe updated value after backplane invalidation.");

        // Node A removes key -> Node B sees miss.
        await cacheA.RemoveAsync("item", CancellationToken);
        var sawMiss = await WaitUntilAsync(
            async () => !(await cacheB.GetAsync("item", CancellationToken)).HasValue,
            TimeSpan.FromSeconds(3),
            CancellationToken);
        Assert.True(sawMiss, "Node B did not observe key removal after backplane invalidation.");

        // Node A writes two keys, Node B loads both into L1, then Node A clears prefix.
        await cacheA.SetAsync("p1", "1", TimeSpan.FromMinutes(5), CancellationToken);
        await cacheA.SetAsync("p2", "2", TimeSpan.FromMinutes(5), CancellationToken);
        Assert.Equal("1", (await cacheB.GetAsync("p1", CancellationToken)).Value);
        Assert.Equal("2", (await cacheB.GetAsync("p2", CancellationToken)).Value);

        await cacheA.ClearAsync(CancellationToken);
        var sawCleared = await WaitUntilAsync(
            async () => !(await cacheB.GetAsync("p1", CancellationToken)).HasValue
                        && !(await cacheB.GetAsync("p2", CancellationToken)).HasValue,
            TimeSpan.FromSeconds(3),
            CancellationToken);
        Assert.True(sawCleared, "Node B did not observe prefix clear after backplane invalidation.");
    }
}
