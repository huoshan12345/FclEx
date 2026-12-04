using FclEx.Extensions;

namespace FclEx.DependencyInjection;

public static partial class ServiceCollectionExtensions
{
    public static IServiceCollection Add<T, TImpl>(this IServiceCollection services, ServiceLifetime lifetime)
        where T : class where TImpl : class, T
    {
        Check.NotNull(services);
        services.Add(new ServiceDescriptor(typeof(T), typeof(TImpl), lifetime));
        return services;
    }

    public static IServiceCollection TryAdd<T, TImpl>(this IServiceCollection services, ServiceLifetime lifetime)
        where T : class where TImpl : class, T
    {
        Check.NotNull(services);
        services.TryAdd(new ServiceDescriptor(typeof(T), typeof(TImpl), lifetime));
        return services;
    }

    public static IServiceCollection AddSingletonBy<T, TDependency>(this IServiceCollection services, Func<TDependency, T> func) 
        where TDependency : notnull
        where T : class
    {
        return services.AddSingleton(s => func(s.GetRequiredService<TDependency>()));
    }

    public static IServiceCollection TryAddSingletonBy<T, TDependency>(this IServiceCollection services, Func<TDependency, T> func) 
        where TDependency : notnull
        where T : class
    {
        services.TryAddSingleton(s => func(s.GetRequiredService<TDependency>()));
        return services;
    }

    public static IServiceCollection AddScopedBy<T, TDependency>(this IServiceCollection services, Func<TDependency, T> func)
        where TDependency : notnull
        where T : class
    {
        return services.AddScoped(s => func(s.GetRequiredService<TDependency>()));
    }

    public static IServiceCollection TryAddScopedBy<T, TDependency>(this IServiceCollection services, Func<TDependency, T> func)
        where TDependency : notnull
        where T : class
    {
        services.TryAddScoped(s => func(s.GetRequiredService<TDependency>()));
        return services;
    }

    public static IServiceCollection AddTransientBy<T, TDependency>(this IServiceCollection services, Func<TDependency, T> func)
        where TDependency : notnull
        where T : class
    {
        return services.AddTransient(s => func(s.GetRequiredService<TDependency>()));
    }

    public static IServiceCollection TryAddTransientBy<T, TDependency>(this IServiceCollection services, Func<TDependency, T> func)
        where TDependency : notnull
        where T : class
    {
        services.TryAddTransient(s => func(s.GetRequiredService<TDependency>()));
        return services;
    }

    /// <summary>
    /// Removes all <see cref="ServiceDescriptor"/> entries in <paramref name="services"/> that match
    /// <paramref name="match"/>.
    /// </summary>
    /// <param name="services">The service collection to modify.</param>
    /// <param name="match">A predicate that identifies the service descriptors to remove.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="match"/> is <see langword="null"/>.
    /// </exception>
    public static IServiceCollection RemoveAll(this IServiceCollection services, Predicate<ServiceDescriptor> match)
    {
        Check.NotNull(services);
        Check.NotNull(match);

        for (var i = services.Count - 1; i >= 0; i--)
        {
            if (match(services[i]))
            {
                services.RemoveAt(i);
            }
        }

        return services;
    }

