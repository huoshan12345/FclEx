namespace FclEx.Configuration.Json;

/// <summary>
/// Specifies how a configuration source replacement operation behaves when no matching sources are found.
/// </summary>
public enum MissingSourceBehavior
{
    /// <summary>
    /// Inserts the replacement sources at the beginning of the configuration builder's source list.
    /// </summary>
    Prepend,

    /// <summary>
    /// Appends the replacement sources to the end of the configuration builder's source list.
    /// </summary>
    Append,

    /// <summary>
    /// Leaves the configuration builder unchanged and does not invoke the replacement configuration delegate.
    /// </summary>
    Skip,

    /// <summary>
    /// Throws an <see cref="InvalidOperationException"/> without invoking the replacement configuration delegate.
    /// </summary>
    Throw,
}
