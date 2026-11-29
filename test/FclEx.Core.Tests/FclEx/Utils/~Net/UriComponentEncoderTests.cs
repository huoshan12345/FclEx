namespace FclEx.Utils;

public class UriComponentEncoderTests
{
    private const string UnreservedCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-._~";

    public static readonly TheoryData<UriComponentKind> AllComponents = Enum.GetValues<UriComponentKind>().ToTheoryData();

    // The characters each component keeps literal in addition to the unreserved characters, as documented on UriComponentKind.
    public static readonly TheoryData<UriComponentKind, string> AdditionalLiterals = new()
    {
        { UriComponentKind.UserName, "!$&'()*+,;=" },
        { UriComponentKind.Password, "!$&'()*+,;=:" },
        { UriComponentKind.PathSegment, "!$&'()*+,;=:@" },
        { UriComponentKind.Path, "!$&'()*+,;=:@/" },
        { UriComponentKind.Query, "!$&'()*+,;=:@/?" },
        { UriComponentKind.QueryParameter, "!$'()*,:@/?" },
        { UriComponentKind.Fragment, "!$&'()*+,;=:@/?" },
    };

    public static readonly TheoryData<UriComponentKind, string> RoundTripCases = Enum.GetValues<UriComponentKind>()
        .CrossJoin(new[]
        {
            "",
            "plain",
            " !\"#$%&'()*+,-./0123456789:;<=>?@ABCXYZ[\\]^_`abcxyz{|}~",
            "100% done",
            "%41%zz%",
            "中文 é 😀",
            "line\nbreak\ttab",
        })
        .ToTheoryData();

    [Theory]
    [MemberData(nameof(AllComponents))]
    public void Encode_KeepsUnreservedCharactersLiteral(UriComponentKind component)
    {
        Assert.Equal(UnreservedCharacters, UriComponentEncoder.Encode(UnreservedCharacters, component));
    }

    [Theory]
    [MemberData(nameof(AdditionalLiterals))]
    public void Encode_KeepsOnlyTheComponentsAllowedAsciiCharactersLiteral(UriComponentKind component, string additionalLiterals)
    {
        for (var c = (char)0; c < 0x80; c++)
        {
            var literal = UnreservedCharacters.IndexOf(c) >= 0 || additionalLiterals.IndexOf(c) >= 0;
            var expected = literal ? c.ToString() : $"%{(int)c:X2}";

            Assert.True(expected == UriComponentEncoder.Encode(c.ToString(), component), $"Component {component}, character U+{(int)c:X4}: expected {expected}.");
        }
    }

    [Theory]
    [MemberData(nameof(AllComponents))]
    public void Encode_EncodesSpaceAsPercent20(UriComponentKind component)
    {
        Assert.Equal("a%20b", UriComponentEncoder.Encode("a b", component));
    }

    [Theory]
    [MemberData(nameof(AllComponents))]
    public void Encode_EncodesPercentSignAsData(UriComponentKind component)
    {
        Assert.Equal("100%25%2541", UriComponentEncoder.Encode("100%%41", component));
    }

    [Theory]
    [InlineData("é", "%C3%A9")]
    [InlineData("中", "%E4%B8%AD")]
    [InlineData("😀", "%F0%9F%98%80")]
    [InlineData("a中b", "a%E4%B8%ADb")]
    public void Encode_EncodesNonAsciiCharactersAsUppercaseUtf8Octets(string value, string expected)
    {
        Assert.Equal(expected, UriComponentEncoder.Encode(value, UriComponentKind.QueryParameter));
    }

    [Fact]
    public void Encode_EncodesUnpairedSurrogateAsReplacementCharacter()
    {
        Assert.Equal("%EF%BF%BD", UriComponentEncoder.Encode("\uD800", UriComponentKind.Path));
        Assert.Equal("a%EF%BF%BDb", UriComponentEncoder.Encode("a\uDC00b", UriComponentKind.Path));
        Assert.Equal("%EF%BF%BD%EF%BF%BD", UriComponentEncoder.Encode("\uDE00\uD83D", UriComponentKind.Path));
    }

    [Theory]
    [MemberData(nameof(RoundTripCases))]
    public void Encode_ResultUnescapesToOriginalText(UriComponentKind component, string value)
    {
        var encoded = UriComponentEncoder.Encode(value, component);

        Assert.Equal(value, Uri.UnescapeDataString(encoded));
    }

    [Theory]
    [InlineData("a+b c")]
    [InlineData("k&v=w")]
    [InlineData("x;y#z%")]
    [InlineData("urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a")]
    [InlineData("http://tracker.example.com:6969/announce?passkey=1")]
    [InlineData("中文 😀")]
    public void Encode_QueryParameter_RoundTripsThroughUriParamsParse(string text)
    {
        var query = $"{UriComponentEncoder.Encode(text, UriComponentKind.QueryParameter)}={UriComponentEncoder.Encode(text, UriComponentKind.QueryParameter)}";

        var parsed = UriParams.Parse(query);

        Assert.Equal(text, parsed[text]);
    }

