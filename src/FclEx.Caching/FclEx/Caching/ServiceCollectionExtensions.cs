namespace FclEx.Caching;

/// <summary>
/// Dependency injection registration extensions for <c>FclEx.Caching</c>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers <c>FclEx.Caching</c> core services with an in-memory default backend,
    /// <see cref="SystemTextJsonCacheSerializer"/>, <see cref="ICacheManager"/>, and <see cref="IDistributedCache"/>.
    /// </summary>
    /// <param name="services">The service collection to register services into.</param>
    /// <param name="configure">Optional callback to configure cache options, backends, and serializers.</param>
    /// <returns>The same <see cref="IServiceCollection"/> for fluent chaining.</returns>
    public static IServiceCollection AddFclExCaching(
        this IServiceCollection services,
        Action<IFclExCachingBuilder>? configure = null)
    {
        Check.NotNull(services);

        services.AddOptions();
        services.TryAddSingleton<ICacheSerializer>(_ => SystemTextJsonCacheSerializer.Default);
        services.TryAddSingleton<ICacheManager, CacheManager>();
        services.TryAddSingleton<IDistributedCache, DistributedCache>();

        var builder = new FclExCachingBuilder(services);
        if (!services.Any(d => d.ServiceType == typeof(ICacheBackend)))
            builder.AddMemoryBackend(CacheBackendNames.Memory);

        configure?.Invoke(builder);

        return services;
    }

    /// <summary>
    /// Configures global <see cref="CacheManagerOptions"/>.
    /// </summary>
    public static IFclExCachingBuilder ConfigureManager(
        this IFclExCachingBuilder builder,
        Action<CacheManagerOptions> configure)
    {
        Check.NotNull(builder);
        Check.NotNull(configure);
        builder.Services.Configure(configure);
        return builder;
    }

    /// <summary>
    /// Configures options for a specific named cache.
    /// </summary>
    public static IFclExCachingBuilder ConfigureCache(
        this IFclExCachingBuilder builder,
        string name,
        Action<CacheOptions> configure)
    {
        Check.NotNull(builder);
        Check.NotEmpty(name);
        Check.NotNull(configure);
        builder.Services.Configure<CacheManagerOptions>(o => o.Configure(name, configure));
        return builder;
    }

    /// <summary>
    /// Configures options for all caches created by <see cref="ICacheManager"/>.
    /// </summary>
    public static IFclExCachingBuilder ConfigureAllCaches(
        this IFclExCachingBuilder builder,
        Action<CacheOptions> configure)
    {
        Check.NotNull(builder);
        Check.NotNull(configure);
        builder.Services.Configure<CacheManagerOptions>(o => o.ConfigureAll(configure));
        return builder;
    }

    /// <summary>
    /// Registers an in-memory <see cref="ICacheBackend"/> with the specified <paramref name="name"/>.
    /// </summary>
    public static IFclExCachingBuilder AddMemoryBackend(
        this IFclExCachingBuilder builder,
        string name = CacheBackendNames.Memory,
        Action<MemoryCacheOptions>? configure = null)
    {
        Check.NotNull(builder);
        Check.NotEmpty(name);

        builder.Services.AddSingleton<ICacheBackend>(_ =>
        {
            var options = new MemoryCacheOptions();
            configure?.Invoke(options);
            return new MemoryCacheBackend(name, options);
        });
        return builder;
    }

    /// <summary>
    /// Sets the default backend name used by <see cref="ICacheManager"/> when a cache does not specify one.
    /// </summary>
    public static IFclExCachingBuilder UseDefaultBackend(this IFclExCachingBuilder builder, string backendName)
    {
        Check.NotNull(builder);
        Check.NotEmpty(backendName);

        builder.Services.Configure<CacheManagerOptions>(o => o.DefaultBackendName = backendName);
        return builder;
    }

    /// <summary>
    /// Replaces the registered <see cref="ICacheSerializer"/> with a custom <see cref="SystemTextJsonCacheSerializer"/>.
    /// </summary>
    public static IFclExCachingBuilder UseSystemTextJson(
        this IFclExCachingBuilder builder,
        Action<JsonSerializerOptions>? configure = null)
    {
        Check.NotNull(builder);

        builder.Services.Replace(ServiceDescriptor.Singleton<ICacheSerializer>(_ =>
        {
            if (configure is null)
                return SystemTextJsonCacheSerializer.Default;

            var options = JsonHelper.CreateOptions();
            configure(options);
            return new SystemTextJsonCacheSerializer(options);
        }));
        return builder;
    }

    /// <summary>
    /// Replaces the registered <see cref="ICacheSerializer"/> with <typeparamref name="TSerializer"/>.
    /// </summary>
    public static IFclExCachingBuilder UseSerializer<TSerializer>(this IFclExCachingBuilder builder)
        where TSerializer : class, ICacheSerializer
    {
        Check.NotNull(builder);
        builder.Services.Replace(ServiceDescriptor.Singleton<ICacheSerializer, TSerializer>());
        return builder;
    }

    /// <summary>
    /// Replaces the registered <see cref="ICacheSerializer"/> with the provided <paramref name="serializer"/> instance.
    /// </summary>
    public static IFclExCachingBuilder UseSerializer(this IFclExCachingBuilder builder, ICacheSerializer serializer)
    {
        Check.NotNull(builder);
        Check.NotNull(serializer);
        builder.Services.Replace(ServiceDescriptor.Singleton(serializer));
        return builder;
    }
}
