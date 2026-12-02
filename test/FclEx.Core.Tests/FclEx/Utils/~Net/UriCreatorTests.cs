namespace FclEx.Utils;

public partial class UriCreatorTests
{
    [Fact]
    public void Constructor_WithoutSchemeHost_ShouldInitializeComponentsCorrectly()
    {
        var creator = new UriCreator("", "", -1);
        Assert.Equal("", creator.Scheme);
        Assert.Equal("", creator.Host);
        Assert.Equal(-1, creator.Port);
    }

    [Fact]
    public void Constructor_WithSchemeHostAndPort_ShouldInitializeComponentsCorrectly()
    {
        var creator = new UriCreator("http", "example.com", 8080);
        Assert.Equal("http", creator.Scheme);
        Assert.Equal("example.com", creator.Host);
        Assert.Equal(8080, creator.Port);
    }

    [Fact]
    public void Constructor_WithSchemeAndHost_ShouldInitializeWithEmptyPath()
    {
        var creator = new UriCreator("http", "example.com");

        Assert.Equal("http", creator.Scheme);
        Assert.Equal("example.com", creator.Host);
        Assert.Equal(-1, creator.Port);
        Assert.Equal("", creator.Path);
    }

    [Fact]
    public void Constructor_WithNullComponents_ShouldUseEmptyComponents()
    {
        var creator = new UriCreator(null, null, null);

        Assert.Equal("", creator.Scheme);
        Assert.Equal("", creator.Host);
        Assert.Equal(-1, creator.Port);
        Assert.Equal("", creator.Path);
        Assert.Empty(creator.Query);
        Assert.Equal("", creator.Fragment);
    }

    [Fact]
    public void Constructor_WithEmptyPath_ShouldKeepPathEmpty()
    {
        var creator = new UriCreator("http", "example.com", -1, "");

        Assert.Equal("", creator.Path);
    }

    [Fact]
    public void Constructor_WithHostContainingPortAndNoPort_ShouldUsePortFromHost()
    {
        var creator = new UriCreator("http", "example.com:8080", -1);

        Assert.Equal("example.com", creator.Host);
        Assert.Equal(8080, creator.Port);
    }

    [Fact]
    public void Constructor_WithHostContainingPortAndExplicitPort_ShouldUseExplicitPort()
    {
        var creator = new UriCreator("http", "example.com:8080", 9090);

        Assert.Equal("example.com", creator.Host);
        Assert.Equal(9090, creator.Port);
    }

