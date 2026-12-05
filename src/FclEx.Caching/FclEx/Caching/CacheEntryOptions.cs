namespace FclEx.Caching;

/// <summary>
/// Per-entry options that override cache-level defaults for a single cache write or factory call.
/// </summary>
public readonly record struct CacheEntryOptions
{
    /// <summary>
    /// Gets or sets the absolute time-to-live relative to now. When <see langword="null"/>, the cache's default expiration is used.
    /// </summary>
    public TimeSpan? Expiration { get; init; }

    /// <summary>
    /// Gets or sets an optional maximum random jitter added to the expiration to reduce synchronized expiry spikes.
    /// When <see langword="null"/>, the cache's default jitter is used.
    /// </summary>
    public TimeSpan? Jitter { get; init; }

    /// <summary>
    /// Gets or sets whether a <see langword="null"/> value should be stored in the cache.
    /// When <see langword="null"/>, the cache's default null-caching policy is used.
    /// </summary>
    public bool? CacheNullValue { get; init; }

    /// <summary>
    /// Implicitly converts a <see cref="TimeSpan"/> expiration into a <see cref="CacheEntryOptions"/> instance.
    /// </summary>
    /// <param name="expiration">The absolute expiration relative to now.</param>
    public static implicit operator CacheEntryOptions(TimeSpan expiration) => new() { Expiration = expiration };
}
