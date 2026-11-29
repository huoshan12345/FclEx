using System.Globalization;

namespace FclEx.Utils;

public class ByteSizeFormatterTests
{
    [Theory]
    [InlineData(0L, "0B")]
    [InlineData(1L, "1B")]
    [InlineData(512L, "512B")]
    [InlineData(1023L, "1023B")]
    public void Bytes_AreShownWithoutDecimals(long bytes, string expected)
    {
        Assert.Equal(expected, ByteSizeFormatter.ToReadableSize(bytes));
    }

    [Theory]
    [InlineData(1024L, "1.00KB")]
    [InlineData(1536L, "1.50KB")]
    [InlineData(1048576L, "1.00MB")]
    [InlineData(1073741824L, "1.00GB")]
    [InlineData(1099511627776L, "1.00TB")]
    [InlineData(1125899906842624L, "1.00PB")]
    [InlineData(1152921504606846976L, "1.00EB")]
    public void ExactPowersOf1024_ConvertToCorrectUnit(long bytes, string expected)
    {
        Assert.Equal(expected, ByteSizeFormatter.ToReadableSize(bytes));
    }

    [Fact]
    public void TypicalValue_ReturnsExpectedString()
    {
        Assert.Equal("244.32MB", ByteSizeFormatter.ToReadableSize(256189235));
    }

    [Theory]
    [InlineData(1100L, 0, "1KB")]
    [InlineData(1100L, 1, "1.1KB")]
    [InlineData(1100L, 2, "1.07KB")]
    [InlineData(1100L, 3, "1.074KB")]
    [InlineData(256189235L, 1, "244.3MB")]
    public void Decimals_ControlsNumberOfDecimalPlaces(long bytes, int decimals, string expected)
    {
        Assert.Equal(expected, ByteSizeFormatter.ToReadableSize(bytes, decimals));
    }

    [Theory]
    [InlineData(1024L, false, "1.00KB")]
    [InlineData(1024L, true, "1.00 KB")]
    [InlineData(1023L, true, "1023 B")]
    [InlineData(0L, true, "0 B")]
    [InlineData(256189235L, true, "244.32 MB")]
    public void WithSpace_ControlsSeparatorBetweenNumberAndUnit(long bytes, bool withSpace, string expected)
    {
        Assert.Equal(expected, ByteSizeFormatter.ToReadableSize(bytes, 2, withSpace));
    }

    [Theory]
    [InlineData(-1L, 2, false, "-1B")]
    [InlineData(-1024L, 2, false, "-1.00KB")]
    [InlineData(-2048L, 0, true, "-2 KB")]
    [InlineData(-256189235L, 2, false, "-244.32MB")]
    public void NegativeValues_KeepSign(long bytes, int decimals, bool withSpace, string expected)
    {
        Assert.Equal(expected, ByteSizeFormatter.ToReadableSize(bytes, decimals, withSpace));
    }

    [Theory]
    [InlineData(1048575L, 2, "1.00MB")]      // 1023.999KB rounds up to 1024.00KB, should carry to MB
    [InlineData(1048575L, 0, "1MB")]
    [InlineData(1048064L, 0, "1MB")]         // 1023.5KB rounds to 1024KB, should carry to MB
    [InlineData(1048575L, 3, "1023.999KB")]  // enough precision, no carry needed
    [InlineData(1073741823L, 2, "1.00GB")]   // 1023.999MB -> 1.00GB
    [InlineData(-1048575L, 2, "-1.00MB")]    // -1023.999KB -> -1.00MB
    public void RoundingUpTo1024_CarriesToNextUnit(long bytes, int decimals, string expected)
    {
        Assert.Equal(expected, ByteSizeFormatter.ToReadableSize(bytes, decimals));
    }

    [Fact]
    public void LongMaxValue_DoesNotOverflow()
    {
        Assert.Equal("8.00EB", ByteSizeFormatter.ToReadableSize(long.MaxValue));
    }

    [Fact]
    public void LongMinValue_DoesNotOverflow()
    {
        Assert.Equal("-8.00EB", ByteSizeFormatter.ToReadableSize(long.MinValue));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-10)]
    public void NegativeDecimals_Throws(int decimals)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ByteSizeFormatter.ToReadableSize(1024, decimals));
    }

    [Theory]
    [InlineData("de-DE")]
    [InlineData("fr-FR")]
    [InlineData("zh-CN")]
    public void Output_IsCultureInvariant(string cultureName)
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(cultureName);
            Assert.Equal("1.50KB", ByteSizeFormatter.ToReadableSize(1536));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
