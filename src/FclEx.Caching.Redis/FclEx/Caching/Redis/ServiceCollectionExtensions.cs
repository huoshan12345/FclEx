namespace FclEx.Caching.Redis;

/// <summary>
/// Dependency injection registration extensions for <c>FclEx.Caching.Redis</c>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Configures Redis as the default <see cref="ICacheBackend"/> and registers <see cref="IRedisConnectionProvider"/> and <see cref="IRedisManager"/>.
    /// </summary>
    /// <param name="builder">The caching builder passed to <c>AddFclExCaching</c>.</param>
    /// <param name="configure">Callback to configure <see cref="RedisOptions"/>.</param>
    /// <param name="backendName">The backend name. Defaults to <see cref="RedisBackendNames.Redis"/>.</param>
    /// <returns>The same <see cref="IFclExCachingBuilder"/> for chaining.</returns>
    public static IFclExCachingBuilder UseRedis(
        this IFclExCachingBuilder builder,
        Action<RedisOptions> configure,
        string backendName = RedisBackendNames.Redis)
    {
        Check.NotNull(builder);
        Check.NotNull(configure);
        Check.NotEmpty(backendName);

        var services = builder.Services;
        services.AddOptions();
        services.Configure(configure);

        services.TryAddSingleton<IRedisConnectionProvider, RedisConnectionProvider>();
        services.TryAddSingleton<IRedisManager, RedisManager>();

        builder.AddBackend(backendName, sp => new RedisCacheBackend(
            sp.GetRequiredService<IRedisConnectionProvider>(),
            sp.GetRequiredService<ICacheSerializer>(),
            backendName));

        return builder.UseDefaultBackend(backendName);
    }

    /// <summary>
    /// Registers <see cref="RedisCacheBackplane"/> as the <see cref="ICacheBackplane"/> using the registered <see cref="IRedisConnectionProvider"/>.
    /// </summary>
    public static IFclExCachingBuilder UseRedisBackplane(
        this IFclExCachingBuilder builder,
        string? channelName = null)
    {
        Check.NotNull(builder);
        builder.Services.Replace(ServiceDescriptor.Singleton<ICacheBackplane>(sp =>
            new RedisCacheBackplane(sp.GetRequiredService<IRedisConnectionProvider>(), channelName)));
        return builder;
    }

    /// <summary>
    /// Configures multi-level (L1 in-memory + L2 Redis) caching with Redis Pub/Sub backplane invalidation
    /// as the default cache backend, while also registering <see cref="IRedisManager"/>.
    /// </summary>
    public static IFclExCachingBuilder UseRedisHybrid(
        this IFclExCachingBuilder builder,
        Action<RedisOptions> configureRedis,
        Action<HybridCacheOptions>? configureHybrid = null,
        string? backplaneChannel = null,
        string redisBackendName = RedisBackendNames.Redis,
        string localBackendName = CacheBackendNames.Memory,
        string hybridBackendName = CacheBackendNames.Hybrid)
    {
        Check.NotNull(builder);
        Check.NotNull(configureRedis);
        Check.NotEmpty(redisBackendName);
        Check.NotEmpty(localBackendName);
        Check.NotEmpty(hybridBackendName);

        builder.UseRedis(configureRedis, redisBackendName);
        builder.UseRedisBackplane(backplaneChannel);
        return builder.UseHybrid(localBackendName, redisBackendName, configureHybrid, hybridBackendName);
    }

    /// <summary>
    /// Registers an additional named Redis <see cref="ICacheBackend"/> with its own <see cref="RedisOptions"/>
    /// without changing the default backend or primary <see cref="IRedisManager"/>.
    /// </summary>
    public static IFclExCachingBuilder AddRedisBackend(
        this IFclExCachingBuilder builder,
        string backendName,
        Action<RedisOptions> configure)
    {
        Check.NotNull(builder);
        Check.NotEmpty(backendName);
        Check.NotNull(configure);

        return builder.AddBackend(backendName, sp =>
        {
            var options = new RedisOptions();
            configure(options);
            var connectionProvider = new RedisConnectionProvider(options, sp);
            return new OwnedRedisCacheBackend(connectionProvider, sp.GetRequiredService<ICacheSerializer>(), backendName);
        });
    }

    /// <summary>
    /// Registers <c>FclEx.Caching</c> configured to use Redis as the default backend along with <see cref="IRedisManager"/>.
    /// </summary>
    public static IServiceCollection AddFclExCachingWithRedis(
        this IServiceCollection services,
        Action<RedisOptions> configureRedis,
        Action<CacheManagerOptions>? configureCacheManager = null,
        string backendName = RedisBackendNames.Redis)
    {
        Check.NotNull(services);
        Check.NotNull(configureRedis);

        return services.AddFclExCaching(builder =>
        {
            if (configureCacheManager is not null)
                builder.ConfigureManager(configureCacheManager);

            builder.UseRedis(configureRedis, backendName);
        });
    }

    /// <summary>
    /// Registers <c>FclEx.Caching</c> configured with multi-level (L1 in-memory + L2 Redis + Redis Pub/Sub backplane)
    /// caching as the default backend along with <see cref="IRedisManager"/>.
    /// </summary>
    public static IServiceCollection AddFclExCachingWithRedisHybrid(
        this IServiceCollection services,
        Action<RedisOptions> configureRedis,
        Action<HybridCacheOptions>? configureHybrid = null,
        Action<CacheManagerOptions>? configureCacheManager = null,
        string? backplaneChannel = null)
    {
        Check.NotNull(services);
        Check.NotNull(configureRedis);

        return services.AddFclExCaching(builder =>
        {
            if (configureCacheManager is not null)
                builder.ConfigureManager(configureCacheManager);

            builder.UseRedisHybrid(configureRedis, configureHybrid, backplaneChannel);
        });
    }

    private sealed class OwnedRedisCacheBackend : IPrefixCacheBackend, IDisposable, IAsyncDisposable
    {
        private readonly RedisConnectionProvider _connectionProvider;
        private readonly RedisCacheBackend _inner;

        public OwnedRedisCacheBackend(RedisConnectionProvider connectionProvider, ICacheSerializer serializer, string name)
        {
            _connectionProvider = connectionProvider;
            _inner = new RedisCacheBackend(connectionProvider, serializer, name);
        }

        public string Name => _inner.Name;
        public bool IsDistributed => _inner.IsDistributed;
        public Task<CacheValue<T>> GetAsync<T>(string key, CancellationToken cancellationToken = default) => _inner.GetAsync<T>(key, cancellationToken);
        public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) => _inner.SetAsync(key, value, expiration, cancellationToken);
        public Task<bool> TryAddAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default) => _inner.TryAddAsync(key, value, expiration, cancellationToken);
        public Task<CacheValue<object?>> GetAsync(string key, Type valueType, CancellationToken cancellationToken = default) => _inner.GetAsync(key, valueType, cancellationToken);
        public Task SetAsync(string key, object? value, Type valueType, TimeSpan? expiration = null, CancellationToken cancellationToken = default) => _inner.SetAsync(key, value, valueType, expiration, cancellationToken);
        public Task<bool> RemoveAsync(string key, CancellationToken cancellationToken = default) => _inner.RemoveAsync(key, cancellationToken);
        public Task<bool> ExistsAsync(string key, CancellationToken cancellationToken = default) => _inner.ExistsAsync(key, cancellationToken);
        public Task<IReadOnlyDictionary<string, CacheValue<T>>> GetManyAsync<T>(IEnumerable<string> keys, CancellationToken cancellationToken = default) => _inner.GetManyAsync<T>(keys, cancellationToken);
        public Task SetManyAsync<T>(IEnumerable<KeyValuePair<string, T>> items, TimeSpan? expiration = null, CancellationToken cancellationToken = default) => _inner.SetManyAsync(items, expiration, cancellationToken);
        public Task<long> RemoveManyAsync(IEnumerable<string> keys, CancellationToken cancellationToken = default) => _inner.RemoveManyAsync(keys, cancellationToken);
        public Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default) => _inner.RemoveByPrefixAsync(prefix, cancellationToken);
        public void Dispose() => _connectionProvider.Dispose();
        public ValueTask DisposeAsync() => _connectionProvider.DisposeAsync();
    }
}
