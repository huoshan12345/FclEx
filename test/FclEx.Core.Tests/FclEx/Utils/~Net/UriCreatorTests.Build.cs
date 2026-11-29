namespace FclEx.Utils;

public partial class UriCreatorTests
{
    public static readonly TheoryData<string> AbsoluteRoundTripUris =
    [
        "http://example.com/",
        "https://example.com:8443/path/to/file.html",
        "https://user:pass@example.com/path?a=1&b=2#section",
        "http://example.com/a%20b/c%2Fd?q=a%20b#frag%20ment",
        "http://[::1]:8080/path",
        "http://example.com/path?flag",
        "ftp://files.example.com/pub/file.txt",
        "custom://host/path",
        "file:///c:/temp/file.txt",
        "file://server/share/file.txt",
        "mailto:user@example.com",
        "urn:isbn:0451450523",
        "javascript:void(0)",
        "magnet:?xt=urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a",
    ];

    public static readonly TheoryData<string> RelativeRoundTripUris =
    [
        "/path",
        "/path?a=1#top",
        "/a%20b?q=a%20b",
        "relative/path",
        "?a=1",
        "#top",
        "//example.com/path",
        "//example.com:8080/path?a=1",
    ];

    [Theory]
    [MemberData(nameof(AbsoluteRoundTripUris))]
    public void Build_FromAbsoluteUri_ShouldReturnEquivalentUri(string text)
    {
        var uri = new Uri(text);

        var built = new UriCreator(uri).Build();

        Assert.True(built.IsAbsoluteUri);
        Assert.Equal(uri.AbsoluteUri, built.AbsoluteUri);
    }

    [Theory]
    [MemberData(nameof(RelativeRoundTripUris))]
    public void Build_FromRelativeUri_ShouldReturnEquivalentRelativeUri(string text)
    {
        var built = new UriCreator(text).Build();

        Assert.False(built.IsAbsoluteUri);
        Assert.Equal(text, built.OriginalString);
    }

    [Fact]
    public void Build_WithFullUri_ShouldReturnExpectedUri()
    {
        var creator = new UriCreator("http", "example.com", 8080, "/path")
        {
            Query =
            {
                ["query"] = "value",
            },
            Fragment = "#fragment",
        };

        var result = creator.Build();

        Assert.Equal("http://example.com:8080/path?query=value#fragment", result.ToString());
    }

    [Fact]
    public void Build_WithRelativeUri_ShouldReturnExpectedRelativeUri()
    {
        var creator = new UriCreator("/path")
        {
            Query =
            {
                ["query"] = "value",
            },
            Fragment = "#fragment",
        };

        var result = creator.Build();

        Assert.Equal("/path?query=value#fragment", result.ToString());
    }

    [Fact]
    public void Build_WithHostAndEmptyPath_ShouldNormalizeToRootPath()
    {
        var built = new UriCreator("http", "example.com", "").Build();

        Assert.Equal("http://example.com/", built.AbsoluteUri);
    }

    [Fact]
    public void Build_WithHostAndPathWithoutLeadingSlash_ShouldInsertSlash()
    {
        var built = new UriCreator("http", "example.com", "a/b").Build();

        Assert.Equal("http://example.com/a/b", built.AbsoluteUri);
    }

    [Theory]
    [InlineData("http", 80)]
    [InlineData("https", 443)]
    public void Build_WithDefaultPort_ShouldOmitPort(string scheme, int port)
    {
        var built = new UriCreator(scheme, "example.com", port, "/p").Build();

        Assert.Equal($"{scheme}://example.com/p", built.AbsoluteUri);
    }

    [Fact]
    public void Build_WithUserInfo_ShouldWriteEscapedUserInfo()
    {
        var creator = new UriCreator("http", "example.com", "/")
        {
            UserName = "al@ice",
            Password = "p:ss word",
        };

        var built = creator.Build();

        Assert.Equal("http://al%40ice:p:ss%20word@example.com/", built.AbsoluteUri);
        Assert.Equal("al%40ice:p:ss%20word", built.UserInfo);
    }

    [Fact]
    public void Build_WithPasswordOnly_ShouldWriteEmptyUserName()
    {
        var creator = new UriCreator("http", "example.com", "/")
        {
            Password = "secret",
        };

        Assert.Equal(":secret", creator.Build().UserInfo);
    }

    [Fact]
    public void Build_WithoutHost_ShouldIgnoreUserInfoAndPort()
    {
        var creator = new UriCreator("magnet:?xt=urn:btih:abc")
        {
            UserName = "alice",
            Port = 8080,
        };

        Assert.Equal("magnet:?xt=urn:btih:abc", creator.ToString());
    }

