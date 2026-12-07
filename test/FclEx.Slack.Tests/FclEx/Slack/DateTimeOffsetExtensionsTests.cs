using System.Globalization;

namespace FclEx.Slack;

public class DateTimeOffsetExtensionsTests
{
    [Fact]
    public void ToSlackTs_PreservesMicrosecondsAndOffset_Test()
    {
        var epoch = new DateTimeOffset(1970, 1, 1, 0, 0, 0, TimeSpan.Zero);
        Assert.Equal("0.000000", epoch.ToSlackTs());

        var withMicros = epoch.AddTicks(123_456 * 10L);
        Assert.Equal("0.123456", withMicros.ToSlackTs());

        var withOffset = new DateTimeOffset(2024, 2, 18, 6, 39, 42, TimeSpan.FromHours(8)).AddTicks(654_321 * 10L);
        Assert.Equal("1708209582.654321", withOffset.ToSlackTs());

        var halfSecBeforeEpoch = epoch.AddTicks(-500_000 * 10L);
        Assert.Equal("-0.500000", halfSecBeforeEpoch.ToSlackTs());

        var oneMinuteBeforeEpoch = epoch.AddMinutes(-1);
        Assert.Equal("-60.000000", oneMinuteBeforeEpoch.ToSlackTs());
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    [InlineData("sv-SE")]
    public void ToSlackTs_IsCultureInvariant_Test(string cultureName)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            var dto = new DateTimeOffset(2024, 2, 18, 6, 39, 42, TimeSpan.Zero).AddMilliseconds(250);
            Assert.Equal("1708238382.250000", dto.ToSlackTs());

            var beforeEpoch = new DateTimeOffset(1969, 12, 31, 23, 59, 59, TimeSpan.Zero).AddMilliseconds(500);
            Assert.Equal("-0.500000", beforeEpoch.ToSlackTs());
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
