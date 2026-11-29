namespace FclEx.Slack;

public static class ServiceCollectionExtensions
{
    public const string HttpClientName = nameof(SlackNet);

    /// <summary>
    /// Adds SlackNet services to the IServiceCollection with optional configuration and HttpClient options.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configure"></param>
    /// <param name="options"></param>
    /// <returns></returns>
    public static IServiceCollection AddSlackNetExt(
        this IServiceCollection services,
        Action<ServiceCollectionSlackServiceConfiguration>? configure = null,
        HttpClientOptions? options = null)
    {
        return services
            .AddHttpClientWithPolly(HttpClientName, options)
            .Services
            .AddSlackNet(c =>
            {
                c.UseHttpClient(m => m.CreateHttpClient(HttpClientName));
                configure?.Invoke(c);
            });
    }

    public static IServiceCollection AddSlackNetAspNet(
        this IServiceCollection services,
        Action<AspNetSlackServiceConfiguration>? configure = null,
        HttpClientOptions? options = null)
    {
        return services
            .AddHttpClientWithPolly(HttpClientName, options)
            .Services
            .AddSlackNet(c =>
            {
                c.UseHttpClient(m => m.CreateHttpClient(HttpClientName));
                configure?.Invoke(c);
            });
    }
}