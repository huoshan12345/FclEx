namespace FclEx.Configuration.Json;

/// <summary>
/// Extension methods for <see cref="IConfigurationBuilder"/> targeting JSON configuration sources.
/// </summary>
public static class ConfigurationBuilderExtensions
{
    private const string AppSettingsFileName = "appsettings.json";
    private const string AppSettingsPrefix = "appsettings.";
    private const string JsonExtension = ".json";
    private const string FileProviderKey = "FileProvider";
    private const string FileLoadExceptionHandlerKey = "FileLoadExceptionHandler";
    private static readonly char[] PathSeparators = ['/', '\\'];

    /// <summary>
    /// Replaces default <c>appsettings.json</c> and <c>appsettings.&lt;environment&gt;.json</c> sources in place
    /// while preserving the relative order of surrounding configuration sources.
    /// </summary>
    /// <param name="builder">The configuration builder to modify.</param>
    /// <param name="configure">
    /// A delegate that registers replacement sources on a temporary <see cref="IConfigurationBuilder"/>
    /// initialized with a copy of <paramref name="builder"/>'s properties.
    /// </param>
    /// <param name="missingBehavior">
    /// Controls how the operation behaves when <paramref name="builder"/> contains no matching default appsettings sources.
    /// Defaults to <see cref="MissingSourceBehavior.Prepend"/> so replacement sources remain at low precedence.
    /// </param>
    /// <returns>The same <paramref name="builder"/> instance for chaining.</returns>
    /// <remarks>
    /// Matching targets only <see cref="JsonConfigurationSource"/> entries whose <see cref="FileConfigurationSource.Path"/>
    /// is a bare file name (without directory separators) equal to <c>appsettings.json</c> or matching
    /// <c>appsettings.&lt;non-empty&gt;.json</c> (case-insensitive). When multiple matching sources exist, all of them are
    /// removed and the replacement sources are inserted at the index of the first matched source.
    /// <para>
    /// <paramref name="configure"/> runs before existing sources are removed, so an exception thrown by
    /// <paramref name="configure"/> leaves <paramref name="builder"/> unchanged. Changes made inside
    /// <paramref name="configure"/> via <c>SetBasePath</c>, <c>SetFileProvider</c>, or
    /// <c>SetFileLoadExceptionHandler</c> are scoped to <see cref="FileConfigurationSource"/> instances added during
    /// <paramref name="configure"/> without mutating <paramref name="builder"/>'s properties; other custom property
    /// changes on the temporary builder are not copied back to <paramref name="builder"/>.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/> or <paramref name="configure"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="missingBehavior"/> is not a valid <see cref="MissingSourceBehavior"/> value.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// No matching sources are found and <paramref name="missingBehavior"/> is <see cref="MissingSourceBehavior.Throw"/>.
    /// </exception>
    public static IConfigurationBuilder ReplaceDefaultAppSettings(
        this IConfigurationBuilder builder,
        Action<IConfigurationBuilder> configure,
        MissingSourceBehavior missingBehavior = MissingSourceBehavior.Prepend)
    {
        Check.NotNull(builder);
        Check.NotNull(configure);

        return ReplaceSources(
            builder,
            static source => source is JsonConfigurationSource { Path: { Length: > 0 } path }
                && IsDefaultAppSettings(path),
            configure,
            missingBehavior);
    }

    /// <summary>
    /// Replaces default <c>appsettings.json</c> and <c>appsettings.{<paramref name="environmentName"/>}.json</c> sources
    /// in place while preserving the relative order of surrounding configuration sources.
    /// </summary>
    /// <param name="builder">The configuration builder to modify.</param>
    /// <param name="environmentName">
    /// The environment name used to match <c>appsettings.{environmentName}.json</c> in addition to <c>appsettings.json</c>.
    /// </param>
    /// <param name="configure">
    /// A delegate that registers replacement sources on a temporary <see cref="IConfigurationBuilder"/>
    /// initialized with a copy of <paramref name="builder"/>'s properties.
    /// </param>
    /// <param name="missingBehavior">
    /// Controls how the operation behaves when <paramref name="builder"/> contains no matching default appsettings sources.
    /// Defaults to <see cref="MissingSourceBehavior.Prepend"/> so replacement sources remain at low precedence.
    /// </param>
    /// <returns>The same <paramref name="builder"/> instance for chaining.</returns>
    /// <remarks>
    /// Unlike the overload without <paramref name="environmentName"/>, this overload matches only bare file names
    /// equal to <c>appsettings.json</c> or <c>appsettings.{environmentName}.json</c> (case-insensitive), leaving other
    /// files such as <c>appsettings.local.json</c> untouched.
    /// <para>
    /// <paramref name="configure"/> runs before existing sources are removed, so an exception thrown by
    /// <paramref name="configure"/> leaves <paramref name="builder"/> unchanged. Changes made inside
    /// <paramref name="configure"/> via <c>SetBasePath</c>, <c>SetFileProvider</c>, or
    /// <c>SetFileLoadExceptionHandler</c> are scoped to <see cref="FileConfigurationSource"/> instances added during
    /// <paramref name="configure"/> without mutating <paramref name="builder"/>'s properties; other custom property
    /// changes on the temporary builder are not copied back to <paramref name="builder"/>.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/>, <paramref name="environmentName"/>, or <paramref name="configure"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// <paramref name="environmentName"/> is empty or consists only of white-space characters.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="missingBehavior"/> is not a valid <see cref="MissingSourceBehavior"/> value.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// No matching sources are found and <paramref name="missingBehavior"/> is <see cref="MissingSourceBehavior.Throw"/>.
    /// </exception>
    public static IConfigurationBuilder ReplaceDefaultAppSettings(
        this IConfigurationBuilder builder,
        string environmentName,
        Action<IConfigurationBuilder> configure,
        MissingSourceBehavior missingBehavior = MissingSourceBehavior.Prepend)
    {
        Check.NotNull(builder);
        Check.NotEmpty(environmentName);
        if (string.IsNullOrWhiteSpace(environmentName))
            throw new ArgumentException("The environment name cannot be white space.", nameof(environmentName));
        Check.NotNull(configure);

        return ReplaceSources(
            builder,
            source => source is JsonConfigurationSource { Path: { Length: > 0 } path }
                && IsDefaultAppSettings(path, environmentName),
            configure,
            missingBehavior);
    }

