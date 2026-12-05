namespace FclEx.Caching.Redis;

[CollectionDefinition(nameof(AbpRedisTestsCollection))]
public class AbpRedisTestsCollection : ICollectionFixture<RedisTestsFixture>;

[Collection(nameof(AbpRedisTestsCollection))]
public class RedisTests(RedisTestsFixture fixture)
{
    public static ITestOutputHelper? Output => TestContext.Current.TestOutputHelper;
    public static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

    public RedisTestsFixture Fixture => fixture;
    public IServiceProvider Services => Fixture.Services;
    public IRedisConnectionProvider ConnectionProvider => Services.GetRequiredService<IRedisConnectionProvider>();
    public IRedisManager RedisManager => Services.GetRequiredService<IRedisManager>();
    public ICacheBackend RedisBackend => Services.GetServices<ICacheBackend>().OfType<RedisCacheBackend>().Single();
    public ICacheManager CacheManager => Services.GetRequiredService<ICacheManager>();
    public ICacheSerializer CacheSerializer => Services.GetRequiredService<ICacheSerializer>();
    public RedisOptions RedisOptions => Services.GetOptions<RedisOptions>();
    public CacheManagerOptions CacheManagerOptions => Services.GetOptions<CacheManagerOptions>();
}
