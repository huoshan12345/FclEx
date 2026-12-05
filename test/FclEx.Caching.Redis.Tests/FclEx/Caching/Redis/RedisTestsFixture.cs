using Microsoft.Extensions.Configuration;

namespace FclEx.Caching.Redis;

public class RedisConfig
{
    public string Host { get; set; } = "";
    public string UserName { get; set; } = "";
    public string Password { get; set; } = "";
    public int Port { get; set; } = 6379;
    public int? ConnectionTimeout { get; set; }
}

public class RedisTestsFixture : CoreTestsFixture
{
    private readonly Lazy<IServiceProvider> _services;
    public IServiceProvider Services => _services.Value;

    public RedisTestsFixture()
    {
        _services = new(CreateServices);
    }

    protected virtual RedisConfig GetRedisConfig()
    {
        return Config.GetSection("Redis").Get<RedisConfig>()!;
    }

    public IServiceProvider CreateServices()
    {
        var config = GetRedisConfig();

        return new ServiceCollection()
            .AddFclExCachingWithRedis(options =>
            {
                options.Database = Environment.Version.Major;
                options.ConfigureConnection(cfg =>
                {
                    cfg.EndPoints.Add(config.Host, config.Port);
                    if (!config.UserName.IsNullOrEmpty())
                        cfg.User = config.UserName;
                    if (!config.Password.IsNullOrEmpty())
                        cfg.Password = config.Password;
                    if (config.ConnectionTimeout is { } connectionTimeout)
                        cfg.ConnectTimeout = connectionTimeout;
                });
                options.ConfigureAllCollections(x => x.UseGlobalPrefix = true);
            })
            .AddTransient<IRedisService, RedisService>()
            .BuildServiceProvider();
    }

    public string GetCacheFullName(string name)
    {
        return WithAssemblyInfo(name, '.');
    }
}

public class RedisModel(string id)
{
    public string Id { get; } = id;
}

public interface IRedisService
{
    int Id { get; }
    RedisModel GetStatic(string id);
    RedisModel Get(string id);
}

public class RedisService : IRedisService
{
    public const int SleepMilliseconds = 200;

    private static int _id = short.MinValue;
    public int Id { get; }

    public RedisService()
    {
        Id = Interlocked.Increment(ref _id);
    }

    public RedisModel GetStatic(string id)
    {
        Thread.Sleep(SleepMilliseconds);
        return new RedisModel(id);
    }

    public RedisModel Get(string id)
    {
        Thread.Sleep(SleepMilliseconds);
        return new RedisModel($"{Id}_{id}");
    }
}
