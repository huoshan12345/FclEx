namespace FclEx.Configuration;

/// <summary>
/// Extension methods for <see cref="IConfigurationBuilder"/>.
/// </summary>
public static class ConfigurationBuilderExtensions
{
    /// <summary>
    /// Replaces configuration sources matching <paramref name="match"/> in place while preserving the relative order
    /// of surrounding configuration sources.
    /// </summary>
    /// <param name="builder">The configuration builder to modify.</param>
    /// <param name="match">A predicate that identifies the configuration sources to replace.</param>
    /// <param name="configure">
    /// A delegate that registers replacement sources on a temporary <see cref="IConfigurationBuilder"/>
    /// initialized with a shallow copy of <paramref name="builder"/>'s properties.
    /// </param>
    /// <param name="missingBehavior">
    /// Controls how the operation behaves when <paramref name="builder"/> contains no sources matching
    /// <paramref name="match"/>. Defaults to <see cref="MissingSourceBehavior.Prepend"/>.
    /// </param>
    /// <returns>The same <paramref name="builder"/> instance for chaining.</returns>
    /// <remarks>
    /// When multiple sources match <paramref name="match"/>, all matched sources are removed and the replacement
    /// sources are inserted starting at the index of the first matched source.
    /// <para>
    /// <paramref name="configure"/> runs before existing sources are removed, so an exception thrown by
    /// <paramref name="configure"/> leaves <paramref name="builder"/> unchanged. Property mutations performed on the
    /// temporary builder inside <paramref name="configure"/> are not copied back to <paramref name="builder"/>.
    /// </para>
    /// </remarks>
    /// <exception cref="ArgumentNullException">
    /// <paramref name="builder"/>, <paramref name="match"/>, or <paramref name="configure"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="missingBehavior"/> is not a valid <see cref="MissingSourceBehavior"/> value.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// No matching sources are found and <paramref name="missingBehavior"/> is <see cref="MissingSourceBehavior.Throw"/>.
    /// </exception>
    public static IConfigurationBuilder ReplaceSources(
        this IConfigurationBuilder builder,
        Predicate<IConfigurationSource> match,
        Action<IConfigurationBuilder> configure,
        MissingSourceBehavior missingBehavior = MissingSourceBehavior.Prepend)
    {
        Check.NotNull(builder);
        Check.NotNull(match);
        Check.NotNull(configure);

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
                    throw new InvalidOperationException("No matching configuration sources were found.");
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

        configure(temp);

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
}
