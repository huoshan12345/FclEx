namespace FclEx.Utils;

public class UriCreatorTests
{
    [Fact]
    public void Constructor_WithoutSchemeHost_ShouldInitializeUriBuilderCorrectly()
    {
        var creator = new UriCreator("", "", -1);
        Assert.Equal("", creator.Scheme);
        Assert.Equal("", creator.Host);
        Assert.Equal(-1, creator.Port);
    }

    [Fact]
    public void Constructor_WithSchemeHostAndPort_ShouldInitializeUriBuilderCorrectly()
    {
        var creator = new UriCreator("http", "example.com", 8080);
        Assert.Equal("http", creator.Scheme);
        Assert.Equal("example.com", creator.Host);
        Assert.Equal(8080, creator.Port);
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
        Assert.Equal("fragment", creator.Fragment.TrimStart('#'));
    }

    [Fact]
    public void Constructor_WithRelativeUri_ShouldInitializeCorrectly()
    {
        var creator = new UriCreator("/path?query=value#fragment");
        Assert.Equal("/path", creator.Path);
        Assert.Equal("value", creator.Query["query"]);
        Assert.Equal("fragment", creator.Fragment.TrimStart('#'));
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
    public void Constructor_WithMinimalMagnetUriString_ShouldParseComponentsCorrectly()
    {
        const string infoHash = "urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a";
        var creator = new UriCreator($"magnet:?xt={infoHash}");

        Assert.Equal("magnet", creator.Scheme);
        Assert.Equal("", creator.Host);
        Assert.Equal(-1, creator.Port);
        Assert.Equal("", creator.Path);
        Assert.Equal(infoHash, creator.Query["xt"]);
        Assert.Equal("", creator.Fragment);
    }

    [Fact]
    public void Constructor_WithFullMagnetUriString_ShouldParseAllParametersCorrectly()
    {
        const string magnet =
            "magnet:?xt=urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a" +
            "&dn=Ubuntu+24.04%20%E4%B8%AD%E6%96%87" +
            "&xl=1048576" +
            "&tr=http%3A%2F%2Ftracker1.example.com%3A6969%2Fannounce" +
            "&tr=udp%3A%2F%2Ftracker2.example.com%3A80%2Fannounce" +
            "&ws=https%3A%2F%2Fmirror.example.com%2Fubuntu.iso";

        var creator = new UriCreator(magnet);

        Assert.Equal("magnet", creator.Scheme);
        Assert.Equal("", creator.Host);
        Assert.Equal(-1, creator.Port);
        Assert.Equal("", creator.Path);
        Assert.Equal("urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a", creator.Query["xt"]);
        Assert.Equal("Ubuntu 24.04 中文", creator.Query["dn"]);
        Assert.Equal("1048576", creator.Query["xl"]);
        Assert.Equal(
            ["http://tracker1.example.com:6969/announce", "udp://tracker2.example.com:80/announce"],
            creator.Query.GetValues("tr"));
        Assert.Equal("https://mirror.example.com/ubuntu.iso", creator.Query["ws"]);
    }

    [Fact]
    public void Constructor_WithHybridBitTorrentV1AndV2MagnetUri_ShouldPreserveMultipleXtParameters()
    {
        const string xtV1 = "urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a";
        const string xtV2 = "urn:btmh:1220caf1e1c30e81cb361b9ee167c4aa64228a7db4cfa9ec38b0a294b6286f535011";
        var creator = new UriCreator($"magnet:?xt={xtV1}&xt={xtV2}&dn=Hybrid+Torrent");

        Assert.Equal("magnet", creator.Scheme);
        Assert.Equal([xtV1, xtV2], creator.Query.GetValues("xt"));
        Assert.Equal("Hybrid Torrent", creator.Query["dn"]);
    }

    [Fact]
    public void Constructor_WithMagnetUriObjectAndFragment_ShouldParseCorrectly()
    {
        var uri = new Uri("magnet:?xt=urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a&dn=Sample#details");
        var creator = new UriCreator(uri);

        Assert.Equal("magnet", creator.Scheme);
        Assert.Equal("", creator.Host);
        Assert.Equal("", creator.Path);
        Assert.Equal("urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a", creator.Query["xt"]);
        Assert.Equal("Sample", creator.Query["dn"]);
        Assert.Equal("details", creator.Fragment.TrimStart('#'));
    }

    [Fact]
    public void Constructor_WithMagnetSchemeAndEmptyHostAndPath_ShouldNotInjectSlashPath()
    {
        var creator = new UriCreator("magnet", "", "");

        Assert.Equal("magnet", creator.Scheme);
        Assert.Equal("", creator.Host);
        Assert.Equal(-1, creator.Port);
        Assert.Equal("", creator.Path);
    }

    [Fact]
    public void Build_FromParsedMagnetUri_ShouldPreserveAbsoluteMagnetUriAndRoundTrip()
    {
        const string magnet =
            "magnet:?xt=urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a" +
            "&dn=Example+File" +
            "&tr=http%3A%2F%2Ftracker1.example.com%3A6969%2Fannounce";

        var creator = new UriCreator(magnet);
        var built = creator.Build();

        Assert.True(built.IsAbsoluteUri);
        Assert.Equal("magnet", built.Scheme);
        Assert.Equal("", built.Host);
        Assert.Equal("", built.AbsolutePath);

        var reparsed = new UriCreator(built);
        Assert.Equal("magnet", reparsed.Scheme);
        Assert.Equal("urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a", reparsed.Query["xt"]);
        Assert.Equal("Example File", reparsed.Query["dn"]);
        Assert.Equal("http://tracker1.example.com:6969/announce", reparsed.Query["tr"]);
    }

    [Fact]
    public void Build_AfterModifyingParsedMagnetUri_ShouldPreserveSchemeAndUpdatedQuery()
    {
        var creator = new UriCreator("magnet:?xt=urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a&tr=http%3A%2F%2Ftracker1.example.com%2Fannounce")
            .AddQueryParam("tr", "udp://tracker2.example.com:80/announce")
            .AddQueryParam("dn", "Updated Name")
            .Fragment("part1");

        var built = creator.Build();

        Assert.True(built.IsAbsoluteUri);
        Assert.Equal("magnet", built.Scheme);
        Assert.Equal("", built.Host);
        Assert.Equal("", built.AbsolutePath);
        Assert.Equal("#part1", built.Fragment);

        var reparsed = new UriCreator(built);
        Assert.Equal("urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a", reparsed.Query["xt"]);
        Assert.Equal("Updated Name", reparsed.Query["dn"]);
        Assert.Equal(
            ["http://tracker1.example.com/announce", "udp://tracker2.example.com:80/announce"],
            reparsed.Query.GetValues("tr"));
    }

    [Fact]
    public void Build_FromScratchWithMagnetScheme_ShouldProduceAbsoluteMagnetUri()
    {
        var creator = new UriCreator("magnet", null, null)
            .AddQueryParam("xt", "urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a")
            .AddQueryParam("dn", "Ubuntu ISO")
            .AddQueryParam("tr", "http://tracker1.example.com:6969/announce")
            .AddQueryParam("tr", "udp://tracker2.example.com:80/announce");

        var built = creator.Build();

        Assert.True(built.IsAbsoluteUri);
        Assert.Equal("magnet", built.Scheme);
        Assert.Equal("", built.Host);
        Assert.Equal("", built.AbsolutePath);

        var reparsed = new UriCreator(built);
        Assert.Equal("urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a", reparsed.Query["xt"]);
        Assert.Equal("Ubuntu ISO", reparsed.Query["dn"]);
        Assert.Equal(
            ["http://tracker1.example.com:6969/announce", "udp://tracker2.example.com:80/announce"],
            reparsed.Query.GetValues("tr"));
    }

    [Fact]
    public void Build_FromEmptyMagnetSchemeUri_ShouldProduceAbsoluteMagnetUri()
    {
        var creator = new UriCreator("magnet:")
            .AddQueryParam("xt", "urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a");

        var built = creator.Build();

        Assert.True(built.IsAbsoluteUri);
        Assert.Equal("magnet", built.Scheme);
        Assert.Equal("", built.Host);
        Assert.Equal("", built.AbsolutePath);
    }

    [Fact]
    public void ToString_WithMagnetUri_ShouldPreserveUnencodedUrnColonsInXt()
    {
        const string magnet = "magnet:?xt=urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a";
        var creator = new UriCreator(magnet);

        Assert.Equal(magnet, creator.ToString());
    }
}
