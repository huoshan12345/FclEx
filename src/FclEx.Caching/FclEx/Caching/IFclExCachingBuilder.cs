namespace FclEx.Caching;

/// <summary>
/// Builder used to configure cache backends, serializers, and related services for <c>FclEx.Caching</c>.
/// </summary>
public interface IFclExCachingBuilder
{
    /// <summary>
    /// Gets the underlying <see cref="IServiceCollection"/>.
    /// </summary>
    IServiceCollection Services { get; }
}

internal sealed class FclExCachingBuilder(IServiceCollection services) : IFclExCachingBuilder
{
    public IServiceCollection Services { get; } = Check.NotNull(services);
}
