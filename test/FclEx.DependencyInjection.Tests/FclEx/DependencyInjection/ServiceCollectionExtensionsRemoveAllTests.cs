namespace FclEx.DependencyInjection;

public class ServiceCollectionExtensionsRemoveAllTests
{
    [Fact]
    public void RemoveAll_RemovesAllMatchingDescriptorsAndPreservesOrderOfRemaining()
    {
        var keep1 = ServiceDescriptor.Singleton<IServiceB, ServiceB>();
        var keep2 = ServiceDescriptor.KeyedSingleton<IServiceA, ServiceA>("k");

        IServiceCollection services = new ServiceCollection();
        services.Add(ServiceDescriptor.Singleton<IServiceA, ServiceA>());
        services.Add(keep1);
        services.Add(ServiceDescriptor.Transient<IServiceA, ServiceA>());
        services.Add(keep2);

        var returned = services.RemoveAll(d => !d.IsKeyedService && d.ServiceType == typeof(IServiceA));

        Assert.Same(services, returned);
        Assert.Equal(2, services.Count);
        Assert.Same(keep1, services[0]);
        Assert.Same(keep2, services[1]);
    }

    [Fact]
    public void RemoveAll_WhenNoneMatch_LeavesCollectionUnchanged()
    {
        var existing = ServiceDescriptor.Singleton<IServiceA, ServiceA>();
        IServiceCollection services = new ServiceCollection();
        services.Add(existing);

        services.RemoveAll(d => d.ServiceType == typeof(IServiceB));

        Assert.Same(existing, Assert.Single(services));
    }

    [Fact]
    public void RemoveAll_EmptyCollection_ReturnsSameCollection()
    {
        var services = new ServiceCollection();

        var returned = services.RemoveAll(_ => true);

        Assert.Same(services, returned);
        Assert.Empty(services);
    }

    [Fact]
    public void RemoveAll_NullArguments_ThrowArgumentNullException()
    {
        IServiceCollection nullServices = null!;
        var services = new ServiceCollection();

        var ex1 = Assert.Throws<ArgumentNullException>(() => nullServices.RemoveAll(_ => true));
        Assert.Equal("services", ex1.ParamName);

        var ex2 = Assert.Throws<ArgumentNullException>(() => services.RemoveAll(null!));
        Assert.Equal("match", ex2.ParamName);
    }

    private interface IServiceA;

    private interface IServiceB;

    private sealed class ServiceA : IServiceA;

    private sealed class ServiceB : IServiceB;
}
