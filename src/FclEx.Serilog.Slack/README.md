# FclEx.Serilog.Slack

Serilog sink support for sending batched log events to Slack.

## What Is Included

- `SlackSink` (`IBatchedLogEventSink`, `IDisposable`, `IAsyncDisposable`) for batched log delivery into Slack rich-text preformatted blocks with collapsed consecutive stack frames, bounded message length, notification fallback text, and configurable cross-batch duplicate suppression.
- `LoggerSinkConfiguration.Slack(...)` overloads accepting either a Slack API token (with optional `HttpClientOptions`) or an existing caller-owned `ISlackApiClient`.

## Usage

```csharp
using FclEx.Serilog;
using Serilog;

Log.Logger = new LoggerConfiguration()
    .WriteTo.Slack(token: botToken, channel: "monitoring-log")
    .CreateLogger();
```

You can also pass an existing `ISlackApiClient` (for example from dependency injection or a test double); in that mode the caller retains ownership and disposing the sink does not dispose the client.

## Usage Notes

- Duplicate rendered messages (ignoring timestamp) are suppressed within a sliding window across batches (1 second by default; pass `TimeSpan.Zero` to disable).
- Rendered preformatted blocks are capped at 2950 characters so messages stay within Slack Block Kit limits.
- General Slack API helpers live in `FclEx.Slack`.