    [Fact]
    public void Constructor_WithInvalidScheme_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new UriCreator("1http", "example.com", "/"));
    }

    [Fact]
    public void Constructor_WithUriString_ShouldInitializeCorrectly()
    {
        var creator = new UriCreator("http://example.com:8080/path?query=value#fragment");
        Assert.Equal("http", creator.Scheme);
        Assert.Equal("example.com", creator.Host);
        Assert.Equal(8080, creator.Port);
        Assert.Equal("/path", creator.Path);
        Assert.Equal("value", creator.Query["query"]);
        Assert.Equal("fragment", creator.Fragment);
    }

    [Fact]
    public void Constructor_WithRelativeUri_ShouldInitializeCorrectly()
    {
        var creator = new UriCreator("/path?query=value#fragment");
        Assert.Equal("", creator.Scheme);
        Assert.Equal("", creator.Host);
        Assert.Equal(-1, creator.Port);
        Assert.Equal("/path", creator.Path);
        Assert.Equal("value", creator.Query["query"]);
        Assert.Equal("fragment", creator.Fragment);
    }

    [Theory]
    [InlineData("http://example.com/", 80)]
    [InlineData("https://example.com/", 443)]
    [InlineData("ftp://example.com/", 21)]
    [InlineData("custom://example.com/", -1)]
    [InlineData("http://example.com:8080/", 8080)]
    [InlineData("https://example.com:443/", 443)]
    public void Constructor_WithAbsoluteUriWithAuthority_ShouldUseExplicitOrDefaultPort(string uri, int expectedPort)
    {
        var creator = new UriCreator(uri);

        Assert.Equal(expectedPort, creator.Port);
    }

    [Theory]
    [InlineData("magnet:?xt=urn:btih:abc")]
    [InlineData("mailto:user@example.com")]
    [InlineData("urn:isbn:0451450523")]
    public void Constructor_WithAbsoluteUriWithoutAuthority_ShouldHaveNoHostAndNoPort(string uri)
    {
        var creator = new UriCreator(uri);

        Assert.Equal("", creator.Host);
        Assert.Equal(-1, creator.Port);
        Assert.Equal("", creator.UserName);
    }

    [Theory]
    [InlineData("mailto:user@example.com", "mailto", "user@example.com")]
    [InlineData("urn:isbn:0451450523", "urn", "isbn:0451450523")]
    [InlineData("javascript:void(0)", "javascript", "void(0)")]
    public void Constructor_WithAbsoluteUriWithoutAuthority_ShouldKeepOpaquePath(string uri, string expectedScheme, string expectedPath)
    {
        var creator = new UriCreator(uri);

        Assert.Equal(expectedScheme, creator.Scheme);
        Assert.Equal(expectedPath, creator.Path);
    }

    [Fact]
    public void Constructor_WithUserInfo_ShouldInitializeUserNameAndPassword()
    {
        var creator = new UriCreator("http://al%40ice:p%3Ass@example.com/");

        Assert.Equal("al%40ice", creator.UserName);
        Assert.Equal("p%3Ass", creator.Password);
        Assert.Equal("example.com", creator.Host);
    }

    [Fact]
    public void Constructor_WithUserNameOnly_ShouldLeavePasswordEmpty()
    {
        var creator = new UriCreator("http://alice@example.com/");

        Assert.Equal("alice", creator.UserName);
        Assert.Equal("", creator.Password);
    }

    [Fact]
    public void Constructor_WithIpv6Host_ShouldKeepBrackets()
    {
        var creator = new UriCreator("http://[2001:db8::1]:8080/path");

        Assert.StartsWith("[", creator.Host);
        Assert.EndsWith("]", creator.Host);
        Assert.Equal(IPAddress.Parse("2001:db8::1"), IPAddress.Parse(creator.Host.Trim('[', ']')));
        Assert.Equal(8080, creator.Port);
        Assert.Equal("/path", creator.Path);
    }

    [Fact]
    public void Constructor_WithEscapedComponents_ShouldKeepThemInUriForm()
    {
        var creator = new UriCreator("http://example.com/a%20b/c%3Fd?x=a%20b#frag%20ment");

        Assert.Equal("/a%20b/c%3Fd", creator.Path);
        Assert.Equal("a b", creator.Query["x"]);
        Assert.Equal("frag%20ment", creator.Fragment);
    }

#if NET
    [Fact]
    public void Constructor_WithEscapedSlashInPath_ShouldKeepEscapedSlash()
    {
        var creator = new UriCreator("http://example.com/a%20b/c%2Fd");

        Assert.Equal("/a%20b/c%2Fd", creator.Path);
    }
