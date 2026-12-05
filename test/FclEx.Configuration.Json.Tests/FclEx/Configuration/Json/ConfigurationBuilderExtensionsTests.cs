namespace FclEx.Configuration.Json;

public class ConfigurationBuilderExtensionsTests
{
    [Fact]
    public void ReplaceDefaultAppSettings_ReplacesInPlaceAndPreservesPrecedence()
    {
        using var dir = new TempDirectory();
        dir.WriteFile("appsettings.json", """{ "FromOld": "old", "Shared": "old-default", "Override": "old-default" }""");
        dir.WriteFile("appsettings.Development.json", """{ "FromOldEnv": "old-env", "Shared": "old-env" }""");
        dir.WriteFile("secrets.json", """{ "Secret": "secret-val", "Shared": "secret-val" }""");
        dir.WriteFile("custom.json", """{ "FromNew": "new-val", "Shared": "new-val", "Override": "new-val" }""");
        dir.WriteFile("custom.env.json", """{ "FromNew": "new-env-val" }""");

        var builder = new ConfigurationBuilder()
            .SetBasePath(dir.Path)
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Host"] = "host-val", ["Override"] = "host-val" })
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: false)
            .AddJsonFile("secrets.json", optional: false)
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Env"] = "env-val", ["Override"] = "env-val" });

        var returned = builder.ReplaceDefaultAppSettings(b => b
            .AddJsonFile("custom.json", optional: false)
            .AddJsonFile("custom.env.json", optional: false));

        Assert.Same(builder, returned);
        Assert.Equal(5, builder.Sources.Count);
        Assert.IsType<MemoryConfigurationSource>(builder.Sources[0]);
        Assert.Equal("custom.json", Assert.IsType<JsonConfigurationSource>(builder.Sources[1]).Path);
        Assert.Equal("custom.env.json", Assert.IsType<JsonConfigurationSource>(builder.Sources[2]).Path);
        Assert.Equal("secrets.json", Assert.IsType<JsonConfigurationSource>(builder.Sources[3]).Path);
        Assert.IsType<MemoryConfigurationSource>(builder.Sources[4]);

        var config = builder.Build();
        Assert.Null(config["FromOld"]);
        Assert.Null(config["FromOldEnv"]);
        Assert.Equal("host-val", config["Host"]);
        Assert.Equal("new-env-val", config["FromNew"]);
        Assert.Equal("secret-val", config["Secret"]);
        Assert.Equal("secret-val", config["Shared"]);
        Assert.Equal("env-val", config["Override"]);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_WithConfigurationManager_ReplacesAndAppliesSetBasePath()
    {
        using var originalDir = new TempDirectory();
        using var replacementDir = new TempDirectory();
        originalDir.WriteFile("appsettings.json", """{ "Key": "original", "OnlyOld": "yes" }""");
        originalDir.WriteFile("appsettings.Production.json", """{ "Key": "original-prod" }""");
        replacementDir.WriteFile("custom.json", """{ "Key": "replacement", "Override": "replacement" }""");

        using var manager = new ConfigurationManager();
        manager.SetBasePath(originalDir.Path);
        manager.AddJsonFile("appsettings.json", optional: false);
        manager.AddJsonFile("appsettings.Production.json", optional: false);
        manager.AddInMemoryCollection(new Dictionary<string, string?> { ["Override"] = "env" });

        manager.ReplaceDefaultAppSettings(b => b
            .SetBasePath(replacementDir.Path)
            .AddJsonFile("custom.json", optional: false));

        Assert.Null(manager["OnlyOld"]);
        Assert.Equal("replacement", manager["Key"]);
        Assert.Equal("env", manager["Override"]);

        var outerProvider = Assert.IsType<PhysicalFileProvider>(((IConfigurationBuilder)manager).Properties["FileProvider"]);
        Assert.Equal(
            Path.GetFullPath(originalDir.Path).TrimEnd(Path.DirectorySeparatorChar),
            Path.GetFullPath(outerProvider.Root).TrimEnd(Path.DirectorySeparatorChar));
    }

