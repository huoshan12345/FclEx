namespace FclEx.Options;

public class ServiceCollectionExtensionsAddOptionsInstanceTests
{
    [Fact]
    public void AddOptionsInstance_Factory_AutoRegistersOptionsAndRunsConfigurePostConfigureAndValidate()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new PrefixDependency("init:"));
        // Intentionally do NOT call services.AddOptions() beforehand.
        services.AddOptionsInstance((sp, name) =>
        {
            var dep = sp.GetRequiredService<PrefixDependency>();
            return new NonDefaultCtorOptions($"{dep.Prefix}{name}");
        });
        services.Configure<NonDefaultCtorOptions>(o => o.Steps.Add("configure"));
        services.PostConfigure<NonDefaultCtorOptions>(o => o.Steps.Add("post"));
        services.AddSingleton<IValidateOptions<NonDefaultCtorOptions>>(new RejectEmptyTagValidator());

        using var provider = services.BuildServiceProvider(validateScopes: true);
        var options = provider.GetRequiredService<IOptions<NonDefaultCtorOptions>>().Value;

        Assert.Equal("init:", options.Tag);
        Assert.Equal(["configure", "post"], options.Steps);
    }

    [Fact]
    public void AddOptionsInstance_Factory_ValidationFailure_ThrowsOptionsValidationException()
    {
        var services = new ServiceCollection();
        services.AddOptionsInstance((_, _) => new NonDefaultCtorOptions(string.Empty));
        services.AddSingleton<IValidateOptions<NonDefaultCtorOptions>>(new RejectEmptyTagValidator());

        using var provider = services.BuildServiceProvider(validateScopes: true);
        Assert.Throws<OptionsValidationException>(() =>
            provider.GetRequiredService<IOptions<NonDefaultCtorOptions>>().Value);
    }

    [Fact]
    public void AddOptionsInstance_Factory_SupportsDistinctNamedOptions()
    {
        var services = new ServiceCollection();
        services.AddOptionsInstance((_, name) => new NonDefaultCtorOptions(name));
        services.Configure<NonDefaultCtorOptions>("first", o => o.Steps.Add("first-cfg"));
        services.Configure<NonDefaultCtorOptions>("second", o => o.Steps.Add("second-cfg"));

        using var provider = services.BuildServiceProvider(validateScopes: true);
        var monitor = provider.GetRequiredService<IOptionsMonitor<NonDefaultCtorOptions>>();

        var first = monitor.Get("first");
        var second = monitor.Get("second");

        Assert.NotSame(first, second);
        Assert.Equal("first", first.Tag);
        Assert.Equal(["first-cfg"], first.Steps);
        Assert.Equal("second", second.Tag);
        Assert.Equal(["second-cfg"], second.Steps);
    }

    [Fact]
    public void AddOptionsInstance_Factory_RegistersTransientFactorySupportingScopedDependenciesAndSnapshot()
    {
        var services = new ServiceCollection();
        services.AddScoped<ScopedToken>();
        services.AddScoped<IConfigureOptions<NonDefaultCtorOptions>, ScopedOptionsConfigurator>();
        services.AddOptionsInstance((sp, _) => new NonDefaultCtorOptions(sp.GetRequiredService<ScopedToken>().Id));

        var factoryDescriptor = Assert.Single(services, d => d.ServiceType == typeof(IOptionsFactory<NonDefaultCtorOptions>));
        Assert.Equal(ServiceLifetime.Transient, factoryDescriptor.Lifetime);

        using var provider = services.BuildServiceProvider(validateScopes: true);

        string id1;
        string id2;

        using (var scope1 = provider.CreateScope())
        {
            var token = scope1.ServiceProvider.GetRequiredService<ScopedToken>();
            var snap = scope1.ServiceProvider.GetRequiredService<IOptionsSnapshot<NonDefaultCtorOptions>>().Value;
            id1 = token.Id;
            Assert.Equal(token.Id, snap.Tag);
            Assert.Equal([$"scoped:{token.Id}"], snap.Steps);
        }

        using (var scope2 = provider.CreateScope())
        {
            var token = scope2.ServiceProvider.GetRequiredService<ScopedToken>();
            var snap = scope2.ServiceProvider.GetRequiredService<IOptionsSnapshot<NonDefaultCtorOptions>>().Value;
            id2 = token.Id;
            Assert.NotEqual(id1, id2);
            Assert.Equal(token.Id, snap.Tag);
            Assert.Equal([$"scoped:{token.Id}"], snap.Steps);
        }
    }

    [Fact]
    public void AddOptionsInstance_Factory_CalledTwice_ReplacesPreviousFactoryRegistration()
    {
        var services = new ServiceCollection();
        services.AddOptionsInstance((_, _) => new NonDefaultCtorOptions("first"));
        services.AddOptionsInstance((_, _) => new NonDefaultCtorOptions("second"));

        Assert.Single(services, d => d.ServiceType == typeof(IOptionsFactory<NonDefaultCtorOptions>));

        using var provider = services.BuildServiceProvider(validateScopes: true);
        Assert.Equal("second", provider.GetRequiredService<IOptions<NonDefaultCtorOptions>>().Value.Tag);
    }

    [Fact]
    public void AddOptionsInstance_PrebuiltInstance_WrapsViaOptionsCreateWithoutRunningConfigure()
    {
        var prebuilt = new NonDefaultCtorOptions("fixed");
        var services = new ServiceCollection();
        services.Configure<NonDefaultCtorOptions>(o => o.Steps.Add("should-not-run"));
        services.AddOptionsInstance(prebuilt);

        using var provider = services.BuildServiceProvider(validateScopes: true);
        var resolved1 = provider.GetRequiredService<IOptions<NonDefaultCtorOptions>>().Value;
        var resolved2 = provider.GetRequiredService<IOptions<NonDefaultCtorOptions>>().Value;

        Assert.Same(prebuilt, resolved1);
        Assert.Same(prebuilt, resolved2);
        Assert.Empty(resolved1.Steps);
    }

    [Fact]
    public void AddOptionsInstance_AndInstanceOptionsFactory_NullArguments_ThrowArgumentNullException()
    {
        IServiceCollection nullServices = null!;
        var services = new ServiceCollection();
        using var provider = services.BuildServiceProvider();

        Assert.Throws<ArgumentNullException>(() =>
            nullServices.AddOptionsInstance((_, _) => new NonDefaultCtorOptions("x")));
        Assert.Throws<ArgumentNullException>(() =>
            services.AddOptionsInstance<NonDefaultCtorOptions>((Func<IServiceProvider, string, NonDefaultCtorOptions>)null!));

        Assert.Throws<ArgumentNullException>(() =>
            nullServices.AddOptionsInstance(new NonDefaultCtorOptions("x")));
        Assert.Throws<ArgumentNullException>(() =>
            services.AddOptionsInstance<NonDefaultCtorOptions>((NonDefaultCtorOptions)null!));

        Assert.Throws<ArgumentNullException>(() =>
            new InstanceOptionsFactory<NonDefaultCtorOptions>(null!, (_, _) => new NonDefaultCtorOptions("x")));
        Assert.Throws<ArgumentNullException>(() =>
            new InstanceOptionsFactory<NonDefaultCtorOptions>(provider, null!));
    }

    private sealed class NonDefaultCtorOptions(string tag)
    {
        public string Tag { get; } = tag;

        public List<string> Steps { get; } = [];
    }

    private sealed record PrefixDependency(string Prefix);

    private sealed class ScopedToken
    {
        public string Id { get; } = Guid.NewGuid().ToString("N");
    }

    private sealed class ScopedOptionsConfigurator(ScopedToken token) : IConfigureOptions<NonDefaultCtorOptions>
    {
        public void Configure(NonDefaultCtorOptions options)
        {
            options.Steps.Add($"scoped:{token.Id}");
        }
    }

    private sealed class RejectEmptyTagValidator : IValidateOptions<NonDefaultCtorOptions>
    {
        public ValidateOptionsResult Validate(string? name, NonDefaultCtorOptions options)
        {
            return string.IsNullOrEmpty(options.Tag)
                ? ValidateOptionsResult.Fail("Tag cannot be empty.")
                : ValidateOptionsResult.Success;
        }
    }
}
