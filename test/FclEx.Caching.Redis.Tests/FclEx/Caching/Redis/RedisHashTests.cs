namespace FclEx.Caching.Redis;

public class RedisHashTests(RedisTestsFixture fixture) : RedisTests(fixture)
{
    [RetryFact]
    public async Task HSetAsync_HGetAsync_String_Test()
    {
        var key = Fixture.GetCacheFullName(nameof(HSetAsync_HGetAsync_String_Test));
        var col = RedisManager.GetHash<string>(key);
        await col.KeyDeleteAsync(CancellationToken);

        await col.HSetAsync("1", "11", CancellationToken);
        var actual = await col.HGetAsync("1", CancellationToken);
        Assert.True(actual.HasValue);
        Assert.Equal("11", actual.Value);

        var missing = await col.HGetAsync("missing", CancellationToken);
        Assert.False(missing.HasValue);
    }

    [RetryFact]
    public async Task HMSetAsync_HMGetAsync_And_EmptyHDel_DoesNotDeleteKey_Test()
    {
        var key = Fixture.GetCacheFullName(nameof(HMSetAsync_HMGetAsync_And_EmptyHDel_DoesNotDeleteKey_Test));
        var col = RedisManager.GetHash<string>(key);
        await col.KeyDeleteAsync(CancellationToken);

        var dic = Enumerable.Range(1, 10)
            .Select(m => m.ToString())
            .ToDictionary(m => m, m => m + m);

        await col.HMSetAsync(dic, TimeSpan.FromMinutes(1), CancellationToken);
        var actual = await col.HMGetAsync(dic.Keys, CancellationToken);
        foreach (var (field, expected) in dic)
        {
            Assert.True(actual[field].HasValue);
            Assert.Equal(expected, actual[field].Value);
        }

        Assert.Equal(0, await col.HDelAsync(Array.Empty<string>(), CancellationToken));
        Assert.True(await col.KeyExistsAsync(CancellationToken));
        Assert.Equal(dic.Count, await col.HLenAsync(CancellationToken));
    }
}
