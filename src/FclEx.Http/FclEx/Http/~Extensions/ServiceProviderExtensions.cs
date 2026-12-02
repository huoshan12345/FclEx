namespace FclEx.Http;

public static class ServiceProviderExtensions
{
    /// <summary>
    /// Creates a named <see cref="HttpClient"/> from the <see cref="IServiceProvider"/> using the registered <see cref="IHttpClientFactory"/>.
    /// </summary>
    /// <param name="provider"></param>
    /// <param name="name"></param>
    /// <returns></returns>
    public static HttpClient CreateHttpClient(this IServiceProvider provider, string name)
    {
        return provider.GetRequiredService<IHttpClientFactory>().CreateClient(name);
    }

    /// <summary>
    /// Creates a default <see cref="HttpClient"/> from the <see cref="IServiceProvider"/> using the registered <see cref="IHttpClientFactory"/>.
    /// </summary>
    /// <param name="provider"></param>
    /// <returns></returns>
    public static HttpClient CreateHttpClient(this IServiceProvider provider)
    {
        return provider.GetRequiredService<IHttpClientFactory>().CreateClient();
    }
}
