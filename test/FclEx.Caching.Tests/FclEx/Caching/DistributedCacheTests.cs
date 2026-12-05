using Microsoft.Extensions.Caching.Distributed;

namespace FclEx.Caching;

public class DistributedCacheTests : CachingTests
{
    [Fact]
    public async Task Set_Get_Remove_Async_Test()
    {
        var distributedCache = Services.GetRequiredService<IDistributedCache>();
        var key = nameof(Set_Get_Remove_Async_Test);
        var payload = new byte[] { 1, 2, 3, 4 };

        await distributedCache.SetAsync(key, payload, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1),
        });

        var fetched = await distributedCache.GetAsync(key);
        Assert.Equal(payload, fetched);

        await distributedCache.RemoveAsync(key);
        Assert.Null(await distributedCache.GetAsync(key));
    }

    [RetryFact]
    public async Task SlidingExpiration_ExtendsOnGetAndRefresh_Test()
    {
        var distributedCache = Services.GetRequiredService<IDistributedCache>();
        var key = nameof(SlidingExpiration_ExtendsOnGetAndRefresh_Test);
        var payload = new byte[] { 9, 8, 7 };

        await distributedCache.SetAsync(key, payload, new DistributedCacheEntryOptions
        {
            SlidingExpiration = TimeSpan.FromMilliseconds(1000),
        });

        await Task.Delay(400);
        Assert.Equal(payload, await distributedCache.GetAsync(key));

        await Task.Delay(400);
        await distributedCache.RefreshAsync(key);

        await Task.Delay(400);
        Assert.Equal(payload, await distributedCache.GetAsync(key));

        await Task.Delay(1200);
        Assert.Null(await distributedCache.GetAsync(key));
    }

    [Fact]
    public void Sync_Set_Get_Remove_Test()
    {
        var distributedCache = Services.GetRequiredService<IDistributedCache>();
        var key = nameof(Sync_Set_Get_Remove_Test);
        var payload = new byte[] { 42, 43 };

        distributedCache.Set(key, payload, new DistributedCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(1),
        });

        Assert.Equal(payload, distributedCache.Get(key));
        distributedCache.Remove(key);
        Assert.Null(distributedCache.Get(key));
    }
}
