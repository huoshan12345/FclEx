using FclEx.Slack;
using Serilog.Core;
using Serilog.Debugging;
using Serilog.Events;
using SlackNet;
using SlackNet.Blocks;
using SlackNet.WebApi;
using static FclEx.Serilog.Constants;

namespace FclEx.Serilog;

public class SlackSinkOptions
{
    /// <summary>
    /// The UTC timestamp member name, defaulting to @t. An empty name omits the timestamp.
    /// </summary>
    public string UtcTimeName { get; set; } = "@t";
    /// <summary>
    /// The rendered message member name, defaulting to @m. An empty name omits the message.
    /// </summary>
    public string MessageName { get; set; } = "@m";
    /// <summary>
    /// The event level member name, defaulting to @l. An empty name omits the level.
    /// </summary>
    public string LogLevelName { get; set; } = "@l";
    /// <summary>
    /// The exception member name, defaulting to @x. An empty name omits exception formatting and output.
    /// </summary>
    public string ExceptionName { get; set; } = "@x";
    /// <summary>
    /// The application member name, defaulting to @a. An empty name omits the application.
    /// </summary>
    public string ApplicationName { get; set; } = "@a";
    /// <summary>
    /// The source context member name, defaulting to @s. An empty name omits the source context.
    /// </summary>
    public string SourceContextName { get; set; } = "@s";
    /// <summary>
    /// Sliding window during which identical rendered log messages (ignoring timestamp) are suppressed across batches.
    /// </summary>
    public TimeSpan? DeduplicationWindow { get; set; } = null;

    public static readonly SlackSinkOptions Default = new();
}

/// <summary>
/// A Serilog <see cref="IBatchedLogEventSink"/> that formats log events into Slack rich-text preformatted blocks,
/// suppresses duplicate messages within a configurable sliding window across batches, and delivers them to a Slack channel.
/// </summary>
public class SlackSink : IBatchedLogEventSink, IDisposable, IAsyncDisposable
{
    private const int MaxLength = 2950;
    private const int MaxFallbackTextLength = 200;
    private const string TruncationSuffix = "...";

    private static readonly TimeSpan DefaultDeduplicationWindow = TimeSpan.FromSeconds(1);
    private static readonly ExceptionFormatOptions DefaultExceptionFormatOptions = new() { MaxMessageLength = 2048 };

    private readonly ISlackApiClient _client;
    private readonly ServiceProvider? _ownedServiceProvider;
    private readonly string _channel;
    private readonly TimeSpan _deduplicationWindow;
    private readonly Dictionary<string, DateTimeOffset> _recentMessages = new(StringComparer.Ordinal);
    private readonly SlackSinkOptions _options;
    private int _disposed;

    /// <summary>
    /// Creates a batched Slack sink that owns an internal SlackNet API client configured with <paramref name="token"/>.
    /// Disposing this sink releases the internally created <see cref="ServiceProvider"/>.
    /// </summary>
    /// <param name="token">The Slack API token used to authenticate outgoing requests.</param>
    /// <param name="channel">The destination Slack channel name or ID.</param>
    /// <param name="httpClientOptions">Optional HTTP client, handler, and Polly retry options for SlackNet requests.</param>
    /// <param name="options">Optional sink options.</param>
    /// <exception cref="ArgumentNullException"><paramref name="token"/> or <paramref name="channel"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> or <paramref name="channel"/> is empty.</exception>
    public SlackSink(
        string token,
        string channel,
        HttpClientOptions? httpClientOptions = null,
        SlackSinkOptions? options = null)
    {
        Check.NotEmpty(token);
        Check.NotEmpty(channel);
        _options = options ?? SlackSinkOptions.Default;
        _deduplicationWindow = ResolveDeduplicationWindow(_options.DeduplicationWindow);
        _channel = channel;
        _ownedServiceProvider = CreateServiceProvider(token, httpClientOptions);
        _client = _ownedServiceProvider.GetRequiredService<ISlackApiClient>();
    }

