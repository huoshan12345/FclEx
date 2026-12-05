using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FclEx.Aop;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddAop(this IServiceCollection services)
    {
        services.Replace(ServiceDescriptor.Singleton<IServiceProviderFactory<IServiceCollection>>(new DynamicProxyServiceProviderFactory()));
        return services;
    }
}