    [Theory]
    [InlineData("appsettings.json", true)]
    [InlineData("APPSETTINGS.JSON", true)]
    [InlineData("appsettings.Development.json", true)]
    [InlineData("AppSettings.Staging.JSON", true)]
    [InlineData("appsettings.a.b.json", true)]
    [InlineData("appsettings..json", false)]
    [InlineData("secrets.json", false)]
    [InlineData("myappsettings.json", false)]
    [InlineData("appsettings.json.bak", false)]
    [InlineData("configs/appsettings.json", false)]
    [InlineData("configs\\appsettings.Development.json", false)]
    [InlineData("/etc/app/appsettings.json", false)]
    [InlineData("C:\\app\\appsettings.json", false)]
    public void ReplaceDefaultAppSettings_MatchesExpectedPathsOnly(string sourcePath, bool shouldReplace)
    {
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(new JsonConfigurationSource { Path = sourcePath, Optional = true });

        builder.ReplaceDefaultAppSettings(
            b => b.AddInMemoryCollection(new Dictionary<string, string?> { ["Replaced"] = "true" }),
            MissingSourceBehavior.Skip);

        if (shouldReplace)
        {
            Assert.IsType<MemoryConfigurationSource>(Assert.Single(builder.Sources));
        }
        else
        {
            var remaining = Assert.IsType<JsonConfigurationSource>(Assert.Single(builder.Sources));
            Assert.Equal(sourcePath, remaining.Path);
        }
    }