    /// <summary>
    /// Creates a batched Slack sink using an existing <see cref="ISlackApiClient"/>.
    /// The caller retains ownership of <paramref name="client"/>; disposing this sink does not dispose it.
    /// </summary>
    /// <param name="client">The client used to post messages.</param>
    /// <param name="channel">The destination Slack channel name or ID.</param>
    /// <param name="options">Optional sink options.</param>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="channel"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="channel"/> is empty.</exception>
    public SlackSink(
        ISlackApiClient client,
        string channel,
        SlackSinkOptions? options = null)
    {
        Check.NotNull(client);
        Check.NotEmpty(channel);
        _options = options ?? SlackSinkOptions.Default;
        _deduplicationWindow = ResolveDeduplicationWindow(_options.DeduplicationWindow);
        _client = client;
        _channel = channel;
    }

    internal static ServiceProvider CreateServiceProvider(string token, HttpClientOptions? httpClientOptions = null)
    {
        return new ServiceCollection()
            .AddFclExSlackNet(m => m.UseApiToken(token), httpClientOptions)
            .BuildServiceProvider();
    }

    /// <summary>
    /// Formats and posts each log event in <paramref name="events"/> ordered by timestamp, skipping duplicate messages
    /// whose last successful delivery falls within the configured deduplication window. Delivery errors are logged to <see cref="SelfLog"/>
    /// without aborting the remaining events in the batch.
    /// </summary>
    /// <param name="events">The batch of log events to emit.</param>
    /// <exception cref="ArgumentNullException"><paramref name="events"/> is <see langword="null"/>.</exception>
    public virtual async Task EmitBatchAsync(IReadOnlyCollection<LogEvent> events)
    {
        Check.NotNull(events);

        foreach (var logEvent in events.OrderBy(m => m.Timestamp))
        {
            try
            {
                var (message, dedupKey) = RenderSlackMessageWithKey(logEvent, _channel);

                if (_deduplicationWindow > TimeSpan.Zero
                    && _recentMessages.TryGetValue(dedupKey, out var lastSentAt)
                    && (logEvent.Timestamp - lastSentAt).Duration() < _deduplicationWindow)
                {
                    SelfLog.WriteLine("Skipped duplicate message within {0}", _deduplicationWindow);
                    continue;
                }

                await _client.Chat.PostMessage(message).NoCapture();

                if (_deduplicationWindow > TimeSpan.Zero)
                {
                    _recentMessages[dedupKey] = logEvent.Timestamp;
                    PruneExpiredEntries(logEvent.Timestamp);
                }
            }
            catch (Exception ex)
            {
                SelfLog.WriteLine("Failed to send message to slack: {0}", ex);
            }
        }
    }

    /// <summary>
    /// Invoked by Serilog when a batching interval elapses with no queued events. Performs no work.
    /// </summary>
    public virtual Task OnEmptyBatchAsync()
    {
        return Task.CompletedTask;
    }

    /// <summary>
    /// Releases the internally created <see cref="ServiceProvider"/> if this sink was constructed with an API token.
    /// </summary>
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        _ownedServiceProvider?.Dispose();
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Asynchronously releases the internally created <see cref="ServiceProvider"/> if this sink was constructed with an API token.
    /// </summary>
    public ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return default;

