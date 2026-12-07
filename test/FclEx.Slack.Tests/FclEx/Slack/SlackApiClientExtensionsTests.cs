using Moq;
using SlackNet;
using SlackNet.Blocks;

namespace FclEx.Slack;

public class SlackApiClientExtensionsTests
{
    [Fact]
    public async Task PostToWebhook_SendsMessageAndPropagatesCancellationToken_Test()
    {
        using var cts = new CancellationTokenSource();
        Message? captured = null;

        var mock = new Mock<ISlackApiClient>(MockBehavior.Strict);
        mock.Setup(x => x.PostToWebhook("https://hooks.slack.test/123", It.IsAny<Message>(), cts.Token))
            .Callback<string, Message, CancellationToken>((_, m, _) => captured = m)
            .Returns(Task.CompletedTask);

        var table = new TableData("Title", null, ["A"], [["1"]]);
        await mock.Object.PostToWebhook("https://hooks.slack.test/123", table, cts.Token);

        Assert.NotNull(captured);
        Assert.Equal(2, captured.Blocks.Count);
    }

    [Fact]
    public async Task PostToWebhookChunked_SendsAllPreSplitMessagesInOrder_Test()
    {
        var posted = new List<Message>();
        var mock = new Mock<ISlackApiClient>(MockBehavior.Strict);
        mock.Setup(x => x.PostToWebhook("https://hooks.slack.test/123", It.IsAny<Message>(), It.IsAny<CancellationToken>()))
            .Callback<string, Message, CancellationToken>((_, m, _) => posted.Add(m))
            .Returns(Task.CompletedTask);

        var rows = Enumerable.Range(1, 50)
            .Select(i => new string?[] { i.ToString(), new string('b', 36) })
            .ToArray();
        var table = new TableData("Title", "Webhook", ["No.", "Payload"], rows);

        await mock.Object.PostToWebhookChunked("https://hooks.slack.test/123", table, TestContext.Current.CancellationToken);

        Assert.Equal(2, posted.Count);
        Assert.Contains("Webhook (Part 1)", Assert.IsType<SectionBlock>(posted[0].Blocks[1]).Text.Text);
        Assert.Contains("Webhook (Part 2)", Assert.IsType<SectionBlock>(posted[1].Blocks[1]).Text.Text);
    }

    [Fact]
    public async Task PostToWebhookChunked_HonorsCancellationBetweenChunks_Test()
    {
        using var cts = new CancellationTokenSource();
        var mock = new Mock<ISlackApiClient>(MockBehavior.Strict);
        mock.Setup(x => x.PostToWebhook("https://hooks.slack.test/123", It.IsAny<Message>(), cts.Token))
            .Returns(() =>
            {
                cts.Cancel();
                return Task.CompletedTask;
            });

        var rows = Enumerable.Range(1, 50)
            .Select(i => new string?[] { i.ToString(), new string('b', 36) })
            .ToArray();
        var table = new TableData("Title", null, ["No.", "Payload"], rows);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            mock.Object.PostToWebhookChunked("https://hooks.slack.test/123", table, cts.Token));
    }

    [Fact]
    public async Task InvalidArguments_Throw_Test()
    {
        ISlackApiClient nullClient = null!;
        var table = new TableData("T", null, ["A"], [["1"]]);
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullClient.PostToWebhook("https://hooks.slack.test/1", table));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullClient.PostToWebhookChunked("https://hooks.slack.test/1", table));

        var client = new Mock<ISlackApiClient>().Object;
        await Assert.ThrowsAsync<ArgumentException>(() => client.PostToWebhook("", table));
        await Assert.ThrowsAsync<ArgumentException>(() => client.PostToWebhookChunked("", table));
    }
}
