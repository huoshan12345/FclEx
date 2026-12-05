using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FclEx.Options;

/// <summary>
/// Extension methods for registering and configuring options on <see cref="IServiceCollection"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers a transient <see cref="IOptionsFactory{TOptions}"/> backed by <see cref="InstanceOptionsFactory{TOptions}"/>
    /// so that new <typeparamref name="TOptions"/> instances are created by <paramref name="factory"/> before running
    /// registered options configuration, post-configuration, and validation callbacks.
    /// </summary>
    /// <typeparam name="TOptions">The type of options being registered.</typeparam>
    /// <param name="services">The service collection to modify.</param>
    /// <param name="factory">
    /// A factory delegate invoked with the active <see cref="IServiceProvider"/> and options name to construct each
    /// <typeparamref name="TOptions"/> instance.
    /// </param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <remarks>
    /// Calls <c>AddOptions()</c> automatically so <see cref="IOptions{TOptions}"/>,
    /// <see cref="IOptionsSnapshot{TOptions}"/>, and <see cref="IOptionsMonitor{TOptions}"/> are available without a
    /// separate registration call. The factory is registered as <see cref="ServiceLifetime.Transient"/> to support
    /// scoped <see cref="IOptionsSnapshot{TOptions}"/> and scoped options configurators/validators, and replaces any
    /// previously registered closed <see cref="IOptionsFactory{TOptions}"/>.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="factory"/> is <see langword="null"/>.
    /// </exception>
    public static IServiceCollection AddOptionsInstance<TOptions>(
        this IServiceCollection services,
        Func<IServiceProvider, string, TOptions> factory)
        where TOptions : class
    {
        Check.NotNull(services);
        Check.NotNull(factory);

        services.AddOptions();
        services.Replace(ServiceDescriptor.Transient<IOptionsFactory<TOptions>>(
            sp => new InstanceOptionsFactory<TOptions>(sp, factory)));
        return services;
    }

    /// <summary>
    /// Registers a prebuilt <typeparamref name="TOptions"/> instance as a singleton <see cref="IOptions{TOptions}"/>
    /// wrapper via <see cref="Microsoft.Extensions.Options.Options.Create{TOptions}(TOptions)"/>.
    /// </summary>
    /// <typeparam name="TOptions">The type of options being registered.</typeparam>
    /// <param name="services">The service collection to modify.</param>
    /// <param name="options">The prebuilt options instance to wrap.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <remarks>
    /// Because the instance is wrapped directly with <c>Options.Create</c>, registered
    /// <see cref="IConfigureOptions{TOptions}"/>, <see cref="IPostConfigureOptions{TOptions}"/>, and
    /// <see cref="IValidateOptions{TOptions}"/> callbacks are not executed against <paramref name="options"/>. Use the
    /// factory overload when named options, reloads, or the options configuration/validation pipeline are needed.
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="options"/> is <see langword="null"/>.
    /// </exception>
    public static IServiceCollection AddOptionsInstance<TOptions>(
        this IServiceCollection services,
        TOptions options)
        where TOptions : class
    {
        Check.NotNull(services);
        Check.NotNull(options);

        services.AddSingleton(Microsoft.Extensions.Options.Options.Create(options));
        return services;
    }

    /// <summary>
    /// Registers an action used to configure the default <typeparamref name="TOptions"/> instance using a resolved
    /// <typeparamref name="TService"/> dependency.
    /// </summary>
    /// <typeparam name="TOptions">The options type being configured.</typeparam>
    /// <typeparam name="TService">The service dependency type resolved from DI.</typeparam>
    /// <param name="services">The service collection to modify.</param>
    /// <param name="configureOptions">The action used to configure the options instance.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="configureOptions"/> is <see langword="null"/>.
    /// </exception>
    public static IServiceCollection Configure<TOptions, TService>(
        this IServiceCollection services,
        Action<TOptions, TService> configureOptions)
        where TOptions : class
        where TService : class
    {
        return services.Configure(Microsoft.Extensions.Options.Options.DefaultName, configureOptions);
    }

    /// <summary>
    /// Registers an action used to configure the named <typeparamref name="TOptions"/> instance using a resolved
    /// <typeparamref name="TService"/> dependency.
    /// </summary>
    /// <typeparam name="TOptions">The options type being configured.</typeparam>
    /// <typeparam name="TService">The service dependency type resolved from DI.</typeparam>
    /// <param name="services">The service collection to modify.</param>
    /// <param name="name">
    /// The name of the options instance being configured. When <see langword="null"/>, configures the default options
    /// instance (<see cref="Microsoft.Extensions.Options.Options.DefaultName"/>).
    /// </param>
    /// <param name="configureOptions">The action used to configure the options instance.</param>
    /// <returns>The same <paramref name="services"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="services"/> or <paramref name="configureOptions"/> is <see langword="null"/>.
    /// </exception>
    public static IServiceCollection Configure<TOptions, TService>(
        this IServiceCollection services,
        string? name,
        Action<TOptions, TService> configureOptions)
        where TOptions : class
        where TService : class
    {
        Check.NotNull(services);
        Check.NotNull(configureOptions);

        services.AddOptions<TOptions>(name)
            .Configure(configureOptions);
        return services;
    }
}
