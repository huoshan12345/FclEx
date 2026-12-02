namespace FclEx.Utils;

public partial class UriCreatorTests
{
    private const string MagnetInfoHash = "urn:btih:c12fe1c06bba254a9dc9f519b335aa7c1367a88a";

    [Fact]
    public void Constructor_WithMinimalMagnetUriString_ShouldParseComponentsCorrectly()
    {
        var creator = new UriCreator($"magnet:?xt={MagnetInfoHash}");

        Assert.Equal("magnet", creator.Scheme);
        Assert.Equal("", creator.Host);
        Assert.Equal(-1, creator.Port);
        Assert.Equal("", creator.Path);
        Assert.Equal(MagnetInfoHash, creator.Query["xt"]);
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
        Assert.Equal(MagnetInfoHash, creator.Query["xt"]);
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
        const string xtV2 = "urn:btmh:1220caf1e1c30e81cb361b9ee167c4aa64228a7db4cfa9ec38b0a294b6286f535011";
        var creator = new UriCreator($"magnet:?xt={MagnetInfoHash}&xt={xtV2}&dn=Hybrid+Torrent");

        Assert.Equal("magnet", creator.Scheme);
        Assert.Equal([MagnetInfoHash, xtV2], creator.Query.GetValues("xt"));
        Assert.Equal("Hybrid Torrent", creator.Query["dn"]);
    }

    [Fact]
    public void Constructor_WithMagnetUriObjectAndFragment_ShouldParseCorrectly()
    {
        var uri = new Uri($"magnet:?xt={MagnetInfoHash}&dn=Sample#details");
        var creator = new UriCreator(uri);

        Assert.Equal("magnet", creator.Scheme);
        Assert.Equal("", creator.Host);
        Assert.Equal("", creator.Path);
        Assert.Equal(MagnetInfoHash, creator.Query["xt"]);
        Assert.Equal("Sample", creator.Query["dn"]);
        Assert.Equal("details", creator.Fragment);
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
    public void Path_SetEmptyOnMagnetUri_ShouldStayEmpty()
    {
        var creator = new UriCreator($"magnet:?xt={MagnetInfoHash}")
        {
            Path = "",
        };

        Assert.Equal("", creator.Path);
        Assert.Equal($"magnet:?xt={MagnetInfoHash}", creator.ToString());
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
        Assert.Equal(MagnetInfoHash, reparsed.Query["xt"]);
        Assert.Equal("Example File", reparsed.Query["dn"]);
        Assert.Equal("http://tracker1.example.com:6969/announce", reparsed.Query["tr"]);
    }

    [Fact]
    public void Build_AfterModifyingParsedMagnetUri_ShouldPreserveSchemeAndUpdatedQuery()
    {
        var creator = new UriCreator($"magnet:?xt={MagnetInfoHash}&tr=http%3A%2F%2Ftracker1.example.com%2Fannounce")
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
        Assert.Equal(MagnetInfoHash, reparsed.Query["xt"]);
        Assert.Equal("Updated Name", reparsed.Query["dn"]);
        Assert.Equal(
            ["http://tracker1.example.com/announce", "udp://tracker2.example.com:80/announce"],
            reparsed.Query.GetValues("tr"));
    }

    [Fact]
    public void Build_FromScratchWithMagnetScheme_ShouldProduceAbsoluteMagnetUri()
    {
        var creator = new UriCreator("magnet", null, null)
            .AddQueryParam("xt", MagnetInfoHash)
            .AddQueryParam("dn", "Ubuntu ISO")
            .AddQueryParam("tr", "http://tracker1.example.com:6969/announce")
            .AddQueryParam("tr", "udp://tracker2.example.com:80/announce");

        var built = creator.Build();

        Assert.True(built.IsAbsoluteUri);
        Assert.Equal("magnet", built.Scheme);
        Assert.Equal("", built.Host);
        Assert.Equal("", built.AbsolutePath);

        var reparsed = new UriCreator(built);
        Assert.Equal(MagnetInfoHash, reparsed.Query["xt"]);
        Assert.Equal("Ubuntu ISO", reparsed.Query["dn"]);
        Assert.Equal(
            ["http://tracker1.example.com:6969/announce", "udp://tracker2.example.com:80/announce"],
            reparsed.Query.GetValues("tr"));
    }

    [Fact]
    public void Build_FromEmptyMagnetSchemeUri_ShouldProduceAbsoluteMagnetUri()
    {
        var creator = new UriCreator("magnet:")
            .AddQueryParam("xt", MagnetInfoHash);

        var built = creator.Build();

        Assert.True(built.IsAbsoluteUri);
        Assert.Equal("magnet", built.Scheme);
        Assert.Equal("", built.Host);
        Assert.Equal("", built.AbsolutePath);
    }

    [Fact]
    public void ToString_WithMagnetUri_ShouldPreserveUnencodedUrnColonsInXt()
    {
        var magnet = $"magnet:?xt={MagnetInfoHash}";
        var creator = new UriCreator(magnet);

        Assert.Equal(magnet, creator.ToString());
    }

    [Fact]
    public void ToString_FromScratchWithMagnetScheme_ShouldProduceCanonicalMagnetText()
    {
        var creator = new UriCreator("magnet", null, null)
            .AddQueryParam("xt", MagnetInfoHash)
            .AddQueryParam("dn", "Ubuntu 24.04 中文")
            .AddQueryParam("tr", "udp://tracker.example.com:80/announce");

        Assert.Equal(
            $"magnet:?xt={MagnetInfoHash}&dn=Ubuntu%2024.04%20%E4%B8%AD%E6%96%87&tr=udp://tracker.example.com:80/announce",
            creator.ToString());
    }

    [Fact]
    public void ToString_WithMagnetTrackerContainingQuery_ShouldEncodeAmpersandAndEquals()
    {
        var creator = new UriCreator("magnet", null, null)
            .AddQueryParam("xt", MagnetInfoHash)
            .AddQueryParam("tr", "http://tracker.example.com/announce?passkey=a&b=c");

        Assert.Equal(
            $"magnet:?xt={MagnetInfoHash}&tr=http://tracker.example.com/announce?passkey%3Da%26b%3Dc",
            creator.ToString());
        Assert.Equal("http://tracker.example.com/announce?passkey=a&b=c", new UriCreator(creator.Build()).Query["tr"]);
    }
}
