using SlackNet.Blocks;

namespace FclEx.Slack;

public class TableDataExtensionsTests
{
    private sealed class CountingEnumerable<T>(IReadOnlyList<T> items) : IEnumerable<T>
    {
        public int EnumerationCount { get; private set; }

        public IEnumerator<T> GetEnumerator()
        {
            EnumerationCount++;
            return items.GetEnumerator();
        }

        System.Collections.IEnumerator System.Collections.IEnumerable.GetEnumerator() => GetEnumerator();
    }

    [Fact]
    public void ToSlackMessage_WithTitle_SetsBlocksAndFallbackText_Test()
    {
        var table = new TableData("Report Title", "Summary", ["Id", "Name"], [["1", "Alice"]]);
        var message = table.ToSlackMessage();

        Assert.Equal("Report Title", message.Text);
        Assert.Equal(2, message.Blocks.Count);
        Assert.Equal("Report Title", Assert.IsType<SectionBlock>(message.Blocks[0]).Text.Text);

        var codeBlock = Assert.IsType<SectionBlock>(message.Blocks[1]).Text.Text;
        Assert.StartsWith("```", codeBlock);
        Assert.EndsWith("```", codeBlock);
        Assert.Contains("Summary", codeBlock);
        Assert.Contains("Alice", codeBlock);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToSlackMessage_EmptyOrWhitespaceTitle_OmitsEmptyTitleBlock_Test(string? title)
    {
        var table = new TableData(title!, "Table Title", ["Id"], [["1"]]);
        var message = table.ToSlackMessage();

        Assert.Equal("Table Title", message.Text);
        Assert.Single(message.Blocks);
        Assert.StartsWith("```", Assert.IsType<SectionBlock>(message.Blocks[0]).Text.Text);

        var noTitles = new TableData(title!, null, ["Id"], [["1"]]);
        var fallbackMessage = noTitles.ToSlackMessage();
        Assert.Single(fallbackMessage.Blocks);
        Assert.StartsWith("```", fallbackMessage.Text);
    }

    [Fact]
    public void ToSlackMessages_SingleChunkAndEmptyTable_DoNotAppendPartSuffix_Test()
    {
        var small = new TableData("Title", "Summary", ["Id"], [["1"], ["2"]]);
        var smallMessages = small.ToSlackMessages();
        Assert.Single(smallMessages);
        Assert.DoesNotContain("(Part 1)", Assert.IsType<SectionBlock>(smallMessages[0].Blocks[1]).Text.Text);

        var empty = new TableData("Title", "Summary", ["Id"], []);
        var emptyMessages = empty.ToSlackMessages();
        Assert.Single(emptyMessages);
        Assert.DoesNotContain("(Part 1)", Assert.IsType<SectionBlock>(emptyMessages[0].Blocks[1]).Text.Text);
    }

    [Fact]
    public void ToSlackMessages_SplitsLargeTableWithinLimit_AndEnumeratesRowsOnce_Test()
    {
        var rowData = Enumerable.Range(1, 50)
            .Select(i => new string?[] { i.ToString(), $"row-value-{i:D4}-{new string('x', 24)}" })
            .ToArray();
        var countingRows = new CountingEnumerable<string?[]>(rowData);
        var table = new TableData("Report", "Daily", ["No.", "Value"], countingRows);

        var messages = table.ToSlackMessages(maxSectionLength: 1000);

        Assert.Equal(1, countingRows.EnumerationCount);
        Assert.True(messages.Count > 1);

        for (var i = 0; i < messages.Count; i++)
        {
            var codeBlock = Assert.IsType<SectionBlock>(messages[i].Blocks[1]).Text.Text;
            Assert.True(codeBlock.Length <= 1000, $"Chunk {i + 1} exceeded max length: {codeBlock.Length}");
            Assert.Contains($"Daily (Part {i + 1})", codeBlock);
        }

        var combined = string.Concat(messages.Select(m => Assert.IsType<SectionBlock>(m.Blocks[1]).Text.Text));
        foreach (var row in rowData)
        {
            Assert.Contains(row[1]!, combined);
        }
    }

    [Fact]
    public void InvalidArguments_Throw_Test()
    {
        TableData defaultTable = default;
        Assert.Throws<ArgumentNullException>(() => defaultTable.ToSlackMessage());
        Assert.Throws<ArgumentNullException>(() => defaultTable.ToSlackMessages());

        var valid = new TableData("T", null, ["A"], [["1"]]);
        Assert.Throws<ArgumentOutOfRangeException>(() => valid.ToSlackMessages(0));
        Assert.Throws<ArgumentOutOfRangeException>(() => valid.ToSlackMessages(-10));
    }
}
