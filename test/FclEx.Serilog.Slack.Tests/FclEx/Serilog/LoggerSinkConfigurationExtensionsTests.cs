using Moq;
using Serilog;
using Serilog.Configuration;
using Serilog.Events;
using SlackNet;
using SlackNet.Blocks;
using SlackNet.WebApi;

namespace FclEx.Serilog;

public class LoggerSinkConfigurationExtensionsTests
{
    [Fact]
    public void Slack_WithClient_EmitsLogsThroughSerilogPipeline()
    {
        var messages = new List<Message>();
        var chat = new Mock<IChatApi>(MockBehavior.Strict);
        chat.Setup(c => c.PostMessage(It.IsAny<Message>(), It.IsAny<CancellationToken>()))
            .Callback<Message, CancellationToken>((m, _) =>
            {
                lock (messages)
                    messages.Add(m);
            })
            .ReturnsAsync(new PostMessageResponse());

        var client = new Mock<ISlackApiClient>(MockBehavior.Strict);
        client.SetupGet(c => c.Chat).Returns(chat.Object);

        using (var logger = new LoggerConfiguration()
            .WriteTo.Slack(
                client.Object,
                "C_PIPELINE",
                restrictedToMinimumLevel: LogEventLevel.Warning,
                batchSizeLimit: 5,
                period: TimeSpan.FromMilliseconds(50),
                options: new SlackSinkOptions { DeduplicationWindow = TimeSpan.Zero })
            .CreateLogger())
        {
            logger.Information("filtered out");
            logger.Warning("delivered {Id}", 42);
        }

        var sent = Assert.Single(messages);
        Assert.Equal("C_PIPELINE", sent.Channel);
        Assert.Equal("delivered 42", sent.Text);
        var block = Assert.IsType<RichTextBlock>(Assert.Single(sent.Blocks));
        var pre = Assert.IsType<RichTextPreformatted>(Assert.Single(block.Elements));
        var text = Assert.IsType<RichTextText>(Assert.Single(pre.Elements)).Text;
        Assert.Contains("@l: Warning\n", text);
        Assert.Contains("@m: delivered 42\n", text);
    }

    [Fact]
    public void Slack_WithToken_CreatesLoggerAndDisposesCleanly()
    {
        using var logger = new LoggerConfiguration()
            .WriteTo.Slack("xoxb-test-token", "C_TOKEN", period: TimeSpan.FromMilliseconds(50))
            .CreateLogger();

        Assert.NotNull(logger);
    }

    [Fact]
    public void Slack_InvalidArguments_Throw()
    {
        LoggerSinkConfiguration nullConfig = null!;
        var client = Mock.Of<ISlackApiClient>();

        Assert.Throws<ArgumentNullException>("configuration", () => nullConfig.Slack("token", "C1"));
        Assert.Throws<ArgumentNullException>("configuration", () => nullConfig.Slack(client, "C1"));

        var cfg = new LoggerConfiguration();
        Assert.Throws<ArgumentNullException>("token", () => cfg.WriteTo.Slack((string)null!, "C1"));
        Assert.Throws<ArgumentException>(() => cfg.WriteTo.Slack("", "C1"));
        Assert.Throws<ArgumentNullException>("client", () => cfg.WriteTo.Slack((ISlackApiClient)null!, "C1"));
        Assert.Throws<ArgumentNullException>("channel", () => cfg.WriteTo.Slack("token", null!));
        Assert.Throws<ArgumentException>(() => cfg.WriteTo.Slack("token", ""));
        Assert.Throws<ArgumentException>(() => cfg.WriteTo.Slack(client, ""));

        Assert.Throws<ArgumentOutOfRangeException>("batchSizeLimit", () => cfg.WriteTo.Slack(client, "C1", batchSizeLimit: 0));
        Assert.Throws<ArgumentOutOfRangeException>("queueLimit", () => cfg.WriteTo.Slack(client, "C1", queueLimit: 0));
        Assert.Throws<ArgumentOutOfRangeException>("period", () => cfg.WriteTo.Slack(client, "C1", period: TimeSpan.Zero));
        Assert.Throws<ArgumentOutOfRangeException>("deduplicationWindow", () => cfg.WriteTo.Slack(client, "C1", options: new SlackSinkOptions { DeduplicationWindow = TimeSpan.FromMilliseconds(-1) }));
    }
}
