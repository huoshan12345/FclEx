using System.Globalization;

namespace FclEx.Slack;

public class SlackStringBuilderTests
{
    [Fact]
    public void AppendLine_Test()
    {
        var str = SlackStringBuilder.Build(b => b
            .AppendLine('a')
            .AppendLine("hello")
            .AppendLine());

        Assert.Equal("a\nhello\n\n", str);
    }

    [Fact]
    public void Append_DateTimeOffset_DefaultAndCustomParameters_Test()
    {
        var dto = new DateTimeOffset(2024, 2, 18, 6, 39, 42, TimeSpan.FromHours(8));
        var expectedTs = dto.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);

        var defaultResult = SlackStringBuilder.Build(b => b.Append(dto));
        Assert.Equal($"<!date^{expectedTs}^{{date_num}} {{time}}|2024-02-18 06:39:42 +08:00>", defaultResult);

        var customResult = SlackStringBuilder.Build(b => b.Append(dto, "Posted {date_short} {time_secs}", "fallback", "https://example.com"));
        Assert.Equal($"<!date^{expectedTs}^Posted {{date_short}} {{time_secs}}^https://example.com|fallback>", customResult);
    }

    [Fact]
    public void Append_DateTimeOffset_UsesInvariantCultureForNegativeTimestamp_Test()
    {
        var originalCulture = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("sv-SE");
            var beforeEpoch = new DateTimeOffset(1969, 12, 31, 23, 59, 0, TimeSpan.Zero);
            var str = SlackStringBuilder.Build(b => b.Append(beforeEpoch));
            Assert.Equal("<!date^-60^{date_num} {time}|1969-12-31 23:59:00 +00:00>", str);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("plain text", "plain text")]
    [InlineData("a & b < c > d", "a &amp; b &lt; c &gt; d")]
    [InlineData("<@U123> & <!here>", "&lt;@U123&gt; &amp; &lt;!here&gt;")]
    public void AppendEscaped_Test(string? input, string expected)
    {
        var str = SlackStringBuilder.Build(b => b.AppendEscaped(input));
        Assert.Equal(expected, str);
    }

    [Fact]
    public void FormattingMethods_TextAndActionOverloads_Test()
    {
        var str = SlackStringBuilder.Build(b => b
            .AppendInlineCode("code")
            .Append(' ')
            .AppendBold("bold")
            .Append(' ')
            .AppendStrike("strike")
            .Append(' ')
            .AppendItalic("italic")
            .Append(' ')
            .AppendCodeBlock("block"));

        Assert.Equal("`code` *bold* ~strike~ _italic_ ```block```", str);

        var nested = SlackStringBuilder.Build(b => b
            .AppendBold(x => x.AppendItalic("hi").Append(' ').AppendStrike(y => y.Append("old")))
            .Append(' ')
            .AppendInlineCode(x => x.Append("x"))
            .Append(' ')
            .AppendCodeBlock(x => x.Append("y")));

        Assert.Equal("*_hi_ ~old~* `x` ```y```", nested);
    }

    [Fact]
    public void FormattingMethods_EmptyOrNull_AreNoOp_Test()
    {
        var str = SlackStringBuilder.Build(b => b
            .AppendInlineCode((string?)null)
            .AppendInlineCode("")
            .AppendInlineCode(_ => { })
            .AppendBold((string?)null)
            .AppendBold("")
            .AppendBold(_ => { })
            .AppendStrike((string?)null)
            .AppendStrike("")
            .AppendStrike(_ => { })
            .AppendItalic((string?)null)
            .AppendItalic("")
            .AppendItalic(_ => { })
            .AppendCodeBlock((string?)null)
            .AppendCodeBlock("")
            .AppendCodeBlock(_ => { })
            .AppendBlockQuoted((string?)null)
            .AppendBlockQuoted("")
            .AppendBlockQuoted(_ => { })
            .AppendListItem((string?)null)
            .AppendListItem("")
            .AppendListItem(_ => { }));

        Assert.Equal(string.Empty, str);
    }

    [Theory]
    [InlineData("smile", ":smile:")]
    [InlineData(":smile:", ":smile:")]
    [InlineData("+1", ":+1:")]
    [InlineData(":+1:", ":+1:")]
    public void AppendEmoji_Valid_Test(string input, string expected)
    {
        var str = SlackStringBuilder.Build(b => b.AppendEmoji(input));
        Assert.Equal(expected, str);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData(":")]
    [InlineData("::")]
    [InlineData(":::")]
    [InlineData(": :")]
    [InlineData(":smile")]
    [InlineData("smile:")]
    public void AppendEmoji_Invalid_Throws_Test(string input)
    {
        Assert.Throws<ArgumentException>(() => SlackStringBuilder.Build(b => b.AppendEmoji(input)));
    }

    [Fact]
    public void AppendLink_Test()
    {
        Assert.Equal("<https://example.com>", SlackStringBuilder.Build(b => b.AppendLink("https://example.com")));
        Assert.Equal("<https://example.com|Example>", SlackStringBuilder.Build(b => b.AppendLink("https://example.com", "Example")));
        Assert.Equal("<https://example.com>", SlackStringBuilder.Build(b => b.AppendLink("https://example.com", "")));
        Assert.Equal("<https://example.com|hi>", SlackStringBuilder.Build(b => b.AppendLink(x => x.Append("https://example.com"), x => x.Append("hi"))));
        Assert.Equal("<https://example.com>", SlackStringBuilder.Build(b => b.AppendLink(x => x.Append("https://example.com"), _ => { })));
    }

    [Fact]
    public void AppendUser_And_AppendUserGroup_Test()
    {
        const string userId = "U123456";
        const string groupId = "S123456";

        Assert.Equal($"<@{userId}>", SlackStringBuilder.Build(m => m.AppendUser(userId)));
        Assert.Equal($"<!subteam^{groupId}>", SlackStringBuilder.Build(m => m.AppendUserGroup(groupId)));
    }

    [Fact]
    public void AppendBlockQuoted_PreservesLinesEmptyLinesAndIndentation_Test()
    {
        var single = SlackStringBuilder.Build(b => b.AppendBlockQuoted("hello"));
        Assert.Equal("> hello\n", single);

        var multi = SlackStringBuilder.Build(b => b.AppendBlockQuoted("  line1\r\n\r\nline3\n"));
        Assert.Equal(">   line1\n> \n> line3\n", multi);

        var fromAction = SlackStringBuilder.Build(b => b.AppendBlockQuoted(x => x
            .AppendBold("title").AppendLine()
            .AppendLine("  detail")));
        Assert.Equal("> *title*\n>   detail\n", fromAction);
    }

    [Fact]
    public void AppendListItem_Test()
    {
        var str = SlackStringBuilder.Build(b => b
            .AppendListItem("first")
            .AppendListItem(x => x.AppendBold("second")));

        Assert.Equal("• first\n• *second*\n", str);
    }

    [Fact]
    public void InvalidArguments_Throw_Test()
    {
        SlackStringBuilder nullBuilder = null!;
        Assert.Throws<ArgumentNullException>(() => nullBuilder.AppendLine());
        Assert.Throws<ArgumentNullException>(() => nullBuilder.AppendEscaped("x"));
        Assert.Throws<ArgumentNullException>(() => nullBuilder.AppendBold("x"));
        Assert.Throws<ArgumentNullException>(() => nullBuilder.AppendEmoji("smile"));

        using var builder = new SlackStringBuilder();
        Assert.Throws<ArgumentNullException>(() => builder.AppendBold((Action<SlackStringBuilder>)null!));
        Assert.Throws<ArgumentNullException>(() => builder.AppendBlockQuoted((Action<SlackStringBuilder>)null!));
        Assert.Throws<ArgumentNullException>(() => builder.AppendListItem((Action<SlackStringBuilder>)null!));
        Assert.Throws<ArgumentNullException>(() => builder.AppendEmoji(null!));
        Assert.Throws<ArgumentException>(() => builder.Append(DateTimeOffset.UtcNow, ""));
        Assert.Throws<ArgumentException>(() => builder.AppendLink(""));
        Assert.Throws<ArgumentNullException>(() => builder.AppendLink((Action<SlackStringBuilder>)null!));
        Assert.Throws<ArgumentException>(() => builder.AppendUser(""));
        Assert.Throws<ArgumentException>(() => builder.AppendUserGroup(""));
    }
}
