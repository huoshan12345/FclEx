namespace FclEx.DependencyInjection;

public class ServiceScopeExtensionsTests
{
    [Fact]
    public void GetRequiredService_ResolvesFromScopeServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddScoped<ScopedItem>();

        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        var item1 = scope.GetRequiredService<ScopedItem>();
        var item2 = scope.ServiceProvider.GetRequiredService<ScopedItem>();

        Assert.Same(item1, item2);
    }

    [Fact]
    public void GetRequiredService_NullScope_ThrowsArgumentNullException()
    {
        IServiceScope nullScope = null!;

        var ex = Assert.Throws<ArgumentNullException>(() => nullScope.GetRequiredService<ScopedItem>());
        Assert.Equal("scope", ex.ParamName);
    }

    [Fact]
    public void GetRequiredService_UnregisteredService_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();
        using var provider = services.BuildServiceProvider(validateScopes: true);
        using var scope = provider.CreateScope();

        Assert.Throws<InvalidOperationException>(() => scope.GetRequiredService<ScopedItem>());
    }

    private sealed class ScopedItem;
}
