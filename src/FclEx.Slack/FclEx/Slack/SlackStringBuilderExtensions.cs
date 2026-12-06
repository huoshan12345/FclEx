using System.Text;

namespace FclEx.Slack;

public static class SlackStringBuilderExtensions
{
    public static SlackStringBuilder AppendLine(this SlackStringBuilder builder, char value)
    {
        Check.NotNull(builder);
        return builder.Append(value).Append('\n');
    }

    public static SlackStringBuilder AppendLine(this SlackStringBuilder builder, string? value = null)
    {
        Check.NotNull(builder);
        return builder.Append(value).Append('\n');
    }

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

    public static SlackStringBuilder AppendInlineCode(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
        => builder.AppendWrapped("`", action);

    public static SlackStringBuilder AppendInlineCode(this SlackStringBuilder builder, string? text)
        => builder.AppendWrapped("`", text);

    public static SlackStringBuilder AppendBold(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
        => builder.AppendWrapped("*", action);

    public static SlackStringBuilder AppendBold(this SlackStringBuilder builder, string? text)
        => builder.AppendWrapped("*", text);

    public static SlackStringBuilder AppendStrike(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
        => builder.AppendWrapped("~", action);

    public static SlackStringBuilder AppendStrike(this SlackStringBuilder builder, string? text)
        => builder.AppendWrapped("~", text);

    public static SlackStringBuilder AppendItalic(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
        => builder.AppendWrapped("_", action);

    public static SlackStringBuilder AppendItalic(this SlackStringBuilder builder, string? text)
        => builder.AppendWrapped("_", text);

    public static SlackStringBuilder AppendCodeBlock(this SlackStringBuilder builder, Action<SlackStringBuilder> action)
        => builder.AppendWrapped("```", action);

    public static SlackStringBuilder AppendCodeBlock(this SlackStringBuilder builder, string? text)
        => builder.AppendWrapped("```", text);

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

    public static SlackStringBuilder AppendUser(this SlackStringBuilder builder, string userId)
    {
        Check.NotNull(builder);
        Check.NotEmpty(userId);

        builder.Builder.Append("<@").Append(userId).Append('>');
        return builder;
    }

    public static SlackStringBuilder AppendUserGroup(this SlackStringBuilder builder, string groupId)
    {
        Check.NotNull(builder);
        Check.NotEmpty(groupId);

        builder.Builder.Append("<!subteam^").Append(groupId).Append('>');
        return builder;
    }

    public static SlackStringBuilder AppendBlockQuoted(this SlackStringBuilder builder, string? text)
    {
        Check.NotNull(builder);
        if (text is not { Length: > 0 })
            return builder;

        AppendBlockQuotedLines(builder.Builder, text);
        return builder;
    }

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