#endif

    [Fact]
    public void Constructor_WithRelativeUriContainingDisallowedCharacters_ShouldEscapePath()
    {
        var creator = new UriCreator(new Uri("/a b/中", UriKind.Relative));

        Assert.Equal("/a%20b/%E4%B8%AD", creator.Path);
    }

    [Theory]
    [InlineData("?a=1", "", "1", "")]
    [InlineData("#top", "", null, "top")]
    [InlineData("page?a=1#top", "page", "1", "top")]
    public void Constructor_WithRelativeReferenceParts_ShouldSplitComponents(string uri, string expectedPath, string? expectedQueryValue, string expectedFragment)
    {
        var creator = new UriCreator(uri);

        Assert.Equal(expectedPath, creator.Path);
        Assert.Equal(expectedQueryValue, creator.Query["a"]);
        Assert.Equal(expectedFragment, creator.Fragment);
    }

    [Fact]
    public void Constructor_WithNetworkPathReference_ShouldParseAuthority()
    {
        var creator = new UriCreator("//user@example.com:8080/path?a=1");

        Assert.Equal("", creator.Scheme);
        Assert.Equal("user", creator.UserName);
        Assert.Equal("example.com", creator.Host);
        Assert.Equal(8080, creator.Port);
        Assert.Equal("/path", creator.Path);
        Assert.Equal("1", creator.Query["a"]);
    }

    [Fact]
    public void Constructor_WithRelativeUriArgument_ShouldResolveAgainstBaseUri()
    {
        var creator = new UriCreator(new Uri("http://example.com/a/b"), "../c?x=1#f");

        Assert.Equal("example.com", creator.Host);
        Assert.Equal("/c", creator.Path);
        Assert.Equal("1", creator.Query["x"]);
        Assert.Equal("f", creator.Fragment);
    }

    [Fact]
    public void Constructor_WithRelativeBaseAndRelativeUriArgument_ShouldThrowArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new UriCreator(new Uri("/a/b", UriKind.Relative), "c"));
    }

    [Fact]
    public void Constructor_WithNullUri_ShouldThrowArgumentNullException()
    {
        Assert.Throws<ArgumentNullException>(() => new UriCreator((Uri)null!));
    }

    [Fact]
    public void Constructor_WithUri_ShouldNotShareStateBetweenInstances()
    {
        var uri = new Uri("http://example.com/path?a=1");
        var first = new UriCreator(uri);
        var second = new UriCreator(uri);

        first.Query["a"] = "2";
        first.Path = "/changed";

        Assert.Equal("1", second.Query["a"]);
        Assert.Equal("/path", second.Path);
    }

    [Fact]
    public void SplitUri_WithQueryAndFragment_ShouldReturnCorrectComponents()
    {
        var (path, query, fragment) = UriCreator.SplitUri("/path?query=value#fragment");

        Assert.Equal("/path", path);
        Assert.Equal("query=value", query);
        Assert.Equal("fragment", fragment);
    }

    [Fact]
    public void SplitUri_WithOnlyPath_ShouldReturnPathOnly()
    {
        var (path, query, fragment) = UriCreator.SplitUri("/path");

        Assert.Equal("/path", path);
        Assert.Equal("", query);
        Assert.Equal("", fragment);
    }

    [Fact]
    public void SplitUri_WithPathAndQuery_ShouldReturnPathAndQuery()
    {
        var (path, query, fragment) = UriCreator.SplitUri("/path?query=value");

        Assert.Equal("/path", path);
        Assert.Equal("query=value", query);
        Assert.Equal("", fragment);
    }

    [Fact]
    public void SplitUri_WithQuestionMarkInFragment_ShouldKeepItInFragment()
    {
        var (path, query, fragment) = UriCreator.SplitUri("/path#fragment?query=value");

        Assert.Equal("/path", path);
        Assert.Equal("", query);
        Assert.Equal("fragment?query=value", fragment);
    }

    [Fact]
    public void SplitUri_WithQueryAndQuestionMarkInFragment_ShouldSplitAtDelimitersBeforeFragmentOnly()
    {
        var (path, query, fragment) = UriCreator.SplitUri("/path?query=value#fragment?not-a-query");

        Assert.Equal("/path", path);
        Assert.Equal("query=value", query);
        Assert.Equal("fragment?not-a-query", fragment);
    }

    [Fact]
    public void Host_SetWithPort_ShouldUpdateHostAndPort()
    {
        var creator = new UriCreator("http", "example.com")
        {
            Host = "example.com:8080",
        };

        Assert.Equal("example.com", creator.Host);
        Assert.Equal(8080, creator.Port);
    }

    [Fact]
    public void Host_SetWithIpv4AndPort_ShouldUpdateHostAndPort()
    {
        var creator = new UriCreator("http", "example.com")
        {
            Host = "192.168.1.1:8080",
        };

        Assert.Equal("192.168.1.1", creator.Host);
        Assert.Equal(8080, creator.Port);
    }

    [Fact]
    public void Host_SetWithIpv4_ShouldUpdateHost()
    {
        var creator = new UriCreator("http", "example.com", -1)
        {
            Host = "192.168.1.1",
        };

        Assert.Equal("192.168.1.1", creator.Host);
        Assert.Equal(-1, creator.Port);
    }

    [Fact]
    public void Host_SetWithIpv6AndPort_ShouldUpdateHostAndPort()
    {
        var creator = new UriCreator("http", "example.com")
        {
            Host = "[2001:db8::1]:8080",
        };

        Assert.Equal("[2001:db8::1]", creator.Host);
        Assert.Equal(8080, creator.Port);
    }

    [Fact]
    public void Host_SetWithIpv6_ShouldUpdateHost()
    {
        var creator = new UriCreator("http", "example.com")
        {
            Host = "[2001:db8::1]",
        };

        Assert.Equal("[2001:db8::1]", creator.Host);
        Assert.Equal(-1, creator.Port);
    }

    [Fact]
    public void Host_SetWithBareIpv6_ShouldAddBrackets()
    {
        var creator = new UriCreator("http", "example.com")
        {
            Host = "2001:db8::1",
        };

        Assert.Equal("[2001:db8::1]", creator.Host);
        Assert.Equal(-1, creator.Port);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Host_SetToNullOrEmpty_ShouldClearHost(string? host)
    {
        var creator = new UriCreator("http://example.com:8080/");

        creator.Host = host;

        Assert.Equal("", creator.Host);
        Assert.Equal(8080, creator.Port);
    }

    [Theory]
    [InlineData("HTTPS", "https")]
    [InlineData("Magnet", "magnet")]
    [InlineData("svn+ssh", "svn+ssh")]
    [InlineData("", "")]
    public void Scheme_SetValidValue_ShouldStoreLowercaseScheme(string scheme, string expected)
    {
        var creator = new UriCreator("http", "example.com", "/")
        {
            Scheme = scheme,
        };

        Assert.Equal(expected, creator.Scheme);
    }

    [Theory]
    [InlineData("http:")]
    [InlineData("1http")]
    [InlineData("ht tp")]
    [InlineData("-http")]
    public void Scheme_SetInvalidValue_ShouldThrowArgumentException(string scheme)
    {
        var creator = new UriCreator("http", "example.com", "/");

        Assert.Throws<ArgumentException>(() => creator.Scheme = scheme);
        Assert.Equal("http", creator.Scheme);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(65535)]
    public void Port_SetValidValue_ShouldUpdatePort(int port)
    {
        var creator = new UriCreator("http", "example.com", "/")
        {
            Port = port,
        };

        Assert.Equal(port, creator.Port);
    }

    [Theory]
    [InlineData(-2)]
    [InlineData(65536)]
    public void Port_SetOutOfRangeValue_ShouldThrowArgumentOutOfRangeException(int port)
    {
        var creator = new UriCreator("http", "example.com", 8080, "/");

        Assert.Throws<ArgumentOutOfRangeException>(() => creator.Port = port);
        Assert.Equal(8080, creator.Port);
    }

    [Theory]
    [InlineData("/a b", "/a%20b")]
    [InlineData("/a%20b", "/a%20b")]
    [InlineData("/a?b#c", "/a%3Fb%23c")]
    [InlineData("/路径", "/%E8%B7%AF%E5%BE%84")]
    [InlineData("/a:b@c/d;e=f", "/a:b@c/d;e=f")]
    [InlineData("100%", "100%25")]
    [InlineData("", "")]
    public void Path_Set_ShouldEscapeDisallowedCharactersAndKeepPercentEncodedOctets(string path, string expected)
    {
        var creator = new UriCreator("http", "example.com", "/")
        {
            Path = path,
        };

        Assert.Equal(expected, creator.Path);
    }

    [Theory]
    [InlineData("section", "section")]
    [InlineData("#section", "section")]
    [InlineData("##section", "%23section")]
    [InlineData("a b", "a%20b")]
    [InlineData("a%20b", "a%20b")]
    [InlineData("/path?query", "/path?query")]
    [InlineData("", "")]
    [InlineData("#", "")]
    public void Fragment_Set_ShouldRemoveOneLeadingHashAndEscapeDisallowedCharacters(string fragment, string expected)
    {
        var creator = new UriCreator("http", "example.com", "/")
        {
            Fragment = fragment,
        };

        Assert.Equal(expected, creator.Fragment);
    }

    [Theory]
    [InlineData("alice", "alice")]
    [InlineData("al:ice", "al%3Aice")]
    [InlineData("al@ice", "al%40ice")]
    [InlineData("al%40ice", "al%40ice")]
    [InlineData("a b", "a%20b")]
    public void UserName_Set_ShouldEscapeDisallowedCharacters(string userName, string expected)
    {
        var creator = new UriCreator("http", "example.com", "/")
        {
            UserName = userName,
        };

        Assert.Equal(expected, creator.UserName);
    }

    [Theory]
    [InlineData("secret", "secret")]
    [InlineData("p:ss", "p:ss")]
    [InlineData("p@ss", "p%40ss")]
    [InlineData("p/ss", "p%2Fss")]
    public void Password_Set_ShouldEscapeDisallowedCharacters(string password, string expected)
    {
        var creator = new UriCreator("http", "example.com", "/")
        {
            Password = password,
        };

        Assert.Equal(expected, creator.Password);
    }

    [Fact]
    public void StringProperties_SetToNull_ShouldThrowArgumentNullException()
    {
        var creator = new UriCreator("http", "example.com", "/");

        Assert.Throws<ArgumentNullException>(() => creator.Scheme = null!);
        Assert.Throws<ArgumentNullException>(() => creator.UserName = null!);
        Assert.Throws<ArgumentNullException>(() => creator.Password = null!);
        Assert.Throws<ArgumentNullException>(() => creator.Path = null!);
        Assert.Throws<ArgumentNullException>(() => creator.Fragment = null!);
    }
}
