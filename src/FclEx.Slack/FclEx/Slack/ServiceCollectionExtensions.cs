namespace FclEx.Slack;

public static class ServiceCollectionExtensions
{
    public const string HttpClientName = nameof(SlackNet);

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
