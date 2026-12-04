namespace FclEx.Configuration;

public class ConfigurationBuilderExtensionsTests
{
    [Fact]
    public void ReplaceSources_ReplacesMatchedSourcesInPlaceAndPreservesPrecedence()
    {
        var first = new MemoryConfigurationSource { InitialData = new Dictionary<string, string?> { ["Host"] = "host", ["Shared"] = "host" } };
        var target1 = new TaggedConfigurationSource("target-1", new Dictionary<string, string?> { ["Old"] = "old-1", ["Shared"] = "old-1" });
        var target2 = new TaggedConfigurationSource("target-2", new Dictionary<string, string?> { ["Old2"] = "old-2", ["Shared"] = "old-2" });
        var last = new MemoryConfigurationSource { InitialData = new Dictionary<string, string?> { ["Env"] = "env", ["Override"] = "env" } };

        var builder = new ConfigurationBuilder();
        builder.Sources.Add(first);
        builder.Sources.Add(target1);
        builder.Sources.Add(target2);
        builder.Sources.Add(last);

        var returned = builder.ReplaceSources(
            static s => s is TaggedConfigurationSource,
            b => b
                .AddInMemoryCollection(new Dictionary<string, string?> { ["New"] = "new-1", ["Shared"] = "new-1", ["Override"] = "new-1" })
                .AddInMemoryCollection(new Dictionary<string, string?> { ["New"] = "new-2" }));

        Assert.Same(builder, returned);
        Assert.Equal(4, builder.Sources.Count);
        Assert.Same(first, builder.Sources[0]);
        Assert.IsType<MemoryConfigurationSource>(builder.Sources[1]);
        Assert.IsType<MemoryConfigurationSource>(builder.Sources[2]);
        Assert.Same(last, builder.Sources[3]);

        var config = builder.Build();
        Assert.Equal("host", config["Host"]);
        Assert.Null(config["Old"]);
        Assert.Null(config["Old2"]);
        Assert.Equal("new-2", config["New"]);
        Assert.Equal("new-1", config["Shared"]);
        Assert.Equal("env", config["Env"]);
        Assert.Equal("env", config["Override"]);
    }

    [Fact]
    public void ReplaceSources_WithConfigurationManager_ReplacesInPlace()
    {
        using var manager = new ConfigurationManager();
        manager.Sources.Add(new TaggedConfigurationSource("target", new Dictionary<string, string?> { ["Key"] = "old", ["OnlyOld"] = "yes" }));
        manager.AddInMemoryCollection(new Dictionary<string, string?> { ["Override"] = "env" });

        manager.ReplaceSources(
            static s => s is TaggedConfigurationSource,
            b => b.AddInMemoryCollection(new Dictionary<string, string?> { ["Key"] = "new", ["Override"] = "new" }));

        Assert.Null(manager["OnlyOld"]);
        Assert.Equal("new", manager["Key"]);
        Assert.Equal("env", manager["Override"]);
    }

    [Fact]
    public void ReplaceSources_NonContiguousMatches_RemovesAllAndInsertsAtFirstIndex()
    {
        var middle = new MemoryConfigurationSource();
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(new TaggedConfigurationSource("a", []));
        builder.Sources.Add(middle);
        builder.Sources.Add(new TaggedConfigurationSource("b", []));

        var replacement = new MemoryConfigurationSource();
        builder.ReplaceSources(
            static s => s is TaggedConfigurationSource,
            b => b.Sources.Add(replacement));

        Assert.Equal(2, builder.Sources.Count);
        Assert.Same(replacement, builder.Sources[0]);
        Assert.Same(middle, builder.Sources[1]);
    }

    [Fact]
    public void ReplaceSources_CopiesPropertiesToTempWithoutMutatingOuterProperties()
    {
        var builder = new ConfigurationBuilder();
        builder.Properties["Existing"] = "outer-value";
        builder.Sources.Add(new TaggedConfigurationSource("target", []));

        object? seenExisting = null;
        builder.ReplaceSources(
            static s => s is TaggedConfigurationSource,
            b =>
            {
                seenExisting = b.Properties["Existing"];
                b.Properties["Existing"] = "inner-override";
                b.Properties["TempOnly"] = 123;
            });

        Assert.Equal("outer-value", seenExisting);
        Assert.Equal("outer-value", builder.Properties["Existing"]);
        Assert.False(builder.Properties.ContainsKey("TempOnly"));
    }

