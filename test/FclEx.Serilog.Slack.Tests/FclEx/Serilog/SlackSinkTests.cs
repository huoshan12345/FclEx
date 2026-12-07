using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace FclEx.Serilog;

public class SlackSinkTests : SlackTests
{
    private static readonly Logger DefaultLogger = new LoggerConfiguration().CreateLogger();

    [MessageTemplateFormatMethod("messageTemplate")]
    private static LogEvent CreateLogEvent(LogEventLevel level, Exception? ex, string messageTemplate, params object?[] propertyValues)
    {
        Assert.True(DefaultLogger.BindMessageTemplate(messageTemplate, propertyValues, out var template, out var properties));
        properties = properties.Append(new(Constants.SourceContext, new ScalarValue(nameof(SlackSinkTests))));
        var date = DateTime.UtcNow.Date;
        var time = Random.Shared.NextDateTime(date, date.AddDays(1));
        return new LogEvent(time, level, ex, template, properties);
    }

    [Fact(Explicit = true)]
    public async Task EmitBatchAsync_Test()
    {
        var start = DateTimeOffset.Now;
        var channel = SlackChannels.MonitoringLogTest;

        var writer = new StringWriter();
        using var x = writer.SetSelfLog();

        using var sink = new SlackSink(SlackTestsFixture.SlackConfig.BotToken, channel.Name);
        var ex = new Exception("test error").SetStackTrace("random stack trace");
        var events = Enumerable.Range(1, 2)
            .Select(m => CreateLogEvent(LogEventLevel.Information, ex, "Message {Index}", m))
            .ToArray();

        await sink.EmitBatchAsync(events);

        var str = writer.ToString();
        Assert.Empty(str);

        var history = await SlackApi.Conversations.History(channel.Id, oldest: start, inclusive: true, retryAfterJoin: true);

        history.Messages.ForEach(m => DeleteMessage(channel.Id, m.Ts, m.Text));

        foreach (var logEvent in events)
        {
            Assert.Contains(history.Messages, m => m.Text.Contains(logEvent.RenderMessage("l")));
        }
    }
}
