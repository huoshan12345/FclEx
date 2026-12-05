namespace FclEx.Caching.Redis;

/// <summary>
/// Represents a registered configuration callback for one or all typed Redis collections.
/// </summary>
public sealed record RedisCollectionConfigurator(string Name, Action<RedisCollectionOptions> Action)
{
    /// <summary>
    /// Initializes a configurator that applies to all typed Redis collections.
    /// </summary>
    public RedisCollectionConfigurator(Action<RedisCollectionOptions> action)
        : this(string.Empty, Check.NotNull(action))
    {
    }
}
