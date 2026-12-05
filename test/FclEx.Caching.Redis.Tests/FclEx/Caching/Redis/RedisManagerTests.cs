namespace FclEx.Caching.Redis;

public class RedisManagerTests(RedisTestsFixture fixture) : RedisTests(fixture)
{
    [RetryFact]
    public async Task GetList_Test()
    {
        var key = Fixture.GetCacheFullName(nameof(GetList_Test));
        var col = RedisManager.GetList<string>(key);

        if (await col.KeyExistsAsync(CancellationToken))
            await col.KeyDeleteAsync(CancellationToken);

        Assert.Equal(RedisCollectionType.List, col.CollectionType);
        Assert.Contains(CacheManagerOptions.GlobalPrefix + CacheManagerOptions.Separator, col.Key);

        Assert.Equal(0, await col.LPushXAsync("ignored", CancellationToken));
        Assert.False(await col.KeyExistsAsync(CancellationToken));

        await col.LPushAsync(key, CancellationToken);
        Assert.Equal(1, await col.LLenAsync(CancellationToken));
        Assert.True(await col.KeyExistsAsync(CancellationToken));

        var popped = await col.LPopAsync(CancellationToken);
        Assert.True(popped.HasValue);
        Assert.Equal(key, popped.Value);
    }

    [RetryFact]
    public async Task GetHash_Test()
    {
        var key = Fixture.GetCacheFullName(nameof(GetHash_Test));
        var col = RedisManager.GetHash<string>(key);

        if (await col.KeyExistsAsync(CancellationToken))
            await col.KeyDeleteAsync(CancellationToken);

        Assert.Equal(RedisCollectionType.Hash, col.CollectionType);

        await col.HSetAsync(key, key, CancellationToken);
        Assert.Equal(1, await col.HLenAsync(CancellationToken));
        Assert.True(await col.KeyExistsAsync(CancellationToken));
    }

    [RetryFact]
    public async Task GetSet_Test()
    {
        var key = Fixture.GetCacheFullName(nameof(GetSet_Test));
        var col = RedisManager.GetSet<string>(key);

        if (await col.KeyExistsAsync(CancellationToken))
            await col.KeyDeleteAsync(CancellationToken);

        Assert.Equal(RedisCollectionType.Set, col.CollectionType);

        Assert.True(await col.SAddAsync(key, CancellationToken));
        Assert.Equal(1, await col.SCardAsync(CancellationToken));
        Assert.True(await col.SIsMemberAsync(key, CancellationToken));
        Assert.True(await col.KeyExistsAsync(CancellationToken));

        Assert.Equal(0, await col.SRemAsync(Array.Empty<string>(), CancellationToken));
        Assert.True(await col.KeyExistsAsync(CancellationToken));
    }

    [RetryFact]
    public async Task GetSortedSet_Test()
    {
        var key = Fixture.GetCacheFullName(nameof(GetSortedSet_Test));
        var database = await ConnectionProvider.GetDatabaseAsync(cancellationToken: CancellationToken);
        var col = RedisManager.GetSortedSet<string>(key);

        if (await col.KeyExistsAsync(CancellationToken))
            await col.KeyDeleteAsync(CancellationToken);

        Assert.Equal(RedisCollectionType.SortedSet, col.CollectionType);

        Assert.True(await col.ZAddAsync(key, 1, CancellationToken));

        Assert.Equal(1, await database.SortedSetLengthAsync(col.Key));
        Assert.Equal(1, await col.ZCountAsync(0, 10, CancellationToken));
        Assert.Equal(1d, await col.ZScoreAsync(key, CancellationToken));
        Assert.Equal(0L, await col.ZRankAsync(key, cancellationToken: CancellationToken));
        Assert.True(await col.KeyExistsAsync(CancellationToken));
    }
}