    /// <summary>
    /// Decorates the latest non-keyed registration of <typeparamref name="T"/> in place by moving the original
    /// <see cref="ServiceDescriptor"/> to a private keyed registration and registering a replacement factory that
    /// resolves the inner instance through that key.
    /// </summary>
    /// <typeparam name="T">The registered service type to decorate.</typeparam>
    /// <param name="services">The service collection to modify.</param>
    /// <param name="decorator">
    /// A delegate that receives the resolved inner <typeparamref name="T"/> instance and returns the decorated instance.
    /// </param>
    /// <param name="lifetime">
    /// An optional lifetime for the decorated registration. When <see langword="null"/>, the original registration's
    /// <see cref="ServiceDescriptor.Lifetime"/> is preserved.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <remarks>
    /// Because the original descriptor is re-registered as a keyed service, the DI container continues to manage the
    /// inner service's lifetime and disposal natively without building an intermediate <see cref="IServiceProvider"/>.
    /// The runtime service provider must support keyed services (<see cref="IKeyedServiceProvider"/>).
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="decorator"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="lifetime"/> is specified and is not a valid <see cref="ServiceLifetime"/> value.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// No non-keyed service of type <typeparamref name="T"/> is registered in <paramref name="services"/>.
    /// </exception>
    public static IServiceCollection Decorate<T>(
        this IServiceCollection services,
        Func<T, T> decorator,
        ServiceLifetime? lifetime = null)
        where T : notnull
    {
        Check.NotNull(services);
        Check.NotNull(decorator);

        return services.Decorate<T>((service, _) => decorator(service), lifetime);
    }

    /// <summary>
    /// Decorates the latest non-keyed registration of <typeparamref name="T"/> in place by moving the original
    /// <see cref="ServiceDescriptor"/> to a private keyed registration and registering a replacement factory that
    /// resolves the inner instance through that key.
    /// </summary>
    /// <typeparam name="T">The registered service type to decorate.</typeparam>
    /// <param name="services">The service collection to modify.</param>
    /// <param name="decorator">
    /// A delegate that receives the resolved inner <typeparamref name="T"/> instance and the current
    /// <see cref="IServiceProvider"/>, and returns the decorated instance.
    /// </param>
    /// <param name="lifetime">
    /// An optional lifetime for the decorated registration. When <see langword="null"/>, the original registration's
    /// <see cref="ServiceDescriptor.Lifetime"/> is preserved.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <remarks>
    /// Because the original descriptor is re-registered as a keyed service, the DI container continues to manage the
    /// inner service's lifetime and disposal natively without building an intermediate <see cref="IServiceProvider"/>.
    /// The runtime service provider must support keyed services (<see cref="IKeyedServiceProvider"/>).
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="decorator"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="lifetime"/> is specified and is not a valid <see cref="ServiceLifetime"/> value.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// No non-keyed service of type <typeparamref name="T"/> is registered in <paramref name="services"/>.
    /// </exception>
    public static IServiceCollection Decorate<T>(
        this IServiceCollection services,
        Func<T, IServiceProvider, T> decorator,
        ServiceLifetime? lifetime = null)
        where T : notnull
    {
        Check.NotNull(services);
        Check.NotNull(decorator);

        if (lifetime is < ServiceLifetime.Singleton or > ServiceLifetime.Transient)
            throw new ArgumentOutOfRangeException(nameof(lifetime), lifetime, "Invalid service lifetime.");

        var index = -1;
        for (var i = services.Count - 1; i >= 0; i--)
        {
            if (!services[i].IsKeyedService && services[i].ServiceType == typeof(T))
            {
                index = i;
                break;
            }
        }

        if (index < 0)
            throw new InvalidOperationException("There is no registered service of type: " + typeof(T).LongName());

        var original = services[index];
        var innerKey = new object();

        var keyedOriginal = original switch
        {
            { ImplementationInstance: not null } => ServiceDescriptor.KeyedSingleton(typeof(T), innerKey, original.ImplementationInstance),
            { ImplementationFactory: not null } => ServiceDescriptor.DescribeKeyed(typeof(T), innerKey, (sp, _) => original.ImplementationFactory(sp), original.Lifetime),
            _ => ServiceDescriptor.DescribeKeyed(typeof(T), innerKey, original.ImplementationType!, original.Lifetime),
        };

        services[index] = ServiceDescriptor.Describe(
            typeof(T),
            sp => decorator(sp.GetRequiredKeyedService<T>(innerKey), sp),
            lifetime ?? original.Lifetime);
        services.Add(keyedOriginal);

        return services;
    }
}