    [Fact]
    public void ReplaceSources_WhenNoMatch_DefaultPrependsBeforeExistingSources()
    {
        var builder = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Key"] = "existing" });

        builder.ReplaceSources(
            static s => s is TaggedConfigurationSource,
            b => b.AddInMemoryCollection(new Dictionary<string, string?> { ["Key"] = "replacement", ["Added"] = "yes" }));

        Assert.Equal(2, builder.Sources.Count);
        var config = builder.Build();
        Assert.Equal("existing", config["Key"]);
        Assert.Equal("yes", config["Added"]);
    }

    [Fact]
    public void ReplaceSources_WhenNoMatchAndAppend_AppendsAfterExistingSources()
    {
        var builder = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Key"] = "existing" });

        builder.ReplaceSources(
            static s => s is TaggedConfigurationSource,
            b => b.AddInMemoryCollection(new Dictionary<string, string?> { ["Key"] = "replacement" }),
            MissingSourceBehavior.Append);

        Assert.Equal(2, builder.Sources.Count);
        var config = builder.Build();
        Assert.Equal("replacement", config["Key"]);
    }

    [Fact]
    public void ReplaceSources_WhenNoMatchAndSkip_DoesNotInvokeConfigureOrModifyBuilder()
    {
        var existing = new MemoryConfigurationSource();
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(existing);

        var invoked = false;
        var returned = builder.ReplaceSources(
            static s => s is TaggedConfigurationSource,
            _ => invoked = true,
            MissingSourceBehavior.Skip);

        Assert.Same(builder, returned);
        Assert.False(invoked);
        Assert.Same(existing, Assert.Single(builder.Sources));
    }

    [Fact]
    public void ReplaceSources_WhenNoMatchAndThrow_ThrowsWithoutInvokingConfigure()
    {
        var existing = new MemoryConfigurationSource();
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(existing);

        var invoked = false;
        Assert.Throws<InvalidOperationException>(() =>
            builder.ReplaceSources(
                static s => s is TaggedConfigurationSource,
                _ => invoked = true,
                MissingSourceBehavior.Throw));

        Assert.False(invoked);
        Assert.Same(existing, Assert.Single(builder.Sources));
    }

    [Fact]
    public void ReplaceSources_EmptyConfigure_RemovesMatchedSources()
    {
        var keep = new MemoryConfigurationSource();
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(new TaggedConfigurationSource("a", []));
        builder.Sources.Add(keep);

        builder.ReplaceSources(static s => s is TaggedConfigurationSource, _ => { });

        Assert.Same(keep, Assert.Single(builder.Sources));
    }

    [Fact]
    public void ReplaceSources_WhenConfigureThrows_LeavesOriginalSourcesUnchanged()
    {
        var target = new TaggedConfigurationSource("target", []);
        var keep = new MemoryConfigurationSource();
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(target);
        builder.Sources.Add(keep);

        Assert.Throws<InvalidOperationException>(() =>
            builder.ReplaceSources(
                static s => s is TaggedConfigurationSource,
                _ => throw new InvalidOperationException("boom")));

        Assert.Equal(2, builder.Sources.Count);
        Assert.Same(target, builder.Sources[0]);
        Assert.Same(keep, builder.Sources[1]);
    }

    [Fact]
    public void ReplaceSources_InvalidArguments_ThrowExpectedExceptions()
    {
        IConfigurationBuilder nullBuilder = null!;
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(new TaggedConfigurationSource("target", []));

        Assert.Throws<ArgumentNullException>(() => nullBuilder.ReplaceSources(_ => true, _ => { }));
        Assert.Throws<ArgumentNullException>(() => builder.ReplaceSources(null!, _ => { }));
        Assert.Throws<ArgumentNullException>(() => builder.ReplaceSources(_ => true, null!));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            builder.ReplaceSources(_ => true, _ => { }, (MissingSourceBehavior)999));
    }

    private sealed class TaggedConfigurationSource(string tag, IEnumerable<KeyValuePair<string, string?>>? data = null) : IConfigurationSource
    {
        public string Tag { get; } = tag;

        public IConfigurationProvider Build(IConfigurationBuilder builder)
            => new MemoryConfigurationProvider(new MemoryConfigurationSource { InitialData = data });
    }
}
