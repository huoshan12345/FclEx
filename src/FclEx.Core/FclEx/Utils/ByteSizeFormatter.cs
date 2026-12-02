namespace FclEx.Utils;

/// <summary>
/// Formats byte counts into human-readable binary-unit strings.
/// </summary>
public static class ByteSizeFormatter
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB", "PB", "EB"];

    /// <summary>
    /// Converts a byte count to a human-readable string using base-1024 units (<c>B</c> through <c>EB</c>), such as <c>244.32MB</c>.
    /// </summary>
    /// <param name="bytes">The signed byte count. Negative values retain a leading <c>-</c> sign, including <see cref="long.MinValue"/>.</param>
    /// <param name="decimals">The number of decimal places for values formatted in <c>KB</c> or larger units. Values in bytes (<c>B</c>) are always formatted without decimals.</param>
    /// <param name="withSpace"><see langword="true"/> to insert a space between the number and the unit; otherwise, <see langword="false"/>.</param>
    /// <returns>A culture-invariant formatted size string.</returns>
    /// <remarks>
    /// Formatting uses <see cref="CultureInfo.InvariantCulture"/>. When rounding away from zero reaches 1024 in the current unit, the value carries into the next larger unit up to <c>EB</c>.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="decimals"/> is less than 0.</exception>
    public static string ToReadableSize(long bytes, int decimals = 2, bool withSpace = false)
    {
        if (decimals < 0)
            throw new ArgumentOutOfRangeException(nameof(decimals));

        // Math.Abs(long.MinValue) overflows, so compute with double instead
        var value = Math.Abs((double)bytes);
        var unitIndex = 0;

        while (value >= 1024 && unitIndex < Units.Length - 1)
        {
            value /= 1024;
            unitIndex++;
        }

        // Rounding may push the value up to exactly 1024 (e.g. 1023.999KB -> 1024.00KB), so carry to the next unit
        var rounded = Math.Round(value, decimals, MidpointRounding.AwayFromZero);
        if (rounded >= 1024 && unitIndex < Units.Length - 1)
        {
            value /= 1024;
            unitIndex++;
        }

        // Bytes are whole numbers and need no decimals
        var actualDecimals = unitIndex == 0 ? 0 : decimals;

        var number = value.ToString("F" + actualDecimals, CultureInfo.InvariantCulture);
        var sign = bytes < 0 ? "-" : "";
        var space = withSpace ? " " : "";

        return $"{sign}{number}{space}{Units[unitIndex]}";
    }
}