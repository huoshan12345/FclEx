namespace FclEx.Caching.Redis;

/// <summary>
/// Dependency injection registration extensions for <c>FclEx.Caching.Redis</c>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Configures Redis as the default <see cref="ICacheBackend"/> and registers <see cref="IRedisConnectionProvider"/> and <see cref="IRedisManager"/>.
    /// </summary>
    /// <param name="builder">The caching builder returned by <c>AddFclExCaching</c>.</param>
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
        services.AddSingleton<ICacheBackend>(sp => new RedisCacheBackend(
            sp.GetRequiredService<IRedisConnectionProvider>(),
            sp.GetRequiredService<ICacheSerializer>(),
            backendName));

        return builder.UseDefaultBackend(backendName);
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

        builder.Services.AddSingleton<ICacheBackend>(sp =>
        {
            var options = new RedisOptions();
            configure(options);
            var connectionProvider = new RedisConnectionProvider(options, sp);
            return new OwnedRedisCacheBackend(connectionProvider, sp.GetRequiredService<ICacheSerializer>(), backendName);
        });

        return builder;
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
