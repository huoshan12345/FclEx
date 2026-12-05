namespace FclEx.Caching;

/// <summary>
/// Well-known built-in cache backend names.
/// </summary>
public static class CacheBackendNames
{
    /// <summary>
    /// The default in-memory cache backend name.
    /// </summary>
    public const string Memory = "memory";

    /// <summary>
    /// The default multi-level (L1 + L2) hybrid cache backend name.
    /// </summary>
    public const string Hybrid = "hybrid";
}
