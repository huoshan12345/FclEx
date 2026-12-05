namespace FclEx.Caching;

/// <summary>
/// Configuration options for <see cref="HybridCacheBackend"/> (L1 local + L2 distributed caching).
/// </summary>
public sealed class HybridCacheOptions
{
    /// <summary>
    /// Gets or sets the expiration applied when backfilling L1 from an L2 hit, and the upper cap applied to L1
    /// on writes (<c>min(expiration, LocalExpiration)</c>). Defaults to 1 minute.
    /// </summary>
    public TimeSpan LocalExpiration { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Gets or sets whether L2 cache hits are written back to L1. Defaults to <see langword="true"/>.
    /// </summary>
    public bool WriteBackToLocalOnRead { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the configured <see cref="ICacheBackplane"/> (when available) is used to broadcast
    /// and receive L1 invalidation messages across nodes. Defaults to <see langword="true"/>.
    /// </summary>
    public bool EnableBackplane { get; set; } = true;

    /// <summary>
    /// Gets or sets whether exceptions thrown by <see cref="ICacheBackplane"/> during subscription or publishing
    /// should propagate to callers. Defaults to <see langword="false"/> (best-effort invalidation; <see cref="LocalExpiration"/> acts as the safety net).
    /// </summary>
    public bool ThrowOnBackplaneError { get; set; }

    internal HybridCacheOptions Freeze()
    {
        if (LocalExpiration <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(LocalExpiration), LocalExpiration, "LocalExpiration must be greater than TimeSpan.Zero.");

        return new HybridCacheOptions
        {
            LocalExpiration = LocalExpiration,
            WriteBackToLocalOnRead = WriteBackToLocalOnRead,
            EnableBackplane = EnableBackplane,
            ThrowOnBackplaneError = ThrowOnBackplaneError,
        };
    }
}
