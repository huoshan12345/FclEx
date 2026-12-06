using System.Text;

namespace FclEx.Slack;

/// <summary>
/// Formatting extension methods for building Slack mrkdwn text with <see cref="SlackStringBuilder"/>.
/// Formatting methods append raw text without automatic mrkdwn escaping; use <see cref="AppendEscaped"/> when escaping untrusted text.
/// </summary>
public static class SlackStringBuilderExtensions
{
    /// <summary>
    /// Appends <paramref name="value"/> followed by a Unix newline (<c>\n</c>).
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="value">The character to append before the newline.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendLine(this SlackStringBuilder builder, char value)
    {
        Check.NotNull(builder);
        return builder.Append(value).Append('\n');
    }

    /// <summary>
    /// Appends <paramref name="value"/> (if non-null) followed by a Unix newline (<c>\n</c>).
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="value">The optional string to append before the newline.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendLine(this SlackStringBuilder builder, string? value = null)
    {
        Check.NotNull(builder);
        return builder.Append(value).Append('\n');
    }

    /// <summary>
    /// Appends a Slack localized date token (<c>&lt;!date^timestamp^format[^link]|fallback&gt;</c>).
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="dateTime">The timestamp to format using its Unix time in whole seconds.</param>
    /// <param name="format">The Slack date token string, such as <c>{date_num} {time}</c>.</param>
    /// <param name="fallbackText">Fallback text displayed by clients that cannot render date tokens. When <see langword="null"/> or empty, defaults to <c>yyyy-MM-dd HH:mm:ss zzz</c> using <see cref="CultureInfo.InvariantCulture"/>.</param>
    /// <param name="link">Optional URL to make the formatted date clickable.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="format"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="format"/> is empty.</exception>
    public static SlackStringBuilder Append(
        this SlackStringBuilder builder,
        DateTimeOffset dateTime,
        string format = "{date_num} {time}",
        string? fallbackText = null,
        string? link = null)
    {
        Check.NotNull(builder);
        Check.NotEmpty(format);

        var sb = builder.Builder;
        sb.Append("<!date^");
        sb.Append(dateTime.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture));
        sb.Append('^');
        sb.Append(format);
        if (link is { Length: > 0 })
        {
            sb.Append('^');
            sb.Append(link);
        }
        sb.Append('|');
        sb.Append(fallbackText is { Length: > 0 }
            ? fallbackText
            : dateTime.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture));
        sb.Append('>');
        return builder;
    }

    /// <summary>
    /// Appends <paramref name="text"/> after escaping the Slack mrkdwn control characters <c>&amp;</c>, <c>&lt;</c>, and <c>&gt;</c>.
    /// Does nothing when <paramref name="text"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="text">The text to escape and append.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendEscaped(this SlackStringBuilder builder, string? text)
    {
        Check.NotNull(builder);
        if (text is not { Length: > 0 })
            return builder;

        var sb = builder.Builder;
        var segmentStart = 0;
        for (var i = 0; i < text.Length; i++)
        {
            var replacement = text[i] switch
            {
                '&' => "&amp;",
                '<' => "&lt;",
                '>' => "&gt;",
                _ => null,
            };

            if (replacement is null)
                continue;

            if (i > segmentStart)
                sb.Append(text, segmentStart, i - segmentStart);

            sb.Append(replacement);
            segmentStart = i + 1;
        }

        if (segmentStart < text.Length)
            sb.Append(text, segmentStart, text.Length - segmentStart);

        return builder;
    }

    /// <summary>
    /// Appends content written by <paramref name="action"/> wrapped in backticks (<c>`...`</c>).
    /// If <paramref name="action"/> writes nothing, no markers are appended.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="action">Callback that writes the inline code content.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendInlineCode(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
        => builder.AppendWrapped("`", action);

    /// <summary>
    /// Appends <paramref name="text"/> wrapped in backticks (<c>`...`</c>).
    /// Does nothing when <paramref name="text"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="text">The inline code text to append.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendInlineCode(this SlackStringBuilder builder, string? text)
        => builder.AppendWrapped("`", text);

    /// <summary>
    /// Appends content written by <paramref name="action"/> wrapped in asterisks (<c>*...*</c>) for bold formatting.
    /// If <paramref name="action"/> writes nothing, no markers are appended.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="action">Callback that writes the bold content.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendBold(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
        => builder.AppendWrapped("*", action);

    /// <summary>
    /// Appends <paramref name="text"/> wrapped in asterisks (<c>*...*</c>) for bold formatting.
    /// Does nothing when <paramref name="text"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="text">The bold text to append.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendBold(this SlackStringBuilder builder, string? text)
        => builder.AppendWrapped("*", text);

    /// <summary>
    /// Appends content written by <paramref name="action"/> wrapped in tildes (<c>~...~</c>) for strikethrough formatting.
    /// If <paramref name="action"/> writes nothing, no markers are appended.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="action">Callback that writes the strikethrough content.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendStrike(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
        => builder.AppendWrapped("~", action);

    /// <summary>
    /// Appends <paramref name="text"/> wrapped in tildes (<c>~...~</c>) for strikethrough formatting.
    /// Does nothing when <paramref name="text"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="text">The strikethrough text to append.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendStrike(this SlackStringBuilder builder, string? text)
        => builder.AppendWrapped("~", text);

    /// <summary>
    /// Appends content written by <paramref name="action"/> wrapped in underscores (<c>_..._</c>) for italic formatting.
    /// If <paramref name="action"/> writes nothing, no markers are appended.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="action">Callback that writes the italic content.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendItalic(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
        => builder.AppendWrapped("_", action);

    /// <summary>
    /// Appends <paramref name="text"/> wrapped in underscores (<c>_..._</c>) for italic formatting.
    /// Does nothing when <paramref name="text"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="text">The italic text to append.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendItalic(this SlackStringBuilder builder, string? text)
        => builder.AppendWrapped("_", text);

    /// <summary>
    /// Appends content written by <paramref name="action"/> wrapped in triple backticks (<c>```...```</c>) as a multi-line code block.
    /// If <paramref name="action"/> writes nothing, no markers are appended.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="action">Callback that writes the code block content.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendCodeBlock(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
        => builder.AppendWrapped("```", action);

    /// <summary>
    /// Appends <paramref name="text"/> wrapped in triple backticks (<c>```...```</c>) as a multi-line code block.
    /// Does nothing when <paramref name="text"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="text">The code block text to append.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendCodeBlock(this SlackStringBuilder builder, string? text)
        => builder.AppendWrapped("```", text);

    /// <summary>
    /// Appends a Slack emoji shortcode in <c>:name:</c> format.
    /// Accepts either a bare emoji name (such as <c>smile</c>) or a colon-wrapped shortcode (such as <c>:smile:</c>).
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="name">The emoji name or colon-wrapped shortcode.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="name"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> is empty, has an unmatched colon, or contains only colons and whitespace.</exception>
    public static SlackStringBuilder AppendEmoji(this SlackStringBuilder builder, string name)
    {
        Check.NotNull(builder);
        Check.NotEmpty(name);

        var startsWithColon = name[0] == ':';
        var endsWithColon = name[name.Length - 1] == ':';
        if (startsWithColon != endsWithColon || (startsWithColon && name.Length == 1))
            throw new ArgumentException("Emoji name must either omit colons or be wrapped in a matching pair of colons.", nameof(name));

        var contentStart = startsWithColon ? 1 : 0;
        var contentEnd = endsWithColon ? name.Length - 1 : name.Length;
        var hasContent = false;
        for (var i = contentStart; i < contentEnd; i++)
        {
            var ch = name[i];
            if (ch != ':' && !char.IsWhiteSpace(ch))
            {
                hasContent = true;
                break;
            }
        }

        if (!hasContent)
            throw new ArgumentException("Emoji name cannot be empty or contain only colons and whitespace.", nameof(name));

        var sb = builder.Builder;
        if (startsWithColon)
        {
            sb.Append(name);
        }
        else
        {
            sb.Append(':').Append(name).Append(':');
        }

        return builder;
    }

    /// <summary>
    /// Appends a Slack mrkdwn link (<c>&lt;link&gt;</c> or <c>&lt;link|text&gt;</c>).
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="link">The link target URL.</param>
    /// <param name="text">Optional display label for the link. Omitted when <see langword="null"/> or empty.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="link"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="link"/> is empty.</exception>
    public static SlackStringBuilder AppendLink(this SlackStringBuilder builder, string link, string? text = null)
    {
        Check.NotNull(builder);
        Check.NotEmpty(link);

        var sb = builder.Builder;
        sb.Append('<');
        sb.Append(link);
        if (text is { Length: > 0 })
        {
            sb.Append('|');
            sb.Append(text);
        }
        sb.Append('>');
        return builder;
    }

    /// <summary>
    /// Appends a Slack mrkdwn link whose URL and optional label are written via callbacks.
    /// If <paramref name="text"/> is provided but writes nothing, the separator pipe is omitted.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="link">Callback that writes the link target URL.</param>
    /// <param name="text">Optional callback that writes the display label.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="link"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendLink(this SlackStringBuilder builder, Action<SlackStringBuilder> link, Action<SlackStringBuilder>? text = null)
    {
        Check.NotNull(builder);
        Check.NotNull(link);

        var sb = builder.Builder;
        sb.Append('<');
        link(builder);
        if (text is not null)
        {
            var pipeIndex = sb.Length;
            sb.Append('|');
            var textStart = sb.Length;
            text(builder);
            if (sb.Length == textStart)
                sb.Length = pipeIndex;
        }
        sb.Append('>');
        return builder;
    }

    /// <summary>
    /// Appends a Slack user mention (<c>&lt;@userId&gt;</c>).
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="userId">The Slack user ID (for example, <c>U123456</c>).</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="userId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="userId"/> is empty.</exception>
    public static SlackStringBuilder AppendUser(this SlackStringBuilder builder, string userId)
    {
        Check.NotNull(builder);
        Check.NotEmpty(userId);

        builder.Builder.Append("<@").Append(userId).Append('>');
        return builder;
    }

    /// <summary>
    /// Appends a Slack user group mention (<c>&lt;!subteam^groupId&gt;</c>).
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="groupId">The Slack user group ID (for example, <c>S123456</c>).</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="groupId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="groupId"/> is empty.</exception>
    public static SlackStringBuilder AppendUserGroup(this SlackStringBuilder builder, string groupId)
    {
        Check.NotNull(builder);
        Check.NotEmpty(groupId);

        builder.Builder.Append("<!subteam^").Append(groupId).Append('>');
        return builder;
    }

    /// <summary>
    /// Appends <paramref name="text"/> as a Slack mrkdwn blockquote, prefixing each line with <c>&gt; </c> and terminating every line with <c>\n</c>.
    /// Preserves leading indentation and internal blank lines. Does nothing when <paramref name="text"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="text">The single-line or multi-line text to quote.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendBlockQuoted(this SlackStringBuilder builder, string? text)
    {
        Check.NotNull(builder);
        if (text is not { Length: > 0 })
            return builder;

        AppendBlockQuotedLines(builder.Builder, text);
        return builder;
    }

    /// <summary>
    /// Appends content written by <paramref name="action"/> as a Slack mrkdwn blockquote, prefixing each line with <c>&gt; </c> and terminating every line with <c>\n</c>.
    /// If <paramref name="action"/> writes nothing, nothing is appended.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="action">Callback that writes the text to quote.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendBlockQuoted(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
    {
        Check.NotNull(builder);
        Check.NotNull(action);

        using var inner = new SlackStringBuilder();
        action(inner);
        if (inner.Builder.Length == 0)
            return builder;

        AppendBlockQuotedLines(builder.Builder, inner.ToString());
        return builder;
    }

    /// <summary>
    /// Appends a bullet list item (<c>• ...</c>) written by <paramref name="action"/> followed by <c>\n</c>.
    /// If <paramref name="action"/> writes nothing, nothing is appended.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="action">Callback that writes the list item content.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> or <paramref name="action"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendListItem(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
    {
        Check.NotNull(builder);
        Check.NotNull(action);

        var sb = builder.Builder;
        var startLength = sb.Length;
        sb.Append("• ");
        var contentStart = sb.Length;
        action(builder);
        if (sb.Length == contentStart)
        {
            sb.Length = startLength;
            return builder;
        }

        sb.Append('\n');
        return builder;
    }

    /// <summary>
    /// Appends <paramref name="text"/> as a bullet list item (<c>• ...</c>) followed by <c>\n</c>.
    /// Does nothing when <paramref name="text"/> is <see langword="null"/> or empty.
    /// </summary>
    /// <param name="builder">The target builder.</param>
    /// <param name="text">The list item text to append.</param>
    /// <returns>The same <see cref="SlackStringBuilder"/> instance for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="builder"/> is <see langword="null"/>.</exception>
    public static SlackStringBuilder AppendListItem(this SlackStringBuilder builder, string? text)
    {
        Check.NotNull(builder);
        if (text is not { Length: > 0 })
            return builder;

        builder.Builder.Append("• ").Append(text).Append('\n');
        return builder;
    }

    private static SlackStringBuilder AppendWrapped(this SlackStringBuilder builder, string marker, string? text)
    {
        Check.NotNull(builder);
        if (text is not { Length: > 0 })
            return builder;

        builder.Builder.Append(marker).Append(text).Append(marker);
        return builder;
    }

    private static SlackStringBuilder AppendWrapped(this SlackStringBuilder builder, string marker, Action<SlackStringBuilder> action)
    {
        Check.NotNull(builder);
        Check.NotNull(action);

        var sb = builder.Builder;
        var startLength = sb.Length;
        sb.Append(marker);
        var contentStart = sb.Length;
        action(builder);
        if (sb.Length == contentStart)
        {
            sb.Length = startLength;
            return builder;
        }

        sb.Append(marker);
        return builder;
    }

    private static void AppendBlockQuotedLines(StringBuilder sb, string text)
    {
        var index = 0;
        var length = text.Length;
        while (index < length)
        {
            var lineStart = index;
            while (index < length && text[index] is not '\r' and not '\n')
                index++;

            sb.Append("> ");
            if (index > lineStart)
                sb.Append(text, lineStart, index - lineStart);
            sb.Append('\n');

            if (index < length)
            {
                if (text[index] == '\r' && index + 1 < length && text[index + 1] == '\n')
                    index += 2;
                else
                    index++;
            }
        }
    }
}