    [Fact]
    public void Build_WithBareIpv6Host_ShouldWriteBracketedHost()
    {
        var creator = new UriCreator("http", "example.com", 8080, "/path")
        {
            Host = "::1",
        };

        var built = creator.Build();

        Assert.Equal(8080, built.Port);
        Assert.True(built.HostNameType == UriHostNameType.IPv6, built.AbsoluteUri);
    }

    [Fact]
    public void Build_WithRelativeUriAndHost_ShouldReturnNetworkPathReference()
    {
        var creator = new UriCreator("/parent/change-old-passwd")
        {
            Host = "localhost",
        };

        var built = creator.Build();

        Assert.False(built.IsAbsoluteUri);
        Assert.Equal("//localhost/parent/change-old-passwd", built.OriginalString);
    }

    [Fact]
    public void Build_WithRelativeUriAfterSettingSchemeAndHost_ShouldReturnAbsoluteUri()
    {
        var creator = new UriCreator("/api/items?a=1")
        {
            Scheme = "https",
            Host = "example.com:9002",
        };

        Assert.Equal("https://example.com:9002/api/items?a=1", creator.Build().AbsoluteUri);
    }

    [Fact]
    public void Build_WithHttpSchemeAndNoHost_ShouldThrowUriFormatException()
    {
        var creator = new UriCreator("http", "", "/path");

        Assert.Throws<UriFormatException>(() => creator.Build());
    }

    [Fact]
    public void Build_WithQueryValuesContainingDelimiters_ShouldRoundTripValues()
    {
        var values = new[] { "a b", "a+b", "a&b=c", "a#b", "a%b", "a;b", "中文", "http://example.com/?x=1" };
        var creator = new UriCreator("https", "example.com", "/search");
        foreach (var (value, index) in values.Select((v, i) => (v, i)))
        {
            creator.Query.Add($"k{index}", value);
        }

        var reparsed = new UriCreator(creator.Build());

        foreach (var (value, index) in values.Select((v, i) => (v, i)))
        {
            Assert.Equal(value, reparsed.Query[$"k{index}"]);
        }
    }

    [Fact]
    public void Build_WithQueryParameters_ShouldUseRfc3986QueryEncoding()
    {
        var creator = new UriCreator("https", "example.com", "/")
            .AddQueryParam("q", "a b+c")
            .AddQueryParam("redirect", "https://example.com/next?x=1");

        Assert.Equal("https://example.com/?q=a%20b%2Bc&redirect=https://example.com/next?x%3D1", creator.ToString());
    }

    [Fact]
    public void Build_WithDuplicateQueryKeys_ShouldWriteEveryValue()
    {
        var creator = new UriCreator("https://example.com/?tag=one")
            .AddQueryParam("tag", "two");

        Assert.Equal("https://example.com/?tag=one&tag=two", creator.ToString());
    }

    [Fact]
    public void Build_WithEmptyQuery_ShouldNotWriteQuestionMark()
    {
        var creator = new UriCreator("https://example.com/path?a=1");

        creator.Query.Clear();

        Assert.Equal("https://example.com/path", creator.ToString());
    }

    [Fact]
    public void Build_CalledRepeatedly_ShouldReflectLatestComponentsWithoutSideEffects()
    {
        var creator = new UriCreator("https://example.com/path?a=1");

        var first = creator.Build();
        creator.Query["a"] = "2";
        creator.Path = "/other";
        var second = creator.Build();

        Assert.Equal("https://example.com/path?a=1", first.AbsoluteUri);
        Assert.Equal("https://example.com/other?a=2", second.AbsoluteUri);
        Assert.Equal("2", creator.Query["a"]);
    }

    [Fact]
    public void ToString_ShouldReturnBuiltUriString()
    {
        var creator = new UriCreator("http", "example.com", 8080, "/path")
        {
            Query =
            {
                ["query"] = "value",
            },
            Fragment = "#fragment",
        };

        Assert.Equal("http://example.com:8080/path?query=value#fragment", creator.ToString());
    }

    [Fact]
    public void ToString_WithEscapedCharacters_ShouldReturnEscapedForm()
    {
        var creator = new UriCreator("https", "example.com", "/a b")
            .AddQueryParam("q", "c d")
            .Fragment("e f");

        Assert.Equal("https://example.com/a%20b?q=c%20d#e%20f", creator.ToString());
    }

    [Fact]
    public void ToString_WithRelativeUri_ShouldReturnRelativeReference()
    {
        var creator = new UriCreator("/a b?q=1");

        Assert.Equal("/a%20b?q=1", creator.ToString());
    }
}