    private static IConfigurationBuilder ReplaceSources(
        IConfigurationBuilder builder,
        Func<IConfigurationSource, bool> match,
        Action<IConfigurationBuilder> configure,
        MissingSourceBehavior missingBehavior)
    {
        if (missingBehavior is < MissingSourceBehavior.Prepend or > MissingSourceBehavior.Throw)
            throw new ArgumentOutOfRangeException(nameof(missingBehavior), missingBehavior, "Invalid missing source behavior.");

        List<int>? matchedIndices = null;
        for (var i = 0; i < builder.Sources.Count; i++)
        {
            if (match(builder.Sources[i]))
            {
                matchedIndices ??= [];
                matchedIndices.Add(i);
            }
        }

        int insertIndex;
        if (matchedIndices is null)
        {
            switch (missingBehavior)
            {
                case MissingSourceBehavior.Prepend:
                    insertIndex = 0;
                    break;
                case MissingSourceBehavior.Append:
                    insertIndex = builder.Sources.Count;
                    break;
                case MissingSourceBehavior.Skip:
                    return builder;
                case MissingSourceBehavior.Throw:
                    throw new InvalidOperationException("No matching default appsettings configuration sources were found.");
                default:
                    throw new ArgumentOutOfRangeException(nameof(missingBehavior), missingBehavior, "Invalid missing source behavior.");
            }
        }
        else
        {
            insertIndex = matchedIndices[0];
        }

        var temp = new ConfigurationBuilder();
        foreach (var (key, value) in builder.Properties)
        {
            temp.Properties[key] = value;
        }

        builder.Properties.TryGetValue(FileProviderKey, out var originalFileProvider);
        builder.Properties.TryGetValue(FileLoadExceptionHandlerKey, out var originalExceptionHandler);

        configure(temp);

        PropagateChangedFileSettings(temp, originalFileProvider, originalExceptionHandler);

        if (matchedIndices is not null)
        {
            for (var i = matchedIndices.Count - 1; i >= 0; i--)
            {
                builder.Sources.RemoveAt(matchedIndices[i]);
            }
        }

        foreach (var source in temp.Sources)
        {
            builder.Sources.Insert(insertIndex++, source);
        }

        return builder;
    }

    private static void PropagateChangedFileSettings(
        IConfigurationBuilder temp,
        object? originalFileProvider,
        object? originalExceptionHandler)
    {
        var customFileProvider = temp.Properties.TryGetValue(FileProviderKey, out var tempFileProvider)
            && !ReferenceEquals(tempFileProvider, originalFileProvider)
            ? tempFileProvider as IFileProvider
            : null;

        var customExceptionHandler = temp.Properties.TryGetValue(FileLoadExceptionHandlerKey, out var tempExceptionHandler)
            && !ReferenceEquals(tempExceptionHandler, originalExceptionHandler)
            ? tempExceptionHandler as Action<FileLoadExceptionContext>
            : null;

        if (customFileProvider is null && customExceptionHandler is null)
            return;

        foreach (var source in temp.Sources)
        {
            if (source is not FileConfigurationSource fileSource)
                continue;

            if (customFileProvider is not null)
                fileSource.FileProvider ??= customFileProvider;

            if (customExceptionHandler is not null)
                fileSource.OnLoadException ??= customExceptionHandler;
        }
    }

    private static bool IsDefaultAppSettings(string path)
    {
        if (path.IndexOfAny(PathSeparators) >= 0)
            return false;

        if (path.Equals(AppSettingsFileName, StringComparison.OrdinalIgnoreCase))
            return true;

        return path.Length > AppSettingsPrefix.Length + JsonExtension.Length
            && path.StartsWith(AppSettingsPrefix, StringComparison.OrdinalIgnoreCase)
            && path.EndsWith(JsonExtension, StringComparison.OrdinalIgnoreCase);
    }

    private static bool IsDefaultAppSettings(string path, string environmentName)
    {
        if (path.IndexOfAny(PathSeparators) >= 0)
            return false;

        if (path.Equals(AppSettingsFileName, StringComparison.OrdinalIgnoreCase))
            return true;

        return path.Length == AppSettingsPrefix.Length + environmentName.Length + JsonExtension.Length
            && path.StartsWith(AppSettingsPrefix, StringComparison.OrdinalIgnoreCase)
            && path.EndsWith(JsonExtension, StringComparison.OrdinalIgnoreCase)
            && string.Compare(path, AppSettingsPrefix.Length, environmentName, 0, environmentName.Length, StringComparison.OrdinalIgnoreCase) == 0;
    }
}
