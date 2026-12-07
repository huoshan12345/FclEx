namespace FclEx.Serilog;

partial class JsonFormatter
{
    /// <summary>The pattern used to remove the first parenthesized parameter list from a stack trace line.</summary>
    protected static readonly Regex ParametersPattern = new(@"\([^(]*\)(?=\s|$|\+)", RegexOptions.Compiled);

    /// <summary>Formats <paramref name="exception"/> as a flat list of exception descriptions and stack-frame lines using the same rules as <see cref="JsonFormatter"/>.</summary>
    /// <param name="exception">The root exception whose breadth-first tree is formatted.</param>
    /// <param name="logEventMessage">Optional rendered log message used to omit duplicate exception messages when <see cref="ExceptionFormatOptions.OmitMessageIfExists"/> is enabled.</param>
    /// <param name="options">Optional exception formatting options. Defaults to <see cref="ExceptionFormatOptions.Default"/> when <see langword="null"/>.</param>
    /// <returns>The formatted exception headers and stack-frame lines in tree order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="exception"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><see cref="ExceptionFormatOptions.IndexPolicy"/> is not a defined <see cref="ExceptionIndexPolicy"/> value.</exception>
    public static List<string> FormatExceptionLines(Exception exception, string? logEventMessage = null, ExceptionFormatOptions? options = null)
    {
        Check.NotNull(exception);
        options ??= ExceptionFormatOptions.Default;

        var (infos, multiBranched) = exception.BuildTree();
        var writeIndexes = ResolveWriteIndexes(options.IndexPolicy, infos.Count, multiBranched);
        var result = new List<string>();

        foreach (var info in infos)
        {
            var (_, _, lines, _, _) = info;
            result.Add(FormatExceptionHeader(logEventMessage, info, options, writeIndexes));
            foreach (var line in lines)
            {
                result.Add(FormatStackFrameLine(line, options));
            }
        }

        return result;
    }

    /// <summary>Writes one exception description followed by its stack-frame strings as comma-separated JSON array elements.</summary>
    /// <param name="logEventMessage">The rendered message checked for duplicate exception text before truncation.</param>
    /// <param name="info">The exception type, message, frames, and retained tree indexes.</param>
    /// <param name="output">Receives quoted elements without surrounding array brackets.</param>
    /// <param name="writeIndexes">Whether the description begins with its index and optional parent index.</param>
    protected virtual void WriteExceptionInfo(string logEventMessage, ExceptionInfo info, TextWriter output, bool writeIndexes)
    {
        var (_, _, lines, _, _) = info;
        var header = FormatExceptionHeader(logEventMessage, info, ExceptionOptions, writeIndexes);

        output.Write('"');
        WriteJsonString(header, output);
        output.Write('"');

        foreach (var line in lines)
        {
            output.Write(",");
            JsonValueFormatter.WriteQuotedJsonString(FormatStackFrameLine(line, ExceptionOptions), output);
        }
    }

    /// <summary>Writes a comma-prefixed exception member containing flattened exception descriptions and stack-frame strings.</summary>
    /// <param name="logEventMessage">The rendered message used to omit duplicate exception messages.</param>
    /// <param name="ex">The root exception whose breadth-first tree is formatted.</param>
    /// <param name="output">Receives the complete exception array member.</param>
    /// <remarks>IndexPolicy applies to the retained exception tree after redundant aggregate wrappers are omitted.</remarks>
    protected virtual void WriteFormattedException(string logEventMessage, Exception ex, TextWriter output)
    {
        output.Write(',');
        JsonValueFormatter.WriteQuotedJsonString(Options.ExceptionName, output);
        output.Write(":[");

        var (infos, multiBranched) = ex.BuildTree();
        var writeIndexes = ResolveWriteIndexes(ExceptionOptions.IndexPolicy, infos.Count, multiBranched);

        foreach (var (_, info, isFirst, _) in infos.IndexEx())
        {
            if (isFirst == false)
                output.Write(",");

            WriteExceptionInfo(logEventMessage, info, output, writeIndexes);
        }
        output.Write(']');
    }

    private static bool ResolveWriteIndexes(ExceptionIndexPolicy indexPolicy, int infoCount, bool multiBranched)
    {
        return indexPolicy switch
        {
            ExceptionIndexPolicy.None => false,
            ExceptionIndexPolicy.Always => true,
            ExceptionIndexPolicy.WhenMultiple => infoCount > 1,
            ExceptionIndexPolicy.WhenBranched => multiBranched,
            _ => throw new ArgumentOutOfRangeException(nameof(ExceptionFormatOptions.IndexPolicy), indexPolicy, "Unknown exception index policy."),
        };
    }

    private static string FormatExceptionHeader(string? logEventMessage, ExceptionInfo info, ExceptionFormatOptions options, bool writeIndexes)
    {
        var (type, message, _, index, parentIndex) = info;
        var name = options.UseSimpleTypeName
            ? type.SimpleName()
            : type.FullName ?? type.Name;

        var includeMessage = options.OmitMessageIfExists == false
            || logEventMessage is null
            || logEventMessage.Contains(message) == false;

        using var pooled = StringBuilder.GetCached();
        var sb = pooled.Value;
        if (writeIndexes)
        {
            sb.Append('[').Append(index);
            if (parentIndex >= 0)
                sb.Append("->").Append(parentIndex);
            sb.Append(']');
        }

        sb.Append(name);
        if (includeMessage)
        {
            var msg = options.MaxMessageLength is { } maxMsg
                ? message.Truncate(maxMsg)
                : message;
            sb.Append(": ").Append(msg);
        }

        return sb.ToString();
    }

    private static string FormatStackFrameLine(string line, ExceptionFormatOptions options)
    {
        return options.OmitParametersInStackTrace
            ? ParametersPattern.Replace(line, "", 1)
            : line;
    }
}
