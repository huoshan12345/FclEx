using System.Runtime.CompilerServices;

namespace FclEx.DependencyInjection;

/// <summary>
/// Compares <see cref="ServiceDescriptor"/> instances for structural equality, including both non-keyed and keyed
/// service registrations.
/// </summary>
/// <remarks>
/// Service keys are compared using <see cref="object.Equals(object?, object?)"/>, while implementation instances are
/// compared by reference identity (<see cref="object.ReferenceEquals(object?, object?)"/>).
/// </remarks>
public class ServiceDescriptorEqualityComparer : IEqualityComparer<ServiceDescriptor>
{
    /// <summary>
    /// Gets the default shared <see cref="ServiceDescriptorEqualityComparer"/> instance.
    /// </summary>
    public static ServiceDescriptorEqualityComparer Instance { get; } = new();

    /// <inheritdoc />
    public bool Equals(ServiceDescriptor? x, ServiceDescriptor? y)
    {
        if (ReferenceEquals(x, y)) return true;
        if (x is null || y is null) return false;
        if (x.GetType() != y.GetType()) return false;
        if (x.Lifetime != y.Lifetime
            || x.ServiceType != y.ServiceType
            || x.IsKeyedService != y.IsKeyedService)
        {
            return false;
        }

        if (x.IsKeyedService)
        {
            return Equals(x.ServiceKey, y.ServiceKey)
                && x.KeyedImplementationType == y.KeyedImplementationType
                && ReferenceEquals(x.KeyedImplementationInstance, y.KeyedImplementationInstance)
                && x.KeyedImplementationFactory == y.KeyedImplementationFactory;
        }

        return x.ImplementationType == y.ImplementationType
            && ReferenceEquals(x.ImplementationInstance, y.ImplementationInstance)
            && x.ImplementationFactory == y.ImplementationFactory;
    }

    /// <inheritdoc />
    public int GetHashCode(ServiceDescriptor obj)
    {
        Check.NotNull(obj);

        if (obj.IsKeyedService)
        {
            var keyedInstanceHash = obj.KeyedImplementationInstance is { } keyedInstance
                ? RuntimeHelpers.GetHashCode(keyedInstance)
                : 0;

            return HashCode.Combine(
                obj.Lifetime,
                obj.ServiceType,
                obj.IsKeyedService,
                obj.ServiceKey,
                obj.KeyedImplementationType,
                keyedInstanceHash,
                obj.KeyedImplementationFactory);
        }

        var instanceHash = obj.ImplementationInstance is { } instance
            ? RuntimeHelpers.GetHashCode(instance)
            : 0;

        return HashCode.Combine(
            obj.Lifetime,
            obj.ServiceType,
            obj.IsKeyedService,
            obj.ImplementationType,
            instanceHash,
            obj.ImplementationFactory);
    }
}
