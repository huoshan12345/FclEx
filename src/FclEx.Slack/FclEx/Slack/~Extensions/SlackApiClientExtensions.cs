namespace FclEx.Slack;

/// <summary>
/// Convenience extensions on <see cref="ISlackApiClient"/> for posting rendered <see cref="TableData"/> messages to Slack incoming webhooks.
/// </summary>
public static class SlackApiClientExtensions
{
    /// <summary>
    /// Renders <paramref name="tableData"/> via <see cref="TableDataExtensions.ToSlackMessage"/> and posts it to <paramref name="webhookUrl"/>.
    /// </summary>
    /// <param name="client">The Slack API client.</param>
    /// <param name="webhookUrl">The incoming webhook URL.</param>
    /// <param name="tableData">The table data to post.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="webhookUrl"/> is <see langword="null"/>, or <paramref name="tableData"/> has null columns or rows.</exception>
    /// <exception cref="ArgumentException"><paramref name="webhookUrl"/> is empty.</exception>
    public static Task PostToWebhook(
        this ISlackApiClient client,
        string webhookUrl,
        TableData tableData,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(client);
        Check.NotEmpty(webhookUrl);

        return client.PostToWebhook(webhookUrl, tableData.ToSlackMessage(), cancellationToken);
    }

    /// <summary>
    /// Splits <paramref name="tableData"/> via <see cref="TableDataExtensions.ToSlackMessages"/> and posts each chunk sequentially to <paramref name="webhookUrl"/>, waiting 500 ms between chunks.
    /// </summary>
    /// <param name="client">The Slack API client.</param>
    /// <param name="webhookUrl">The incoming webhook URL.</param>
    /// <param name="tableData">The table data to split and post.</param>
    /// <param name="cancellationToken">Token used to cancel posting and inter-chunk delays.</param>
    /// <exception cref="ArgumentNullException"><paramref name="client"/> or <paramref name="webhookUrl"/> is <see langword="null"/>, or <paramref name="tableData"/> has null columns or rows.</exception>
    /// <exception cref="ArgumentException"><paramref name="webhookUrl"/> is empty.</exception>
    public static async Task PostToWebhookChunked(
        this ISlackApiClient client,
        string webhookUrl,
        TableData tableData,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(client);
        Check.NotEmpty(webhookUrl);

        var messages = tableData.ToSlackMessages();
        for (var i = 0; i < messages.Count; i++)
        {
            if (i > 0)
                await Task.Delay(500, cancellationToken).NoCapture();

            await client.PostToWebhook(webhookUrl, messages[i], cancellationToken).NoCapture();
        }
    }
}
