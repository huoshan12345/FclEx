using System.Net.Http;
using FclEx.Http;
using SlackNet;
using SlackNet.AspNetCore;

namespace FclEx.Slack;

public class ServiceCollectionExtensionsTests
{
    [Fact]
    public void AddFclExSlackNet_RegistersServicesAndDefaultHttpClient_Test()
    {
        var configured = false;
        var baseAddress = new Uri("https://slack.example.test/api/");
        var options = new HttpClientOptions
        {
            BaseAddress = baseAddress,
            TotalTimeout = TimeSpan.FromSeconds(45),
        };

        using var provider = new ServiceCollection()
            .AddFclExSlackNet(c =>
            {
                configured = true;
                c.UseApiToken("xoxb-test-token");
            }, options)
            .BuildServiceProvider();

        Assert.True(configured);
        Assert.NotNull(provider.GetRequiredService<ISlackApiClient>());

        var factory = provider.GetRequiredService<IHttpClientFactory>();
        using var client = factory.CreateClient(ServiceCollectionExtensions.HttpClientName);
        Assert.Equal(baseAddress, client.BaseAddress);
    }

    [Fact]
    public void AddFclExSlackNet_CustomHttpClientName_Test()
    {
        const string customName = "CustomSlackClient";
        var baseAddress = new Uri("https://custom.slack.test/");
        var options = new HttpClientOptions { BaseAddress = baseAddress };

        using var provider = new ServiceCollection()
            .AddFclExSlackNet(c => c.UseApiToken("xoxb-test-token"), options, customName)
            .BuildServiceProvider();

        Assert.NotNull(provider.GetRequiredService<ISlackApiClient>());

        var factory = provider.GetRequiredService<IHttpClientFactory>();
        using var customClient = factory.CreateClient(customName);
        Assert.Equal(baseAddress, customClient.BaseAddress);

        using var defaultClient = factory.CreateClient(ServiceCollectionExtensions.HttpClientName);
        Assert.Null(defaultClient.BaseAddress);
    }

    [Fact]
    public void AddFclExSlackNetAspNet_RegistersServicesAndHttpClient_Test()
    {
        var configured = false;
        var baseAddress = new Uri("https://aspnet.slack.test/");
        var options = new HttpClientOptions { BaseAddress = baseAddress };

        using var provider = new ServiceCollection()
            .AddFclExSlackNetAspNet(c =>
            {
                configured = true;
                c.UseApiToken("xoxb-test-token");
            }, options, "AspNetSlackClient")
            .BuildServiceProvider();

        Assert.True(configured);
        Assert.NotNull(provider.GetRequiredService<ISlackApiClient>());
        Assert.NotNull(provider.GetRequiredService<ISlackRequestHandler>());

        var factory = provider.GetRequiredService<IHttpClientFactory>();
        using var client = factory.CreateClient("AspNetSlackClient");
        Assert.Equal(baseAddress, client.BaseAddress);
    }

    [Fact]
    public void AddFclExSlackNet_InvalidArguments_Throw_Test()
    {
        IServiceCollection nullServices = null!;
        Assert.Throws<ArgumentNullException>(() => nullServices.AddFclExSlackNet());
        Assert.Throws<ArgumentNullException>(() => nullServices.AddFclExSlackNetAspNet());

        var services = new ServiceCollection();
        Assert.Throws<ArgumentException>(() => services.AddFclExSlackNet(httpClientName: string.Empty));
        Assert.Throws<ArgumentException>(() => services.AddFclExSlackNetAspNet(httpClientName: string.Empty));
    }
}
