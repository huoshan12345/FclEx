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
    /// Registers a named <see cref="ICacheBackend"/> factory so it is available both to <see cref="ICacheManager"/>
    /// and to composite backends such as <see cref="HybridCacheBackend"/>.
    /// </summary>
    public static IFclExCachingBuilder AddBackend(
        this IFclExCachingBuilder builder,
        string name,
        Func<IServiceProvider, ICacheBackend> factory)
    {
        Check.NotNull(builder);
        Check.NotEmpty(name);
        Check.NotNull(factory);

        var registration = new CacheBackendRegistration(name, factory);
        builder.Services.AddSingleton(registration);
        builder.Services.AddSingleton<ICacheBackend>(sp => registration.GetOrCreate(sp));
        return builder;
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

        return builder.AddBackend(name, _ =>
        {
            var options = new MemoryCacheOptions();
            configure?.Invoke(options);
            return new MemoryCacheBackend(name, options);
        });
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

    /// <summary>
    /// Replaces the registered <see cref="ICacheBackplane"/> with <typeparamref name="TBackplane"/>.
    /// </summary>
    public static IFclExCachingBuilder UseBackplane<TBackplane>(this IFclExCachingBuilder builder)
        where TBackplane : class, ICacheBackplane
    {
        Check.NotNull(builder);
        builder.Services.Replace(ServiceDescriptor.Singleton<ICacheBackplane, TBackplane>());
        return builder;
    }

    /// <summary>
    /// Replaces the registered <see cref="ICacheBackplane"/> with the provided <paramref name="backplane"/> instance.
    /// </summary>
    public static IFclExCachingBuilder UseBackplane(this IFclExCachingBuilder builder, ICacheBackplane backplane)
    {
        Check.NotNull(builder);
        Check.NotNull(backplane);
        builder.Services.Replace(ServiceDescriptor.Singleton(backplane));
        return builder;
    }

    /// <summary>
    /// Registers a multi-level (L1 + L2) <see cref="HybridCacheBackend"/> combining two named backends registered via
    /// <see cref="AddBackend"/> and an optional <see cref="ICacheBackplane"/>.
    /// </summary>
    public static IFclExCachingBuilder AddHybridBackend(
        this IFclExCachingBuilder builder,
        string name,
        string localBackendName,
        string distributedBackendName,
        Action<HybridCacheOptions>? configure = null)
    {
        Check.NotNull(builder);
        Check.NotEmpty(name);
        Check.NotEmpty(localBackendName);
        Check.NotEmpty(distributedBackendName);

        return builder.AddBackend(name, sp =>
        {
            var registrations = new Dictionary<string, CacheBackendRegistration>(StringComparer.OrdinalIgnoreCase);
            foreach (var reg in sp.GetServices<CacheBackendRegistration>())
            {
                if (!string.Equals(reg.Name, name, StringComparison.OrdinalIgnoreCase))
                    registrations[reg.Name] = reg;
            }

            if (!registrations.TryGetValue(localBackendName, out var localReg))
                throw new InvalidOperationException($"Local cache backend '{localBackendName}' required by hybrid backend '{name}' is not registered.");

            if (!registrations.TryGetValue(distributedBackendName, out var distReg))
                throw new InvalidOperationException($"Distributed cache backend '{distributedBackendName}' required by hybrid backend '{name}' is not registered.");

            var options = new HybridCacheOptions();
            configure?.Invoke(options);
            var backplane = options.EnableBackplane ? sp.GetService<ICacheBackplane>() : null;
            return new HybridCacheBackend(localReg.GetOrCreate(sp), distReg.GetOrCreate(sp), options, backplane, name);
        });
    }

    /// <summary>
    /// Registers a multi-level (L1 + L2) <see cref="HybridCacheBackend"/> and sets it as the default cache backend.
    /// </summary>
    public static IFclExCachingBuilder UseHybrid(
        this IFclExCachingBuilder builder,
        string localBackendName,
        string distributedBackendName,
        Action<HybridCacheOptions>? configure = null,
        string backendName = CacheBackendNames.Hybrid)
    {
        return builder
            .AddHybridBackend(backendName, localBackendName, distributedBackendName, configure)
            .UseDefaultBackend(backendName);
    }
}
