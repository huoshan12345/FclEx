namespace FclEx.Options;

public class ServiceProviderExtensionsTests
{
    [Fact]
    public void GetOptions_Default_WorksWithoutParameterlessConstructor()
    {
        var services = new ServiceCollection();
        services.AddOptionsInstance((_, _) => new CustomCtorOptions("default-val"));

        using var provider = services.BuildServiceProvider(validateScopes: true);
        var options = provider.GetOptions<CustomCtorOptions>();

        Assert.Equal("default-val", options.Value);
    }

    [Fact]
    public void GetOptions_Named_ResolvesFromRootAndScopedProviders()
    {
        var services = new ServiceCollection();
        services.AddOptionsInstance((_, name) => new CustomCtorOptions(name));
        services.Configure<CustomCtorOptions>("alpha", o => o.Value += ":configured");
        services.Configure<CustomCtorOptions>(o => o.Value += "default:configured");

        using var provider = services.BuildServiceProvider(validateScopes: true);

        Assert.Equal("alpha:configured", provider.GetOptions<CustomCtorOptions>("alpha").Value);
        Assert.Equal("beta", provider.GetOptions<CustomCtorOptions>("beta").Value);
        Assert.Equal("default:configured", provider.GetOptions<CustomCtorOptions>(null).Value);

        using var scope = provider.CreateScope();
        Assert.Equal("alpha:configured", scope.ServiceProvider.GetOptions<CustomCtorOptions>("alpha").Value);
    }

    [Fact]
    public void GetOptions_NullProvider_ThrowsArgumentNullException()
    {
        IServiceProvider nullProvider = null!;

        Assert.Throws<ArgumentNullException>(() => nullProvider.GetOptions<CustomCtorOptions>());
        Assert.Throws<ArgumentNullException>(() => nullProvider.GetOptions<CustomCtorOptions>("alpha"));
    }

    [Fact]
    public void Configure_UnnamedAndNamed_ConfiguresUsingResolvedService()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new SuffixService("-svc"));
        services.Configure<SampleOptions, SuffixService>((o, svc) => o.Value = "default" + svc.Suffix);
        services.Configure<SampleOptions, SuffixService>("named", (o, svc) => o.Value = "named" + svc.Suffix);
        services.Configure<SampleOptions, SuffixService>(null, (o, svc) => o.Extra = "null-name" + svc.Suffix);

        using var provider = services.BuildServiceProvider(validateScopes: true);

        var defaultOpts = provider.GetOptions<SampleOptions>();
        var namedOpts = provider.GetOptions<SampleOptions>("named");

        Assert.Equal("default-svc", defaultOpts.Value);
        Assert.Equal("null-name-svc", defaultOpts.Extra);
        Assert.Equal("named-svc", namedOpts.Value);
        Assert.Null(namedOpts.Extra);
    }

    [Fact]
    public void Configure_NullArguments_ThrowArgumentNullException()
    {
        IServiceCollection nullServices = null!;
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() =>
            nullServices.Configure<SampleOptions, SuffixService>((_, _) => { }));
        Assert.Throws<ArgumentNullException>(() =>
            services.Configure<SampleOptions, SuffixService>(null!));

        Assert.Throws<ArgumentNullException>(() =>
            nullServices.Configure<SampleOptions, SuffixService>("named", (_, _) => { }));
        Assert.Throws<ArgumentNullException>(() =>
            services.Configure<SampleOptions, SuffixService>("named", null!));
    }

    private sealed class CustomCtorOptions(string value)
    {
        public string Value { get; set; } = value;
    }

    private sealed class SampleOptions
    {
        public string? Value { get; set; }

        public string? Extra { get; set; }
    }

    private sealed class SuffixService(string suffix)
    {
        public string Suffix { get; } = suffix;
    }
}
