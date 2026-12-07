namespace FclEx.Slack;

/// <summary>
/// Dependency injection registration helpers for wiring SlackNet with a Polly-enabled named <see cref="System.Net.Http.HttpClient"/>.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// The default named <see cref="System.Net.Http.HttpClient"/> registration name used for SlackNet requests.
    /// </summary>
    public const string HttpClientName = nameof(SlackNet);

    /// <summary>
    /// Registers SlackNet services and a named <see cref="System.Net.Http.HttpClient"/> configured with FclEx Polly retry policies.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="configure">Optional callback to configure SlackNet services after the default HTTP client is wired.</param>
    /// <param name="options">Optional FclEx HTTP client, handler, and retry policy options.</param>
    /// <param name="httpClientName">Optional named <see cref="System.Net.Http.HttpClient"/> registration name. When <see langword="null"/>, <see cref="HttpClientName"/> is used.</param>
    /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="httpClientName"/> is an empty string.</exception>
    public static IServiceCollection AddFclExSlackNet(
        this IServiceCollection services,
        Action<ServiceCollectionSlackServiceConfiguration>? configure = null,
        HttpClientOptions? options = null,
        string? httpClientName = null)
    {
        Check.NotNull(services);
        var clientName = ResolveHttpClientName(httpClientName);

        return services
            .AddHttpClientWithPolly(clientName, options)
            .Services
            .AddSlackNet(c =>
            {
                c.UseHttpClient(m => m.CreateHttpClient(clientName));
                configure?.Invoke(c);
            });
    }

    /// <summary>
    /// Registers ASP.NET Core SlackNet services and a named <see cref="System.Net.Http.HttpClient"/> configured with FclEx Polly retry policies.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="configure">Optional callback to configure ASP.NET Core SlackNet services after the default HTTP client is wired.</param>
    /// <param name="options">Optional FclEx HTTP client, handler, and retry policy options.</param>
    /// <param name="httpClientName">Optional named <see cref="System.Net.Http.HttpClient"/> registration name. When <see langword="null"/>, <see cref="HttpClientName"/> is used.</param>
    /// <returns>The same <see cref="IServiceCollection"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="services"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="httpClientName"/> is an empty string.</exception>
    public static IServiceCollection AddFclExSlackNetAspNet(
        this IServiceCollection services,
        Action<AspNetSlackServiceConfiguration>? configure = null,
        HttpClientOptions? options = null,
        string? httpClientName = null)
    {
        Check.NotNull(services);
        var clientName = ResolveHttpClientName(httpClientName);

        return services
            .AddHttpClientWithPolly(clientName, options)
            .Services
            .AddSlackNet(c =>
            {
                c.UseHttpClient(m => m.CreateHttpClient(clientName));
                configure?.Invoke(c);
            });
    }

    private static string ResolveHttpClientName(string? httpClientName)
    {
        return httpClientName is null ? HttpClientName : Check.NotEmpty(httpClientName);
    }
}
