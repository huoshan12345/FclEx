using FclEx.DependencyInjection;

namespace FclEx.Aop;

public class DecorateTests
{
    [Fact]
    public void Decorate_WithAspectCore_Singleton_ResolvesDecoratedInstance()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDecoratedService, CoreService>();
        services.Decorate<IDecoratedService>(inner => new CoreServiceDecorator("aop:", inner));
        services.AddAop();

        using var provider = services.BuildDynamicProxyProvider();
        var first = provider.GetRequiredService<IDecoratedService>();
        var second = provider.GetRequiredService<IDecoratedService>();

        Assert.Same(first, second);
        Assert.Equal("aop:core", first.GetValue());
    }

    [Fact]
    public void Decorate_WithAspectCore_Scoped_PreservesScopeAndDisposesInner()
    {
        var services = new ServiceCollection();
        services.AddScoped<IDecoratedService, CoreService>();
        services.Decorate<IDecoratedService>(inner => new CoreServiceDecorator("scoped:", inner));
        services.AddAop();

        using var provider = services.BuildDynamicProxyProvider();

        CoreService inner1;
        using (var scope1 = provider.CreateScope())
        {
            var first = scope1.ServiceProvider.GetRequiredService<IDecoratedService>();
            var second = scope1.ServiceProvider.GetRequiredService<IDecoratedService>();
            Assert.Same(first, second);
            Assert.Equal("scoped:core", first.GetValue());

            var decorator = Assert.IsType<CoreServiceDecorator>(first);
            inner1 = Assert.IsAssignableFrom<CoreService>(decorator.Inner);
            Assert.False(inner1.IsDisposed);
        }

        Assert.True(inner1.IsDisposed);

        using (var scope2 = provider.CreateScope())
        {
            var resolved = scope2.ServiceProvider.GetRequiredService<IDecoratedService>();
            var decorator = Assert.IsType<CoreServiceDecorator>(resolved);
            Assert.NotSame(inner1, decorator.Inner);
        }
    }

    [Fact]
    public void Decorate_WithAspectCore_ChainedAndTransient_Works()
    {
        var services = new ServiceCollection();
        services.AddTransient<IDecoratedService, CoreService>();
        services.Decorate<IDecoratedService>(inner => new CoreServiceDecorator("first:", inner));
        services.Decorate<IDecoratedService>(inner => new CoreServiceDecorator("second:", inner));
        services.AddAop();

        using var provider = services.BuildDynamicProxyProvider();
        var first = provider.GetRequiredService<IDecoratedService>();
        var second = provider.GetRequiredService<IDecoratedService>();

        Assert.NotSame(first, second);
        Assert.Equal("second:first:core", first.GetValue());
    }

    [Fact]
    public void Decorate_WithAspectCore_InnerServiceWithInterceptor_StillAppliesInterceptor()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IInterceptedService, InterceptedService>();
        services.Decorate<IInterceptedService>(inner => new InterceptedServiceDecorator("wrap:", inner));
        services.AddAop();

        using var provider = services.BuildDynamicProxyProvider();
        var resolved = provider.GetRequiredService<IInterceptedService>();

        Assert.Equal("wrap:core+class", resolved.GetValue());
    }

    public interface IDecoratedService
    {
        string GetValue();
    }

    public class CoreService : IDecoratedService, IDisposable
    {
        public bool IsDisposed { get; private set; }

        public virtual string GetValue() => "core";

        public void Dispose() => IsDisposed = true;
    }

    public class CoreServiceDecorator(string prefix, IDecoratedService inner) : IDecoratedService
    {
        public IDecoratedService Inner { get; } = inner;

        public virtual string GetValue() => prefix + Inner.GetValue();
    }

    public sealed class AppendSuffixInterceptorAttribute(string suffix) : AbstractInterceptorAttribute
    {
        public override async Task Invoke(AspectContext context, AspectDelegate next)
        {
            await next(context);
            if (context.ReturnValue is string s)
            {
                context.ReturnValue = s + suffix;
            }
        }
    }

    public interface IInterceptedService
    {
        string GetValue();
    }

    public class InterceptedService : IInterceptedService
    {
        [AppendSuffixInterceptor("+class")]
        public virtual string GetValue() => "core";
    }

    public class InterceptedServiceDecorator(string prefix, IInterceptedService inner) : IInterceptedService
    {
        public virtual string GetValue() => prefix + inner.GetValue();
    }
}
