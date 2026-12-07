using SlackNet.WebApi;

namespace FclEx.Slack;

/// <summary>
/// Formatting helpers that render <see cref="TableData"/> into one or more Slack <see cref="Message"/> instances.
/// </summary>
public static class TableDataExtensions
{
    /// <summary>
    /// Maximum character length allowed by Slack Block Kit for a single <c>section</c> block text field.
    /// </summary>
    public const int MaxSectionTextLength = 3000;

    /// <summary>
    /// Renders <paramref name="tableData"/> as a single Slack <see cref="Message"/> containing an optional title section and a fenced ASCII table code block.
    /// Also populates <see cref="Message.Text"/> for client notification fallback.
    /// </summary>
    /// <param name="tableData">The table data to render. <see cref="TableData.Columns"/> and <see cref="TableData.Rows"/> are each enumerated at most once.</param>
    /// <returns>A formatted Slack <see cref="Message"/>.</returns>
    /// <exception cref="ArgumentNullException"><see cref="TableData.Columns"/> or <see cref="TableData.Rows"/> is <see langword="null"/>.</exception>
    public static Message ToSlackMessage(this TableData tableData)
    {
        Check.NotNull(tableData.Columns);
        Check.NotNull(tableData.Rows);

        var columns = tableData.Columns as IReadOnlyList<string> ?? tableData.Columns.ToArray();
        var rows = tableData.Rows as IReadOnlyList<string?[]> ?? tableData.Rows.ToArray();
        var codeBlock = RenderTableCodeBlock(tableData.TableTitle, columns, rows, 0, rows.Count, tableData.RenderColumns);
        return CreateMessage(tableData.Title, tableData.TableTitle, codeBlock);
    }

    /// <summary>
    /// Splits <paramref name="tableData"/> into one or more Slack <see cref="Message"/> chunks whose rendered table code blocks fit within <paramref name="maxSectionLength"/> characters.
    /// If the full table already fits or contains no rows, returns a single message without a <c>(Part N)</c> suffix. Otherwise appends <c>(Part 1)</c>, <c>(Part 2)</c>, etc. to each chunk's table title and packs as many rows per chunk as fit (at least one row per chunk).
    /// </summary>
    /// <param name="tableData">The table data to render and split. <see cref="TableData.Columns"/> and <see cref="TableData.Rows"/> are each materialized once.</param>
    /// <param name="maxSectionLength">Maximum character length per rendered table section block. Defaults to <see cref="MaxSectionTextLength"/>.</param>
    /// <returns>An ordered list of Slack messages covering all rows of <paramref name="tableData"/>.</returns>
    /// <exception cref="ArgumentNullException"><see cref="TableData.Columns"/> or <see cref="TableData.Rows"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="maxSectionLength"/> is less than or equal to zero.</exception>
    public static List<Message> ToSlackMessages(this TableData tableData, int maxSectionLength = MaxSectionTextLength)
    {
        Check.NotNull(tableData.Columns);
        Check.NotNull(tableData.Rows);
        if (maxSectionLength <= 0)
            throw new ArgumentOutOfRangeException(nameof(maxSectionLength), maxSectionLength, "Max section length must be greater than zero.");

        var columns = tableData.Columns as IReadOnlyList<string> ?? tableData.Columns.ToArray();
        var rows = tableData.Rows as IReadOnlyList<string?[]> ?? tableData.Rows.ToArray();

        var fullCodeBlock = RenderTableCodeBlock(tableData.TableTitle, columns, rows, 0, rows.Count, tableData.RenderColumns);
        if (rows.Count == 0 || fullCodeBlock.Length <= maxSectionLength)
            return [CreateMessage(tableData.Title, tableData.TableTitle, fullCodeBlock)];

        var messages = new List<Message>();
        var skip = 0;
        var partIndex = 0;

        while (skip < rows.Count)
        {
            var partTitle = FormatPartTitle(tableData.TableTitle, partIndex);
            var remaining = rows.Count - skip;
            var bestTake = 1;
            string? bestCodeBlock = null;

            var allRemainingBlock = RenderTableCodeBlock(partTitle, columns, rows, skip, remaining, tableData.RenderColumns);
            if (allRemainingBlock.Length <= maxSectionLength)
            {
                bestTake = remaining;
                bestCodeBlock = allRemainingBlock;
            }
            else
            {
                var low = 1;
                var high = remaining - 1;
                while (low <= high)
                {
                    var mid = low + ((high - low) / 2);
                    var candidate = RenderTableCodeBlock(partTitle, columns, rows, skip, mid, tableData.RenderColumns);
                    if (candidate.Length <= maxSectionLength)
                    {
                        bestTake = mid;
                        bestCodeBlock = candidate;
                        low = mid + 1;
                    }
                    else
                    {
                        high = mid - 1;
                    }
                }

                bestCodeBlock ??= RenderTableCodeBlock(partTitle, columns, rows, skip, 1, tableData.RenderColumns);
            }

            messages.Add(CreateMessage(tableData.Title, partTitle, bestCodeBlock));
            skip += bestTake;
            partIndex++;
        }

        return messages;
    }

    private static string RenderTableCodeBlock(
        string? tableTitle,
        IReadOnlyList<string> columns,
        IReadOnlyList<string?[]> rows,
        int skip,
        int take,
        bool renderColumns)
    {
        var table = new ConsoleTable(new ConsoleTableOptions
        {
            Columns = columns,
            RenderColumns = renderColumns,
            Title = tableTitle,
        });

        var end = skip + take;
        for (var i = skip; i < end; i++)
        {
            table.AddRow(rows[i]);
        }

        return SlackStringBuilder.Build(m => m.AppendCodeBlock(x => table.Render(x.Builder)));
    }

    private static Message CreateMessage(string? title, string? tableTitle, string codeBlockText)
    {
        var message = new Message();
        if (!title.IsNullOrWhiteSpace())
        {
            message.AddMarkdown(title);
            message.Text = title;
        }
        else if (!tableTitle.IsNullOrWhiteSpace())
        {
            message.Text = tableTitle;
        }
        else
        {
            message.Text = codeBlockText;
        }

        message.AddMarkdown(codeBlockText);
        return message;
    }

    private static string FormatPartTitle(string? tableTitle, int partIndex)
    {
        var suffix = $"(Part {partIndex + 1})";
        return tableTitle is { Length: > 0 }
            ? tableTitle + " " + suffix
            : suffix;
    }
}
