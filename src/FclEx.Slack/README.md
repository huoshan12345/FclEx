# FclEx.Slack

SlackNet helpers for FclEx.

## What Is Included

- SlackNet service registration helpers (`AddFclExSlackNet` and `AddFclExSlackNetAspNet`) wired with FclEx Polly-enabled named `HttpClient` registrations.
- Slack Web API extensions for conversations (single-message and thread-reply lookup, `DateTimeOffset` history/reply bounds, optional `not_in_channel` auto-join retry, and paginated channel lookup by name), idempotent message reactions (`TryAddToMessage` / `TryRemoveFromMessage`), chat table posting, and webhook table posting.
- Fluent `Message` builder helpers (`AddBlock`, `AddMarkdown`, `Channel`).
- `SlackStringBuilder` for pooled Slack mrkdwn formatting (inline code, code blocks, bold, italic, strikethrough, blockquotes, bullet list items, links, mentions, emoji shortcodes, localized date tokens, and explicit mrkdwn escaping via `AppendEscaped`).
- Table-to-message formatting and local Block Kit section-limit chunking (`ToSlackMessage` and `ToSlackMessages`).
- Culture-invariant Slack timestamp conversion (`DateTimeOffset.ToSlackTs`).

## Usage Notes

- This package depends on `SlackNet.AspNetCore` and `FclEx.Http`.
- Serilog sink support lives in `FclEx.Serilog.Slack`.
- Keep Slack tokens and webhook URLs in application configuration or secret storage.
