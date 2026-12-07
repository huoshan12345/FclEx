using Serilog;
using Serilog.Configuration;
using Serilog.Events;
using SlackNet;

namespace FclEx.Serilog;

/// <summary>
/// Extension methods for registering <see cref="SlackSink"/> in a Serilog logging pipeline.
/// </summary>
public static class LoggerSinkConfigurationExtensions
{
    /// <summary>
    /// Adds a batched <see cref="SlackSink"/> configured with a Slack API token and target channel.
    /// </summary>
    /// <param name="configuration">The Serilog sink configuration.</param>
    /// <param name="token">The Slack API token used to authenticate outgoing requests.</param>
    /// <param name="channel">The destination Slack channel name or ID.</param>
    /// <param name="restrictedToMinimumLevel">The minimum log event level emitted to Slack. Defaults to <see cref="LogEventLevel.Information"/>.</param>
    /// <param name="batchSizeLimit">Maximum number of log events per emitted batch. Defaults to 10.</param>
    /// <param name="period">Maximum buffering duration before flushing a batch. Defaults to 1 second.</param>
    /// <param name="httpClientOptions">Optional HTTP client, handler, and Polly retry options for SlackNet requests.</param>
    /// <param name="deduplicationWindow">Sliding duplicate-suppression window across batches. Defaults to 1 second; pass <see cref="TimeSpan.Zero"/> to disable.</param>
    /// <param name="queueLimit">Maximum number of log events held in the batching queue. Defaults to 1000.</param>
    /// <param name="eagerlyEmitFirstEvent">Whether to emit the first queued event immediately instead of waiting for <paramref name="period"/>. Defaults to <see langword="true"/>.</param>
    /// <returns>The <see cref="LoggerConfiguration"/> for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/>, <paramref name="token"/>, or <paramref name="channel"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="token"/> or <paramref name="channel"/> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="batchSizeLimit"/> or <paramref name="queueLimit"/> is not positive, <paramref name="period"/> is not positive, or <paramref name="deduplicationWindow"/> is negative.</exception>
    public static LoggerConfiguration Slack(
        this LoggerSinkConfiguration configuration,
        string token,
        string channel,
        LogEventLevel restrictedToMinimumLevel = LogEventLevel.Information,
        int batchSizeLimit = 10,
        TimeSpan? period = null,
        HttpClientOptions? httpClientOptions = null,
        TimeSpan? deduplicationWindow = null,
        int queueLimit = 1000,
        bool eagerlyEmitFirstEvent = true)
    {
        Check.NotNull(configuration);
        Check.NotEmpty(token);
        Check.NotEmpty(channel);
        var batchingOptions = CreateBatchingOptions(batchSizeLimit, period, queueLimit, eagerlyEmitFirstEvent);

        var sink = new SlackSink(token, channel, httpClientOptions, deduplicationWindow);
        return configuration.Sink(sink, batchingOptions, restrictedToMinimumLevel);
    }

    /// <summary>
    /// Adds a batched <see cref="SlackSink"/> using an existing caller-owned <see cref="ISlackApiClient"/>.
    /// </summary>
    /// <param name="configuration">The Serilog sink configuration.</param>
    /// <param name="client">The existing Slack API client used to post messages. The sink does not dispose it.</param>
    /// <param name="channel">The destination Slack channel name or ID.</param>
    /// <param name="restrictedToMinimumLevel">The minimum log event level emitted to Slack. Defaults to <see cref="LogEventLevel.Information"/>.</param>
    /// <param name="batchSizeLimit">Maximum number of log events per emitted batch. Defaults to 10.</param>
    /// <param name="period">Maximum buffering duration before flushing a batch. Defaults to 1 second.</param>
    /// <param name="deduplicationWindow">Sliding duplicate-suppression window across batches. Defaults to 1 second; pass <see cref="TimeSpan.Zero"/> to disable.</param>
    /// <param name="queueLimit">Maximum number of log events held in the batching queue. Defaults to 1000.</param>
    /// <param name="eagerlyEmitFirstEvent">Whether to emit the first queued event immediately instead of waiting for <paramref name="period"/>. Defaults to <see langword="true"/>.</param>
    /// <returns>The <see cref="LoggerConfiguration"/> for chaining.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="configuration"/>, <paramref name="client"/>, or <paramref name="channel"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="channel"/> is empty.</exception>
    /// <exception cref="ArgumentOutOfRangeException"><paramref name="batchSizeLimit"/> or <paramref name="queueLimit"/> is not positive, <paramref name="period"/> is not positive, or <paramref name="deduplicationWindow"/> is negative.</exception>
    public static LoggerConfiguration Slack(
        this LoggerSinkConfiguration configuration,
        ISlackApiClient client,
        string channel,
        LogEventLevel restrictedToMinimumLevel = LogEventLevel.Information,
        int batchSizeLimit = 10,
        TimeSpan? period = null,
        TimeSpan? deduplicationWindow = null,
        int queueLimit = 1000,
        bool eagerlyEmitFirstEvent = true)
    {
        Check.NotNull(configuration);
        Check.NotNull(client);
        Check.NotEmpty(channel);
        var batchingOptions = CreateBatchingOptions(batchSizeLimit, period, queueLimit, eagerlyEmitFirstEvent);

        var sink = new SlackSink(client, channel, deduplicationWindow);
        return configuration.Sink(sink, batchingOptions, restrictedToMinimumLevel);
    }

    private static BatchingOptions CreateBatchingOptions(
        int batchSizeLimit,
        TimeSpan? period,
        int queueLimit,
        bool eagerlyEmitFirstEvent)
    {
        if (batchSizeLimit <= 0)
            throw new ArgumentOutOfRangeException(nameof(batchSizeLimit), batchSizeLimit, "Batch size limit must be greater than zero.");

        if (queueLimit <= 0)
            throw new ArgumentOutOfRangeException(nameof(queueLimit), queueLimit, "Queue limit must be greater than zero.");

        var resolvedPeriod = period ?? TimeSpan.FromSeconds(1);
        if (resolvedPeriod <= TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(period), resolvedPeriod, "Buffering period must be greater than TimeSpan.Zero.");

        return new BatchingOptions
        {
            BatchSizeLimit = batchSizeLimit,
            BufferingTimeLimit = resolvedPeriod,
            EagerlyEmitFirstEvent = eagerlyEmitFirstEvent,
            QueueLimit = queueLimit,
        };
    }
}