        GC.SuppressFinalize(this);
        return _ownedServiceProvider?.DisposeAsync() ?? default;
    }

    /// <summary>
    /// Renders <paramref name="logEvent"/> into a Slack <see cref="Message"/> targeting <paramref name="channel"/>
    /// with a single preformatted rich-text block and notification fallback text.
    /// </summary>
    /// <param name="logEvent">The log event to render.</param>
    /// <param name="channel">The destination Slack channel name or ID.</param>
    /// <returns>The rendered Slack <see cref="Message"/>.</returns>
    protected internal Message RenderSlackMessage(LogEvent logEvent, string channel)
    {
        return RenderSlackMessageWithKey(logEvent, channel).Message;
    }

    private (Message Message, string DeduplicationKey) RenderSlackMessageWithKey(LogEvent logEvent, string channel)
    {
        using var pooled = StringBuilder.GetCached();
        var sb = pooled.Value;


        sb.Append($"{_options.UtcTimeName}: {logEvent.Timestamp:O}").AppendLineFeed();
        sb.Append($"{_options.LogLevelName}: {logEvent.Level}").AppendLineFeed();

        if (TryRenderApplication(logEvent, out var application))
        {
            sb.Append($"{_options.ApplicationName}: ").Append(application).AppendLineFeed();
        }

        if (logEvent.Properties.TryGetValue(SourceContext, out var source))
        {
            sb.Append($"{_options.SourceContextName}: ");
            using var writer = new StringWriter(sb);
            source.Render(writer, "l");
            sb.AppendLineFeed();
        }

        var renderedMessage = logEvent.RenderMessage("l").Trim();
        AppendMessageLine(sb, renderedMessage);
        AppendException(sb, logEvent, renderedMessage);

        var text = sb.ToString();
        var dedupKey = text.SkipUntil("\n");

        var fallbackText = renderedMessage.Length > 0
            ? renderedMessage.Truncate(MaxFallbackTextLength)
            : $"[{logEvent.Level}]";

        var message = new Message
        {
            Text = fallbackText,
        }.Channel(channel);

        var block = new RichTextBlock
        {
            Elements =
            [
                new RichTextPreformatted
                {
                    Elements =
                    [
                        new RichTextText
                        {
                            Text = text,
                        },
                    ],
                },
            ],
        };

        message.Blocks.Add(block);
        return (message, dedupKey);
    }

    private static bool TryRenderApplication(LogEvent logEvent, out string application)
    {
        if (logEvent.Properties.TryGetValue(Application, out var value)
            && value is not ScalarValue { Value: null })
        {
            if (value is ScalarValue { Value: string str })
            {
                var trimmed = str.Trim();
                if (trimmed.Length > 0)
                {
                    application = trimmed;
                    return true;
                }

                application = string.Empty;
                return false;
            }

            using var pooled = StringBuilder.GetCached();
            using var writer = new StringWriter(pooled.Value);
            value.Render(writer, "l");
            var rendered = pooled.Value.ToString().Trim();
            if (rendered.Length > 0)
            {
                application = rendered;
                return true;
            }
        }

        application = string.Empty;
        return false;
    }

    private void AppendMessageLine(StringBuilder sb, string renderedMessage)
    {
        var prefix = $"{_options.MessageName}: ";
        if (sb.Length + prefix.Length + renderedMessage.Length + 1 <= MaxLength)
        {
            sb.Append(prefix).Append(renderedMessage).AppendLineFeed();
            return;
        }

        var available = MaxLength - sb.Length - prefix.Length - TruncationSuffix.Length - 1;
        if (available > 0)
        {
            sb.Append(prefix)
                .Append(renderedMessage, 0, available)
                .Append(TruncationSuffix)
                .AppendLineFeed();
            return;
        }

        if (sb.Length > MaxLength)
        {
            var truncatedLength = Math.Max(0, MaxLength - TruncationSuffix.Length);
            sb.Length = truncatedLength;
            sb.Append(TruncationSuffix);
        }
    }

    private void AppendException(StringBuilder sb, LogEvent logEvent, string renderedMessage)
    {
        if (logEvent.GetOriginalException() is not { } ex)
            return;

        var lines = JsonFormatter.FormatExceptionLines(ex, renderedMessage, DefaultExceptionFormatOptions);
        var isFirstLine = true;

        foreach (var (item, count) in lines.CountAdjacent())
        {
            var line = count > 1
                ? $"{item} (x{count})"
                : item;

            var prefix = $"{_options.ExceptionName} : ";
            var requiredLength = (isFirstLine ? prefix.Length : 0) + line.Length + 1;
            if (sb.Length + requiredLength > MaxLength)
                return;

            if (isFirstLine)
            {
                sb.Append(prefix);
                isFirstLine = false;
            }

            sb.Append(line).AppendLineFeed();
        }
    }

    private void PruneExpiredEntries(DateTimeOffset referenceTimestamp)
    {
        if (_recentMessages.Count <= 1)
            return;

        List<string>? expiredKeys = null;
        // ReSharper disable once ForeachCanBePartlyConvertedToQueryUsingAnotherGetEnumerator
        foreach (var pair in _recentMessages)
        {
            // ReSharper disable once InvertIf
            if ((referenceTimestamp - pair.Value).Duration() >= _deduplicationWindow)
            {
                expiredKeys ??= [];
                expiredKeys.Add(pair.Key);
            }
        }

        if (expiredKeys is null)
            return;

        foreach (var key in expiredKeys)
        {
            _recentMessages.Remove(key);
        }
    }

    private static TimeSpan ResolveDeduplicationWindow(TimeSpan? deduplicationWindow)
    {
        var window = deduplicationWindow ?? DefaultDeduplicationWindow;
        return window < TimeSpan.Zero
            ? throw new ArgumentOutOfRangeException(nameof(deduplicationWindow), window, "Deduplication window cannot be negative.")
            : window;
    }
}
