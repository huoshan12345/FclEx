namespace FclEx.Options;

/// <summary>
/// Extension methods for resolving options values from <see cref="IServiceProvider"/>.
/// </summary>
public static class ServiceProviderExtensions
{
    /// <summary>
    /// Gets the default configured <typeparamref name="T"/> options instance from <see cref="IOptions{TOptions}"/>.
    /// </summary>
    /// <typeparam name="T">The options type to resolve.</typeparam>
    /// <param name="provider">The service provider to resolve from.</param>
    /// <returns>The configured <typeparamref name="T"/> instance.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="provider"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">
    /// <see cref="IOptions{TOptions}"/> is not registered in <paramref name="provider"/>.
    /// </exception>
    public static T GetOptions<T>(this IServiceProvider provider) where T : class
    {
        Check.NotNull(provider);
        return provider.GetRequiredService<IOptions<T>>().Value;
    }

    /// <summary>
    /// Gets the configured <typeparamref name="T"/> options instance with the specified <paramref name="name"/> from
    /// <see cref="IOptionsMonitor{TOptions}"/>.
    /// </summary>
    /// <typeparam name="T">The options type to resolve.</typeparam>
    /// <param name="provider">The service provider to resolve from.</param>
    /// <param name="name">
    /// The name of the options instance to retrieve. When <see langword="null"/>, retrieves the default options
    /// instance (<see cref="Microsoft.Extensions.Options.Options.DefaultName"/>).
    /// </param>
    /// <returns>The configured <typeparamref name="T"/> instance for <paramref name="name"/>.</returns>
    /// <remarks>
    /// Resolves through <see cref="IOptionsMonitor{TOptions}"/> rather than <see cref="IOptionsSnapshot{TOptions}"/> so
    /// this method can be called safely on both root and scoped service providers.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="provider"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">
    /// <see cref="IOptionsMonitor{TOptions}"/> is not registered in <paramref name="provider"/>.
    /// </exception>
    public static T GetOptions<T>(this IServiceProvider provider, string? name) where T : class
    {
        Check.NotNull(provider);
        return provider.GetRequiredService<IOptionsMonitor<T>>().Get(name);
    }
}
