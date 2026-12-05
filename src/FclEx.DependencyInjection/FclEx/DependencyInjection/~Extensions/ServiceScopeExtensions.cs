namespace FclEx.DependencyInjection;

/// <summary>
/// Extension methods for <see cref="IServiceScope"/>.
/// </summary>
public static class ServiceScopeExtensions
{
    /// <summary>
    /// Gets a required service of type <typeparamref name="T"/> from <paramref name="scope"/>'s
    /// <see cref="IServiceScope.ServiceProvider"/>.
    /// </summary>
    /// <typeparam name="T">The type of service object to get.</typeparam>
    /// <param name="scope">The service scope to resolve from.</param>
    /// <returns>A service object of type <typeparamref name="T"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="scope"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">There is no service of type <typeparamref name="T"/>.</exception>
    public static T GetRequiredService<T>(this IServiceScope scope) where T : notnull
    {
        Check.NotNull(scope);
        return scope.ServiceProvider.GetRequiredService<T>();
    }
}
