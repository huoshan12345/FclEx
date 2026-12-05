namespace FclEx.DependencyInjection;

public class ServiceCollectionExtensionsRegistrationTests
{
    [Theory]
    [InlineData(ServiceLifetime.Singleton)]
    [InlineData(ServiceLifetime.Scoped)]
    [InlineData(ServiceLifetime.Transient)]
    public void Add_RegistersServiceWithRequestedLifetime(ServiceLifetime lifetime)
    {
        var services = new ServiceCollection();
        var returned = services.Add<IService, ServiceImpl>(lifetime);

        Assert.Same(services, returned);
        var descriptor = Assert.Single(services);
        Assert.Equal(typeof(IService), descriptor.ServiceType);
        Assert.Equal(typeof(ServiceImpl), descriptor.ImplementationType);
        Assert.Equal(lifetime, descriptor.Lifetime);
    }

    [Fact]
    public void TryAdd_SkipsWhenServiceAlreadyRegistered()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IService, ServiceImpl>();

        var returned = services.TryAdd<IService, AlternateServiceImpl>(ServiceLifetime.Transient);

        Assert.Same(services, returned);
        var descriptor = Assert.Single(services);
        Assert.Equal(typeof(ServiceImpl), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Singleton, descriptor.Lifetime);
    }

    [Fact]
    public void TryAdd_RegistersWhenServiceNotYetRegistered()
    {
        var services = new ServiceCollection();

        services.TryAdd<IService, ServiceImpl>(ServiceLifetime.Scoped);

        var descriptor = Assert.Single(services);
        Assert.Equal(typeof(ServiceImpl), descriptor.ImplementationType);
        Assert.Equal(ServiceLifetime.Scoped, descriptor.Lifetime);
    }

    [Fact]
    public void AddAndTryAdd_InvalidArguments_ThrowExpectedExceptions()
    {
        IServiceCollection nullServices = null!;
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() => nullServices.Add<IService, ServiceImpl>(ServiceLifetime.Singleton));
        Assert.Throws<ArgumentOutOfRangeException>(() => services.Add<IService, ServiceImpl>((ServiceLifetime)999));

        Assert.Throws<ArgumentNullException>(() => nullServices.TryAdd<IService, ServiceImpl>(ServiceLifetime.Singleton));
        Assert.Throws<ArgumentOutOfRangeException>(() => services.TryAdd<IService, ServiceImpl>((ServiceLifetime)999));
    }

    [Fact]
    public void AddBy_SingleDependency_RespectsSingletonScopedAndTransientLifetimes()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new Dep1("a"));
        services.AddSingletonBy<SingleResult, Dep1>(d => new SingleResult(d.Value));
        services.AddScopedBy<ScopedResult, Dep1>(d => new ScopedResult(d.Value));
        services.AddTransientBy<TransientResult, Dep1>(d => new TransientResult(d.Value));

        using var provider = services.BuildServiceProvider(validateScopes: true);

        var s1 = provider.GetRequiredService<SingleResult>();
        var s2 = provider.GetRequiredService<SingleResult>();
        Assert.Same(s1, s2);
        Assert.Equal("a", s1.Value);

        using (var scope1 = provider.CreateScope())
        using (var scope2 = provider.CreateScope())
        {
            var sc1A = scope1.ServiceProvider.GetRequiredService<ScopedResult>();
            var sc1B = scope1.ServiceProvider.GetRequiredService<ScopedResult>();
            var sc2 = scope2.ServiceProvider.GetRequiredService<ScopedResult>();
            Assert.Same(sc1A, sc1B);
            Assert.NotSame(sc1A, sc2);
            Assert.Equal("a", sc1A.Value);
        }

        var t1 = provider.GetRequiredService<TransientResult>();
        var t2 = provider.GetRequiredService<TransientResult>();
        Assert.NotSame(t1, t2);
        Assert.Equal("a", t1.Value);
    }

    [Fact]
    public void TryAddBy_SingleAndMultipleDependencies_SkipsIfAlreadyRegistered()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new Dep1("a"));
        services.AddSingleton(new Dep2("b"));
        services.AddSingleton(new SingleResult("existing"));

        services.TryAddSingletonBy<SingleResult, Dep1>(d => new SingleResult(d.Value));
        services.TryAddScopedBy<ScopedResult, Dep1, Dep2>((d1, d2) => new ScopedResult(d1.Value + d2.Value));
        services.TryAddTransientBy<TransientResult, Dep1, Dep2>((d1, d2) => new TransientResult(d1.Value + d2.Value));

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        Assert.Equal("existing", provider.GetRequiredService<SingleResult>().Value);
        Assert.Equal("ab", scope.ServiceProvider.GetRequiredService<ScopedResult>().Value);
        Assert.Equal("ab", provider.GetRequiredService<TransientResult>().Value);
    }

    [Fact]
    public void AddBy_MultipleDependencies_ResolvesAllDependenciesInOrder()
    {
        var services = new ServiceCollection();
        services.AddSingleton(new Dep1("1"));
        services.AddSingleton(new Dep2("2"));
        services.AddSingleton(new Dep3("3"));

        services.AddSingletonBy<SingleResult, Dep1, Dep2, Dep3>((d1, d2, d3) => new SingleResult($"{d1.Value}-{d2.Value}-{d3.Value}"));

        using var provider = services.BuildServiceProvider(validateScopes: true);
        Assert.Equal("1-2-3", provider.GetRequiredService<SingleResult>().Value);
    }

    [Fact]
    public void AddByAndTryAddBy_NullArguments_ThrowEagerlyAtRegistration()
    {
        IServiceCollection nullServices = null!;
        var services = new ServiceCollection();

        Assert.Throws<ArgumentNullException>(() => nullServices.AddSingletonBy<SingleResult, Dep1>(d => new SingleResult(d.Value)));
        Assert.Throws<ArgumentNullException>(() => services.AddSingletonBy<SingleResult, Dep1>(null!));
        Assert.Throws<ArgumentNullException>(() => services.AddScopedBy<SingleResult, Dep1>(null!));
        Assert.Throws<ArgumentNullException>(() => services.AddTransientBy<SingleResult, Dep1>(null!));
        Assert.Throws<ArgumentNullException>(() => services.TryAddSingletonBy<SingleResult, Dep1>(null!));
        Assert.Throws<ArgumentNullException>(() => services.TryAddScopedBy<SingleResult, Dep1>(null!));
        Assert.Throws<ArgumentNullException>(() => services.TryAddTransientBy<SingleResult, Dep1>(null!));

        Assert.Throws<ArgumentNullException>(() => nullServices.AddSingletonBy<SingleResult, Dep1, Dep2>((d1, d2) => new SingleResult(d1.Value + d2.Value)));
        Assert.Throws<ArgumentNullException>(() => services.AddSingletonBy<SingleResult, Dep1, Dep2>(null!));
        Assert.Throws<ArgumentNullException>(() => services.TryAddTransientBy<SingleResult, Dep1, Dep2>(null!));
    }

    private interface IService;

    private sealed class ServiceImpl : IService;

    private sealed class AlternateServiceImpl : IService;

    private sealed record Dep1(string Value);

    private sealed record Dep2(string Value);

    private sealed record Dep3(string Value);

    private sealed class SingleResult(string value)
    {
        public string Value { get; } = value;
    }

    private sealed class ScopedResult(string value)
    {
        public string Value { get; } = value;
    }

    private sealed class TransientResult(string value)
    {
        public string Value { get; } = value;
    }
}
