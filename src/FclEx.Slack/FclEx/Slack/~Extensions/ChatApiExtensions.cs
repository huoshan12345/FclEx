using SlackNet.WebApi;

namespace FclEx.Slack;

/// <summary>
/// Convenience extensions on <see cref="IChatApi"/> for posting rendered <see cref="TableData"/> messages.
/// </summary>
public static class ChatApiExtensions
{
    /// <summary>
    /// Renders <paramref name="tableData"/> via <see cref="TableDataExtensions.ToSlackMessage"/> and posts it to <paramref name="channel"/>.
    /// </summary>
    /// <param name="api">The Slack chat API client.</param>
    /// <param name="channel">The target channel ID or name.</param>
    /// <param name="tableData">The table data to post.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The Slack <see cref="PostMessageResponse"/>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/> or <paramref name="channel"/> is <see langword="null"/>, or <paramref name="tableData"/> has null columns or rows.</exception>
    /// <exception cref="ArgumentException"><paramref name="channel"/> is empty.</exception>
    public static Task<PostMessageResponse> PostMessage(
        this IChatApi api,
        string channel,
        TableData tableData,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(channel);

        return api.PostMessage(tableData.ToSlackMessage().Channel(channel), cancellationToken);
    }

    /// <summary>
    /// Splits <paramref name="tableData"/> via <see cref="TableDataExtensions.ToSlackMessages"/> and posts each chunk sequentially to <paramref name="channel"/>, waiting 500 ms between chunks.
    /// </summary>
    /// <param name="api">The Slack chat API client.</param>
    /// <param name="channel">The target channel ID or name.</param>
    /// <param name="tableData">The table data to split and post.</param>
    /// <param name="cancellationToken">Token used to cancel posting and inter-chunk delays.</param>
    /// <returns>The list of <see cref="PostMessageResponse"/> results in posting order.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/> or <paramref name="channel"/> is <see langword="null"/>, or <paramref name="tableData"/> has null columns or rows.</exception>
    /// <exception cref="ArgumentException"><paramref name="channel"/> is empty.</exception>
    public static async Task<List<PostMessageResponse>> PostChunked(
        this IChatApi api,
        string channel,
        TableData tableData,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(channel);

        var messages = tableData.ToSlackMessages();
        var results = new List<PostMessageResponse>(messages.Count);

        for (var i = 0; i < messages.Count; i++)
        {
            if (i > 0)
                await Task.Delay(500, cancellationToken).NoCapture();

            var result = await api.PostMessage(messages[i].Channel(channel), cancellationToken).NoCapture();
            results.Add(result);
        }

        return results;
    }
}