    [Fact]
    public void Encode_QueryParameter_KeepsMagnetUrnAndTrackerUrlReadable()
    {
        Assert.Equal("urn:btih:ABC", UriComponentEncoder.Encode("urn:btih:ABC", UriComponentKind.QueryParameter));
        Assert.Equal("udp://tracker.example.com:80/announce", UriComponentEncoder.Encode("udp://tracker.example.com:80/announce", UriComponentKind.QueryParameter));
    }

    [Fact]
    public void Encode_PathSegment_EncodesSlashButPathKeepsIt()
    {
        Assert.Equal("a%2Fb", UriComponentEncoder.Encode("a/b", UriComponentKind.PathSegment));
        Assert.Equal("a/b", UriComponentEncoder.Encode("a/b", UriComponentKind.Path));
    }

    [Fact]
    public void Encode_UserName_EncodesColonButPasswordKeepsIt()
    {
        Assert.Equal("a%3Ab", UriComponentEncoder.Encode("a:b", UriComponentKind.UserName));
        Assert.Equal("a:b", UriComponentEncoder.Encode("a:b", UriComponentKind.Password));
    }

    [Fact]
    public void Encode_WithStringBuilder_AppendsToExistingContent()
    {
        var builder = new StringBuilder("dn=");

        UriComponentEncoder.Encode(builder, "a b&c", UriComponentKind.QueryParameter);

        Assert.Equal("dn=a%20b%26c", builder.ToString());
    }

    [Theory]
    [InlineData("/a%20b/%2Fc", "/a%20b/%2Fc")]
    [InlineData("/a%2fb", "/a%2fb")]
    [InlineData("/a b?c#d", "/a%20b%3Fc%23d")]
    [InlineData("/路径", "/%E8%B7%AF%E5%BE%84")]
    [InlineData("100%", "100%25")]
    [InlineData("%2", "%252")]
    [InlineData("%zz", "%25zz")]
    [InlineData("%%41", "%25%41")]
    [InlineData("", "")]
    public void EscapeDisallowed_KeepsExistingPercentEncodedOctetsAndEncodesTheRest(string value, string expected)
    {
        Assert.Equal(expected, UriComponentEncoder.EscapeDisallowed(value, UriComponentKind.Path));
    }

    [Theory]
    [MemberData(nameof(RoundTripCases))]
    public void EscapeDisallowed_IsIdempotent(UriComponentKind component, string value)
    {
        var once = UriComponentEncoder.EscapeDisallowed(value, component);

        Assert.Equal(once, UriComponentEncoder.EscapeDisallowed(once, component));
    }

    [Theory]
    [MemberData(nameof(RoundTripCases))]
    public void EscapeDisallowed_OfEncodedText_ReturnsItUnchanged(UriComponentKind component, string value)
    {
        var encoded = UriComponentEncoder.Encode(value, component);

        Assert.Equal(encoded, UriComponentEncoder.EscapeDisallowed(encoded, component));
    }

    [Fact]
    public void EscapeDisallowed_WithStringBuilder_AppendsToExistingContent()
    {
        var builder = new StringBuilder("http://example.com");

        UriComponentEncoder.EscapeDisallowed(builder, "/a b/%2F", UriComponentKind.Path);

        Assert.Equal("http://example.com/a%20b/%2F", builder.ToString());
    }

    [Fact]
    public void Methods_WhenValueIsNull_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => UriComponentEncoder.Encode(null!, UriComponentKind.Path));
        Assert.Throws<ArgumentNullException>(() => UriComponentEncoder.Encode(new StringBuilder(), null!, UriComponentKind.Path));
        Assert.Throws<ArgumentNullException>(() => UriComponentEncoder.EscapeDisallowed(null!, UriComponentKind.Path));
        Assert.Throws<ArgumentNullException>(() => UriComponentEncoder.EscapeDisallowed(new StringBuilder(), null!, UriComponentKind.Path));
    }

    [Fact]
    public void Methods_WhenBuilderIsNull_ThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => UriComponentEncoder.Encode(null!, "a", UriComponentKind.Path));
        Assert.Throws<ArgumentNullException>(() => UriComponentEncoder.EscapeDisallowed(null!, "a", UriComponentKind.Path));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    public void Methods_WhenComponentIsUndefined_ThrowArgumentOutOfRangeException(int component)
    {
        var kind = (UriComponentKind)component;

        Assert.Throws<ArgumentOutOfRangeException>(() => UriComponentEncoder.Encode("a", kind));
        Assert.Throws<ArgumentOutOfRangeException>(() => UriComponentEncoder.Encode(new StringBuilder(), "a", kind));
        Assert.Throws<ArgumentOutOfRangeException>(() => UriComponentEncoder.EscapeDisallowed("a", kind));
        Assert.Throws<ArgumentOutOfRangeException>(() => UriComponentEncoder.EscapeDisallowed(new StringBuilder(), "a", kind));
    }
}
