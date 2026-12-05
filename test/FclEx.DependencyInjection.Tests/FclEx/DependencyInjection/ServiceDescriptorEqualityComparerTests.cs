namespace FclEx.DependencyInjection;

public class ServiceDescriptorEqualityComparerTests
{
    private static readonly ServiceDescriptorEqualityComparer Comparer = ServiceDescriptorEqualityComparer.Instance;

    [Fact]
    public void Equals_NullAndReferenceIdentity_HandledCorrectly()
    {
        var descriptor = ServiceDescriptor.Singleton<ISampleService, SampleService>();

        Assert.True(Comparer.Equals(null, null));
        Assert.False(Comparer.Equals(descriptor, null));
        Assert.False(Comparer.Equals(null, descriptor));
        Assert.True(Comparer.Equals(descriptor, descriptor));
    }

    [Fact]
    public void EqualsAndGetHashCode_NonKeyedImplementationType_ComparesLifetimeServiceAndImplementation()
    {
        var a = ServiceDescriptor.Singleton<ISampleService, SampleService>();
        var b = ServiceDescriptor.Singleton<ISampleService, SampleService>();
        var diffLifetime = ServiceDescriptor.Scoped<ISampleService, SampleService>();
        var diffImpl = ServiceDescriptor.Singleton<ISampleService, AlternateSampleService>();
        var diffService = ServiceDescriptor.Singleton<SampleService, SampleService>();

        Assert.True(Comparer.Equals(a, b));
        Assert.Equal(Comparer.GetHashCode(a), Comparer.GetHashCode(b));

        Assert.False(Comparer.Equals(a, diffLifetime));
        Assert.False(Comparer.Equals(a, diffImpl));
        Assert.False(Comparer.Equals(a, diffService));
    }

    [Fact]
    public void EqualsAndGetHashCode_NonKeyedInstance_UsesReferenceEquality()
    {
        var instance1 = new ValueEqualService("same");
        var instance2 = new ValueEqualService("same");

        var a = ServiceDescriptor.Singleton<ISampleService>(instance1);
        var b = ServiceDescriptor.Singleton<ISampleService>(instance1);
        var c = ServiceDescriptor.Singleton<ISampleService>(instance2);

        Assert.True(Comparer.Equals(a, b));
        Assert.Equal(Comparer.GetHashCode(a), Comparer.GetHashCode(b));
        Assert.False(Comparer.Equals(a, c));
    }

    [Fact]
    public void EqualsAndGetHashCode_NonKeyedFactory_ComparesDelegateEquality()
    {
        Func<IServiceProvider, object> factory1 = _ => new SampleService();
        Func<IServiceProvider, object> factory2 = _ => new SampleService();

        var a = ServiceDescriptor.Describe(typeof(ISampleService), factory1, ServiceLifetime.Transient);
        var b = ServiceDescriptor.Describe(typeof(ISampleService), factory1, ServiceLifetime.Transient);
        var c = ServiceDescriptor.Describe(typeof(ISampleService), factory2, ServiceLifetime.Transient);

        Assert.True(Comparer.Equals(a, b));
        Assert.Equal(Comparer.GetHashCode(a), Comparer.GetHashCode(b));
        Assert.False(Comparer.Equals(a, c));
    }

    [Fact]
    public void EqualsAndGetHashCode_KeyedServices_CompareWithoutThrowing()
    {
        var key1 = string.Concat("my", "-key");
        var key2 = string.Concat("my", "-key");
        var instance1 = new ValueEqualService("same");
        var instance2 = new ValueEqualService("same");
        Func<IServiceProvider, object?, object> factory1 = (_, _) => new SampleService();
        Func<IServiceProvider, object?, object> factory2 = (_, _) => new SampleService();

        var keyedTypeA = ServiceDescriptor.KeyedSingleton<ISampleService, SampleService>(key1);
        var keyedTypeB = ServiceDescriptor.KeyedSingleton<ISampleService, SampleService>(key2);
        var keyedTypeDiffKey = ServiceDescriptor.KeyedSingleton<ISampleService, SampleService>("other");
        var keyedTypeDiffLifetime = ServiceDescriptor.KeyedScoped<ISampleService, SampleService>(key1);
        var nonKeyedType = ServiceDescriptor.Singleton<ISampleService, SampleService>();

        Assert.True(Comparer.Equals(keyedTypeA, keyedTypeB));
        Assert.Equal(Comparer.GetHashCode(keyedTypeA), Comparer.GetHashCode(keyedTypeB));
        Assert.False(Comparer.Equals(keyedTypeA, keyedTypeDiffKey));
        Assert.False(Comparer.Equals(keyedTypeA, keyedTypeDiffLifetime));
        Assert.False(Comparer.Equals(keyedTypeA, nonKeyedType));
        Assert.False(Comparer.Equals(nonKeyedType, keyedTypeA));

        var keyedInstA = ServiceDescriptor.KeyedSingleton<ISampleService>(key1, instance1);
        var keyedInstB = ServiceDescriptor.KeyedSingleton<ISampleService>(key2, instance1);
        var keyedInstDiff = ServiceDescriptor.KeyedSingleton<ISampleService>(key1, instance2);

        Assert.True(Comparer.Equals(keyedInstA, keyedInstB));
        Assert.Equal(Comparer.GetHashCode(keyedInstA), Comparer.GetHashCode(keyedInstB));
        Assert.False(Comparer.Equals(keyedInstA, keyedInstDiff));

        var keyedFactoryA = ServiceDescriptor.DescribeKeyed(typeof(ISampleService), key1, factory1, ServiceLifetime.Transient);
        var keyedFactoryB = ServiceDescriptor.DescribeKeyed(typeof(ISampleService), key2, factory1, ServiceLifetime.Transient);
        var keyedFactoryDiff = ServiceDescriptor.DescribeKeyed(typeof(ISampleService), key1, factory2, ServiceLifetime.Transient);

        Assert.True(Comparer.Equals(keyedFactoryA, keyedFactoryB));
        Assert.Equal(Comparer.GetHashCode(keyedFactoryA), Comparer.GetHashCode(keyedFactoryB));
        Assert.False(Comparer.Equals(keyedFactoryA, keyedFactoryDiff));
    }

    [Fact]
    public void GetHashCode_Null_ThrowsArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => Comparer.GetHashCode(null!));
    }

    private interface ISampleService;

    private sealed class SampleService : ISampleService;

    private sealed class AlternateSampleService : ISampleService;

    private sealed class ValueEqualService(string value) : ISampleService
    {
        public string Value { get; } = value;

        public override bool Equals(object? obj) => obj is ValueEqualService other && Value == other.Value;

        public override int GetHashCode() => Value.GetHashCode();
    }
}