    [Fact]
    public void ReplaceDefaultAppSettings_IgnoresJsonSourceWithNullOrEmptyPath()
    {
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(new JsonConfigurationSource { Path = null!, Optional = true });
        builder.Sources.Add(new JsonConfigurationSource { Path = string.Empty, Optional = true });

        var invoked = false;
        builder.ReplaceDefaultAppSettings(_ => invoked = true, MissingSourceBehavior.Skip);

        Assert.False(invoked);
        Assert.Equal(2, builder.Sources.Count);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_WithEnvironmentName_OnlyReplacesBaseAndMatchingEnvironment()
    {
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(new MemoryConfigurationSource());
        builder.Sources.Add(new JsonConfigurationSource { Path = "appsettings.json", Optional = true });
        builder.Sources.Add(new JsonConfigurationSource { Path = "appsettings.development.json", Optional = true });
        builder.Sources.Add(new JsonConfigurationSource { Path = "appsettings.local.json", Optional = true });
        builder.Sources.Add(new JsonConfigurationSource { Path = "appsettings.Production.json", Optional = true });
        builder.Sources.Add(new JsonConfigurationSource { Path = "sub/appsettings.Development.json", Optional = true });

        builder.ReplaceDefaultAppSettings("Development", b => b.AddJsonFile("custom.json", optional: true));

        var paths = builder.Sources
            .Select(s => s is JsonConfigurationSource json ? json.Path : s.GetType().Name)
            .ToArray();

        Assert.Equal(
            [
                nameof(MemoryConfigurationSource),
                "custom.json",
                "appsettings.local.json",
                "appsettings.Production.json",
                "sub/appsettings.Development.json",
            ],
            paths);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_WithEnvironmentName_NoMatchRespectsMissingBehavior()
    {
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(new JsonConfigurationSource { Path = "appsettings.Production.json", Optional = true });

        Assert.Throws<InvalidOperationException>(() =>
            builder.ReplaceDefaultAppSettings("Development", _ => { }, MissingSourceBehavior.Throw));
    }

    [Fact]
    public void ReplaceDefaultAppSettings_NonContiguousMatches_RemovesAllAndInsertsAtFirstIndex()
    {
        var builder = new ConfigurationBuilder();
        var middle = new MemoryConfigurationSource();
        builder.Sources.Add(new JsonConfigurationSource { Path = "appsettings.json", Optional = true });
        builder.Sources.Add(middle);
        builder.Sources.Add(new JsonConfigurationSource { Path = "appsettings.Development.json", Optional = true });

        builder.ReplaceDefaultAppSettings(b => b.AddJsonFile("replacement.json", optional: true));

        Assert.Equal(2, builder.Sources.Count);
        Assert.Equal("replacement.json", Assert.IsType<JsonConfigurationSource>(builder.Sources[0]).Path);
        Assert.Same(middle, builder.Sources[1]);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_SetBasePathInsideConfigure_AppliesWithoutMutatingOuterBuilder()
    {
        using var outerDir = new TempDirectory();
        using var innerDir = new TempDirectory();
        outerDir.WriteFile("outer.json", """{ "Outer": "from-outer" }""");
        innerDir.WriteFile("inner.json", """{ "Inner": "from-inner" }""");

        var builder = new ConfigurationBuilder()
            .SetBasePath(outerDir.Path)
            .AddJsonFile("appsettings.json", optional: true)
            .AddJsonFile("outer.json", optional: false);

        var originalProvider = builder.Properties["FileProvider"];

        builder.ReplaceDefaultAppSettings(b => b
            .SetBasePath(innerDir.Path)
            .AddJsonFile("inner.json", optional: false));

        Assert.Same(originalProvider, builder.Properties["FileProvider"]);

        var config = builder.Build();
        Assert.Equal("from-inner", config["Inner"]);
        Assert.Equal("from-outer", config["Outer"]);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_SetFileProviderInsideConfigure_DoesNotOverrideExplicitSourceProvider()
    {
        using var fallbackDir = new TempDirectory();
        using var explicitDir = new TempDirectory();
        fallbackDir.WriteFile("fallback.json", """{ "Fallback": "ok" }""");
        explicitDir.WriteFile("explicit.json", """{ "Explicit": "ok" }""");

        using var fallbackProvider = new PhysicalFileProvider(fallbackDir.Path);
        using var explicitProvider = new PhysicalFileProvider(explicitDir.Path);

        var builder = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true);

        builder.ReplaceDefaultAppSettings(b => b
            .SetFileProvider(fallbackProvider)
            .AddJsonFile("fallback.json", optional: false)
            .AddJsonFile(explicitProvider, "explicit.json", optional: false, reloadOnChange: false));

        Assert.False(builder.Properties.ContainsKey("FileProvider"));

        var config = builder.Build();
        Assert.Equal("ok", config["Fallback"]);
        Assert.Equal("ok", config["Explicit"]);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_WithoutCustomFileProvider_AllowsLaterSetBasePathOnOuterBuilder()
    {
        using var laterDir = new TempDirectory();
        laterDir.WriteFile("later.json", """{ "Later": "ok" }""");

        var builder = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json", optional: true)
            .ReplaceDefaultAppSettings(b => b.AddJsonFile("later.json", optional: false))
            .SetBasePath(laterDir.Path);

        var config = builder.Build();
        Assert.Equal("ok", config["Later"]);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_SetFileLoadExceptionHandlerInsideConfigure_AppliesOnlyToReplacementSources()
    {
        using var dir = new TempDirectory();
        dir.WriteFile("broken-replacement.json", "{ invalid json");
        dir.WriteFile("broken-outer.json", "{ invalid json");

        var handled = false;
        var builder = new ConfigurationBuilder()
            .SetBasePath(dir.Path)
            .AddJsonFile("appsettings.json", optional: true);

        builder.ReplaceDefaultAppSettings(b => b
            .SetFileLoadExceptionHandler(ctx =>
            {
                handled = true;
                ctx.Ignore = true;
            })
            .AddJsonFile("broken-replacement.json", optional: false));

        Assert.False(builder.Properties.ContainsKey("FileLoadExceptionHandler"));
        _ = builder.Build();
        Assert.True(handled);

        // Outer builder's own broken file should still throw because the handler was not leaked.
        builder.AddJsonFile("broken-outer.json", optional: false);
        var ex = Assert.Throws<InvalidDataException>(() => builder.Build());
        Assert.IsType<FormatException>(ex.InnerException);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_WhenNoMatch_DefaultPrependsBeforeExistingSources()
    {
        var builder = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Key"] = "existing" });

        builder.ReplaceDefaultAppSettings(b => b
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Key"] = "replacement", ["Added"] = "yes" }));

        Assert.Equal(2, builder.Sources.Count);
        var config = builder.Build();
        Assert.Equal("existing", config["Key"]);
        Assert.Equal("yes", config["Added"]);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_WhenNoMatchAndAppend_AppendsAfterExistingSources()
    {
        var builder = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Key"] = "existing" });

        builder.ReplaceDefaultAppSettings(
            b => b.AddInMemoryCollection(new Dictionary<string, string?> { ["Key"] = "replacement" }),
            MissingSourceBehavior.Append);

        Assert.Equal(2, builder.Sources.Count);
        var config = builder.Build();
        Assert.Equal("replacement", config["Key"]);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_WhenNoMatchAndSkip_DoesNotInvokeConfigureOrModifyBuilder()
    {
        var existing = new MemoryConfigurationSource();
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(existing);

        var invoked = false;
        var returned = builder.ReplaceDefaultAppSettings(_ => invoked = true, MissingSourceBehavior.Skip);

        Assert.Same(builder, returned);
        Assert.False(invoked);
        Assert.Same(existing, Assert.Single(builder.Sources));
    }

    [Fact]
    public void ReplaceDefaultAppSettings_WhenNoMatchAndThrow_ThrowsWithoutInvokingConfigure()
    {
        var existing = new MemoryConfigurationSource();
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(existing);

        var invoked = false;
        Assert.Throws<InvalidOperationException>(() =>
            builder.ReplaceDefaultAppSettings(_ => invoked = true, MissingSourceBehavior.Throw));

        Assert.False(invoked);
        Assert.Same(existing, Assert.Single(builder.Sources));
    }

    [Fact]
    public void ReplaceDefaultAppSettings_EmptyConfigure_RemovesMatchingSources()
    {
        var env = new MemoryConfigurationSource();
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(new JsonConfigurationSource { Path = "appsettings.json", Optional = true });
        builder.Sources.Add(new JsonConfigurationSource { Path = "appsettings.Development.json", Optional = true });
        builder.Sources.Add(env);

        builder.ReplaceDefaultAppSettings(_ => { });

        Assert.Same(env, Assert.Single(builder.Sources));
    }

    [Fact]
    public void ReplaceDefaultAppSettings_WhenConfigureThrows_LeavesOriginalSourcesUnchanged()
    {
        var appSettings = new JsonConfigurationSource { Path = "appsettings.json", Optional = true };
        var env = new MemoryConfigurationSource();
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(appSettings);
        builder.Sources.Add(env);

        Assert.Throws<InvalidOperationException>(() =>
            builder.ReplaceDefaultAppSettings(_ => throw new InvalidOperationException("boom")));

        Assert.Equal(2, builder.Sources.Count);
        Assert.Same(appSettings, builder.Sources[0]);
        Assert.Same(env, builder.Sources[1]);
    }

    [Fact]
    public void ReplaceDefaultAppSettings_InvalidArguments_ThrowExpectedExceptions()
    {
        IConfigurationBuilder nullBuilder = null!;
        var builder = new ConfigurationBuilder();
        builder.Sources.Add(new JsonConfigurationSource { Path = "appsettings.json", Optional = true });

        Assert.Throws<ArgumentNullException>(() => nullBuilder.ReplaceDefaultAppSettings(_ => { }));
        Assert.Throws<ArgumentNullException>(() => builder.ReplaceDefaultAppSettings(null!));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            builder.ReplaceDefaultAppSettings(_ => { }, (MissingSourceBehavior)999));

        Assert.Throws<ArgumentNullException>(() => nullBuilder.ReplaceDefaultAppSettings("Development", _ => { }));
        Assert.Throws<ArgumentNullException>(() => builder.ReplaceDefaultAppSettings((string)null!, _ => { }));
        Assert.Throws<ArgumentException>(() => builder.ReplaceDefaultAppSettings(string.Empty, _ => { }));
        Assert.Throws<ArgumentException>(() => builder.ReplaceDefaultAppSettings("   ", _ => { }));
        Assert.Throws<ArgumentNullException>(() => builder.ReplaceDefaultAppSettings("Development", null!));
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            builder.ReplaceDefaultAppSettings("Development", _ => { }, (MissingSourceBehavior)999));
    }

    private sealed class TempDirectory : IDisposable
    {
        public string Path { get; } = System.IO.Path.Combine(
            System.IO.Path.GetTempPath(),
            "FclEx.Configuration.Json.Tests." + Guid.NewGuid().ToString("N"));

        public TempDirectory()
        {
            Directory.CreateDirectory(Path);
        }

        public void WriteFile(string relativePath, string content)
        {
            var fullPath = System.IO.Path.Combine(Path, relativePath);
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(fullPath)!);
            File.WriteAllText(fullPath, content);
        }

        public void Dispose()
        {
            if (Directory.Exists(Path))
            {
                try
                {
                    Directory.Delete(Path, recursive: true);
                }
                catch (IOException)
                {
                }
                catch (UnauthorizedAccessException)
                {
                }
            }
        }
    }
}
