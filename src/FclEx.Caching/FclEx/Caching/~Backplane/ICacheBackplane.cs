namespace FclEx.Caching;

/// <summary>
/// Identifies the kind of local cache invalidation broadcast over an <see cref="ICacheBackplane"/>.
/// </summary>
public enum CacheInvalidationKind
{
    /// <summary>
    /// Evict specific full storage keys from the local (L1) cache.
    /// </summary>
    RemoveKeys = 0,

    /// <summary>
    /// Evict all keys matching a prefix from the local (L1) cache.
    /// </summary>
    RemoveByPrefix = 1,
}

/// <summary>
/// Message broadcast across nodes by <see cref="ICacheBackplane"/> to evict stale local (L1) entries.
/// </summary>
public sealed record CacheInvalidationMessage
{
    /// <summary>
    /// Gets the unique identifier of the node/backend instance that originated this message.
    /// Receivers ignore messages whose <see cref="SenderId"/> matches their own.
    /// </summary>
    public string SenderId { get; init; } = string.Empty;

    /// <summary>
    /// Gets the invalidation operation kind.
    /// </summary>
    public CacheInvalidationKind Kind { get; init; }

    /// <summary>
    /// Gets the full storage keys to evict when <see cref="Kind"/> is <see cref="CacheInvalidationKind.RemoveKeys"/>.
    /// </summary>
    public string[] Keys { get; init; } = [];

    /// <summary>
    /// Gets the key prefix to evict when <see cref="Kind"/> is <see cref="CacheInvalidationKind.RemoveByPrefix"/>.
    /// </summary>
    public string? Prefix { get; init; }
}

/// <summary>
/// Pub/Sub backplane used by <see cref="HybridCacheBackend"/> to broadcast local (L1) cache invalidations across instances.
/// </summary>
public interface ICacheBackplane : IDisposable, IAsyncDisposable
{
    /// <summary>
    /// Subscribes a handler to receive invalidation messages published by other nodes.
    /// </summary>
    Task SubscribeAsync(Func<CacheInvalidationMessage, Task> handler, CancellationToken cancellationToken = default);

    /// <summary>
    /// Publishes an invalidation message to subscribed nodes.
    /// </summary>
    Task PublishAsync(CacheInvalidationMessage message, CancellationToken cancellationToken = default);
}
