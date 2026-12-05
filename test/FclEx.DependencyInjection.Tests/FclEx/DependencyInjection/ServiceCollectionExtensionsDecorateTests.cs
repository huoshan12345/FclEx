namespace FclEx.DependencyInjection;

public class ServiceCollectionExtensionsDecorateTests
{
    [Fact]
    public void Decorate_ImplementationTypeSingleton_PreservesSingletonLifetimeAndDisposesInner()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IGreeter, SimpleGreeter>();
        services.Decorate<IGreeter>(inner => new PrefixGreeter("wrap:", inner));

        SimpleGreeter innerRef;
        using (var provider = services.BuildServiceProvider(validateScopes: true))
        {
            var first = provider.GetRequiredService<IGreeter>();
            var second = provider.GetRequiredService<IGreeter>();

            Assert.Same(first, second);
            Assert.Equal("wrap:hello", first.Greet());

            var wrapper = Assert.IsType<PrefixGreeter>(first);
            innerRef = Assert.IsType<SimpleGreeter>(wrapper.Inner);
            Assert.False(innerRef.IsDisposed);
        }

        Assert.True(innerRef.IsDisposed);
    }

    [Fact]
    public void Decorate_ImplementationInstance_DecoratesExistingInstance()
    {
        var instance = new SimpleGreeter("inst");
        var services = new ServiceCollection();
        services.AddSingleton<IGreeter>(instance);
        services.Decorate<IGreeter>(inner => new PrefixGreeter("wrap:", inner));

        using var provider = services.BuildServiceProvider(validateScopes: true);
        var resolved = Assert.IsType<PrefixGreeter>(provider.GetRequiredService<IGreeter>());

        Assert.Same(instance, resolved.Inner);
        Assert.Equal("wrap:inst", resolved.Greet());
    }

    [Fact]
    public void Decorate_ImplementationFactory_ResolvesLateRegisteredDependency()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IGreeter>(sp => new DependentGreeter(sp.GetRequiredService<ScopedToken>()));
        services.Decorate<IGreeter>(inner => new PrefixGreeter("wrap:", inner));
        // Registered AFTER Decorate to prove no premature BuildServiceProvider occurs.
        services.AddSingleton(new ScopedToken("late"));

        using var provider = services.BuildServiceProvider(validateScopes: true);
        Assert.Equal("wrap:late", provider.GetRequiredService<IGreeter>().Greet());
    }

    [Fact]
    public void Decorate_ScopedService_SharesCallerScopeAndDisposesWithScope()
    {
        var services = new ServiceCollection();
        services.AddScoped<ScopedToken>();
        services.AddScoped<IGreeter, DependentGreeter>();
        services.Decorate<IGreeter>((inner, sp) => new ScopedAwareDecorator(inner, sp.GetRequiredService<ScopedToken>()));

        using var provider = services.BuildServiceProvider(validateScopes: true);

        DependentGreeter inner1;
        DependentGreeter inner2;

        using (var scope1 = provider.CreateScope())
        {
            var token = scope1.ServiceProvider.GetRequiredService<ScopedToken>();
            var first = Assert.IsType<ScopedAwareDecorator>(scope1.ServiceProvider.GetRequiredService<IGreeter>());
            var second = scope1.ServiceProvider.GetRequiredService<IGreeter>();

            Assert.Same(first, second);
            Assert.Same(token, first.Token);
            inner1 = Assert.IsType<DependentGreeter>(first.Inner);
            Assert.Same(token, inner1.Token);
            Assert.False(inner1.IsDisposed);
        }

        Assert.True(inner1.IsDisposed);

        using (var scope2 = provider.CreateScope())
        {
            var first = Assert.IsType<ScopedAwareDecorator>(scope2.ServiceProvider.GetRequiredService<IGreeter>());
            inner2 = Assert.IsType<DependentGreeter>(first.Inner);
            Assert.NotSame(inner1, inner2);
            Assert.False(inner2.IsDisposed);
        }

        Assert.True(inner2.IsDisposed);
    }

    [Fact]
    public void Decorate_TransientService_CreatesNewInnerAndDecoratorPerResolution()
    {
        var services = new ServiceCollection();
        services.AddTransient<IGreeter, SimpleGreeter>();
        services.Decorate<IGreeter>(inner => new PrefixGreeter("t:", inner));

        using var provider = services.BuildServiceProvider(validateScopes: true);
        var first = Assert.IsType<PrefixGreeter>(provider.GetRequiredService<IGreeter>());
        var second = Assert.IsType<PrefixGreeter>(provider.GetRequiredService<IGreeter>());

        Assert.NotSame(first, second);
        Assert.NotSame(first.Inner, second.Inner);
    }

    [Fact]
    public void Decorate_ExplicitLifetimeOverride_KeepsInnerSingletonWhenOuterIsTransient()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IGreeter, SimpleGreeter>();
        services.Decorate<IGreeter>(inner => new PrefixGreeter("t:", inner), ServiceLifetime.Transient);

        using var provider = services.BuildServiceProvider(validateScopes: true);
        var first = Assert.IsType<PrefixGreeter>(provider.GetRequiredService<IGreeter>());
        var second = Assert.IsType<PrefixGreeter>(provider.GetRequiredService<IGreeter>());

        Assert.NotSame(first, second);
        Assert.Same(first.Inner, second.Inner);
    }

    [Fact]
    public void Decorate_ChainedCalls_NestInRegistrationOrder()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IGreeter>(new SimpleGreeter("core"));
        services.Decorate<IGreeter>(inner => new PrefixGreeter("first:", inner));
        services.Decorate<IGreeter>(inner => new PrefixGreeter("second:", inner));

        using var provider = services.BuildServiceProvider(validateScopes: true);
        Assert.Equal("second:first:core", provider.GetRequiredService<IGreeter>().Greet());
    }

    [Fact]
    public void Decorate_MultipleRegistrations_DecoratesLatestInPlaceWithoutDuplicatingEnumerable()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IGreeter>(new SimpleGreeter("one"));
        services.AddSingleton<IGreeter>(new SimpleGreeter("two"));
        services.AddKeyedSingleton<IGreeter>("k", new SimpleGreeter("keyed"));

        services.Decorate<IGreeter>(inner => new PrefixGreeter("decorated:", inner));

        using var provider = services.BuildServiceProvider(validateScopes: true);
        var all = provider.GetServices<IGreeter>().Select(g => g.Greet()).ToArray();

        Assert.Equal(["one", "decorated:two"], all);
        Assert.Equal("decorated:two", provider.GetRequiredService<IGreeter>().Greet());
        Assert.Equal("keyed", provider.GetRequiredKeyedService<IGreeter>("k").Greet());
    }

    [Fact]
    public void Decorate_NoNonKeyedRegistration_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        services.AddKeyedSingleton<IGreeter>("k", new SimpleGreeter("keyed"));

        Assert.Throws<InvalidOperationException>(() =>
            services.Decorate<IGreeter>(inner => new PrefixGreeter("w:", inner)));
    }

    [Fact]
    public void Decorate_InvalidArguments_ThrowExpectedExceptions()
    {
        IServiceCollection nullServices = null!;
        var services = new ServiceCollection();
        services.AddSingleton<IGreeter, SimpleGreeter>();

        Assert.Throws<ArgumentNullException>(() => nullServices.Decorate<IGreeter>(x => x));
        Assert.Throws<ArgumentNullException>(() => services.Decorate<IGreeter>((Func<IGreeter, IGreeter>)null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => services.Decorate<IGreeter>(x => x, (ServiceLifetime)999));

        Assert.Throws<ArgumentNullException>(() => nullServices.Decorate<IGreeter>((x, _) => x));
        Assert.Throws<ArgumentNullException>(() => services.Decorate<IGreeter>((Func<IGreeter, IServiceProvider, IGreeter>)null!));
        Assert.Throws<ArgumentOutOfRangeException>(() => services.Decorate<IGreeter>((x, _) => x, (ServiceLifetime)999));
    }

    private interface IGreeter
    {
        string Greet();
    }

    private sealed class SimpleGreeter(string text = "hello") : IGreeter, IDisposable
    {
        public bool IsDisposed { get; private set; }

        public string Greet() => text;

        public void Dispose() => IsDisposed = true;
    }

    private sealed class PrefixGreeter(string prefix, IGreeter inner) : IGreeter
    {
        public IGreeter Inner { get; } = inner;

        public string Greet() => prefix + Inner.Greet();
    }

    private sealed class ScopedToken(string? id = null)
    {
        public string Id { get; } = id ?? Guid.NewGuid().ToString("N");
    }

    private sealed class DependentGreeter(ScopedToken token) : IGreeter, IDisposable
    {
        public ScopedToken Token { get; } = token;

        public bool IsDisposed { get; private set; }

        public string Greet() => Token.Id;

        public void Dispose() => IsDisposed = true;
    }

    private sealed class ScopedAwareDecorator(IGreeter inner, ScopedToken token) : IGreeter
    {
        public IGreeter Inner { get; } = inner;

        public ScopedToken Token { get; } = token;

        public string Greet() => $"{Token.Id}:{Inner.Greet()}";
    }
}
