namespace FclEx.Slack;

/// <summary>
/// Slack timestamp conversion helpers for <see cref="DateTimeOffset"/>.
/// </summary>
public static class DateTimeOffsetExtensions
{
    private const long UnixEpochTicks = 621_355_968_000_000_000L;
    private const long TicksPerMicrosecond = 10L;
    private const long MicrosecondsPerSecond = 1_000_000L;

    /// <summary>
    /// Formats <paramref name="dto"/> as a culture-invariant Slack timestamp string (<c>seconds.microseconds</c> relative to the Unix epoch in UTC).
    /// Sub-microsecond ticks are truncated toward zero.
    /// </summary>
    /// <param name="dto">The date and time to convert.</param>
    /// <returns>A Slack API timestamp string with six fractional microsecond digits, such as <c>1708209582.654321</c>.</returns>
    public static string ToSlackTs(this DateTimeOffset dto)
    {
        var totalMicroseconds = (dto.UtcTicks - UnixEpochTicks) / TicksPerMicrosecond;
        var isNegative = totalMicroseconds < 0;
        var absMicroseconds = isNegative ? -totalMicroseconds : totalMicroseconds;
        var seconds = absMicroseconds / MicrosecondsPerSecond;
        var microseconds = absMicroseconds % MicrosecondsPerSecond;

        return string.Format(
            CultureInfo.InvariantCulture,
            "{0}{1}.{2:D6}",
            isNegative ? "-" : string.Empty,
            seconds,
            microseconds);
    }
}
