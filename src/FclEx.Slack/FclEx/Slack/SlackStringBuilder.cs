namespace FclEx.Slack;

/// <summary>
/// A pooled string builder scoped to Slack mrkdwn formatting helpers defined in <see cref="SlackStringBuilderExtensions"/>.
/// </summary>
public sealed class SlackStringBuilder : PooledStringBuilder<SlackStringBuilder>;
