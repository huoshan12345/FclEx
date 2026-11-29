namespace FclEx.Utils;

public static class ByteSizeFormatter
{
    private static readonly string[] Units = ["B", "KB", "MB", "GB", "TB", "PB", "EB"];

    /// <summary>
    /// Converts a byte count to a human-readable string, e.g. 244.32MB.
    /// </summary>
    /// <param name="bytes">The number of bytes.</param>
    /// <param name="decimals">The number of decimal places to keep.</param>
    /// <param name="withSpace">Whether to insert a space between the number and the unit.</param>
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