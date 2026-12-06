using Moq;
using SlackNet.Blocks;

namespace FclEx.Slack;

public class ChatApiExtensionsTests
{
    [Fact]
    public async Task PostMessage_SetsChannelAndPropagatesCancellationToken_Test()
    {
        using var cts = new CancellationTokenSource();
        Message? captured = null;

        var mock = new Mock<IChatApi>(MockBehavior.Strict);
        mock.Setup(x => x.PostMessage(It.IsAny<Message>(), cts.Token))
            .Callback<Message, CancellationToken>((m, _) => captured = m)
            .ReturnsAsync(new PostMessageResponse { Channel = "C1", Ts = "1.0" });

        var table = new TableData("Title", null, ["A"], [["1"]]);
        var res = await mock.Object.PostMessage("C1", table, cts.Token);

        Assert.Equal("1.0", res.Ts);
        Assert.NotNull(captured);
        Assert.Equal("C1", captured.Channel);
        Assert.Equal(2, captured.Blocks.Count);
    }

    [Fact]
    public async Task PostChunked_PostsAllPreSplitMessagesInOrder_Test()
    {
        var posted = new List<Message>();
        var mock = new Mock<IChatApi>(MockBehavior.Strict);
        mock.Setup(x => x.PostMessage(It.IsAny<Message>(), It.IsAny<CancellationToken>()))
            .Callback<Message, CancellationToken>((m, _) => posted.Add(m))
            .ReturnsAsync(() => new PostMessageResponse { Channel = "C1", Ts = $"ts-{posted.Count}" });

        var rows = Enumerable.Range(1, 50)
            .Select(i => new string?[] { i.ToString(), new string('a', 36) })
            .ToArray();
        var table = new TableData("Title", "Data", ["No.", "Payload"], rows);

        var responses = await mock.Object.PostChunked("C1", table, TestContext.Current.CancellationToken);

        Assert.Equal(2, responses.Count);
        Assert.Equal(2, posted.Count);
        Assert.All(posted, m => Assert.Equal("C1", m.Channel));
        Assert.Contains("Data (Part 1)", Assert.IsType<SectionBlock>(posted[0].Blocks[1]).Text.Text);
        Assert.Contains("Data (Part 2)", Assert.IsType<SectionBlock>(posted[1].Blocks[1]).Text.Text);
    }

    [Fact]
    public async Task PostChunked_HonorsCancellationBetweenChunks_Test()
    {
        using var cts = new CancellationTokenSource();
        var mock = new Mock<IChatApi>(MockBehavior.Strict);
        mock.Setup(x => x.PostMessage(It.IsAny<Message>(), cts.Token))
            .ReturnsAsync(() =>
            {
                cts.Cancel();
                return new PostMessageResponse { Channel = "C1", Ts = "1.0" };
            });

        var rows = Enumerable.Range(1, 50)
            .Select(i => new string?[] { i.ToString(), new string('a', 36) })
            .ToArray();
        var table = new TableData("Title", null, ["No.", "Payload"], rows);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => mock.Object.PostChunked("C1", table, cts.Token));
    }

    [Fact]
    public async Task InvalidArguments_Throw_Test()
    {
        IChatApi nullApi = null!;
        var table = new TableData("T", null, ["A"], [["1"]]);
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullApi.PostMessage("C1", table));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullApi.PostChunked("C1", table));

        var api = new Mock<IChatApi>().Object;
        await Assert.ThrowsAsync<ArgumentException>(() => api.PostMessage("", table));
        await Assert.ThrowsAsync<ArgumentException>(() => api.PostChunked("", table));
    }
}
