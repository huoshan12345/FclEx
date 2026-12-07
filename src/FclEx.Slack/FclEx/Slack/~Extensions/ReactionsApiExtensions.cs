using SlackNet.WebApi;

namespace FclEx.Slack;

/// <summary>
/// Idempotent reaction helpers for <see cref="IReactionsApi"/>.
/// </summary>
public static class ReactionsApiExtensions
{
    /// <summary>
    /// Removes a reaction from a message, suppressing Slack's <c>no_reaction</c> error when the reaction is already absent.
    /// </summary>
    /// <param name="api">The Slack reactions API client.</param>
    /// <param name="name">The emoji reaction name without surrounding colons.</param>
    /// <param name="channelId">The conversation ID containing the target message.</param>
    /// <param name="ts">The Slack timestamp of the target message.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns><see langword="true"/> if the reaction was removed; <see langword="false"/> if Slack reported <c>no_reaction</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/>, <paramref name="name"/>, <paramref name="channelId"/>, or <paramref name="ts"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/>, <paramref name="channelId"/>, or <paramref name="ts"/> is empty.</exception>
    /// <exception cref="SlackException">Slack returned an error other than <c>no_reaction</c>.</exception>
    public static async Task<bool> TryRemoveFromMessage(
        this IReactionsApi api,
        string name,
        string channelId,
        string ts,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(name);
        Check.NotEmpty(channelId);
        Check.NotEmpty(ts);

        try
        {
            await api.RemoveFromMessage(name, channelId, ts, cancellationToken).NoCapture();
            return true;
        }
        catch (SlackException ex) when (ex.ErrorCode == "no_reaction")
        {
            return false;
        }
    }

    /// <summary>
    /// Adds a reaction to a message, suppressing Slack's <c>already_reacted</c> error when the reaction already exists.
    /// </summary>
    /// <param name="api">The Slack reactions API client.</param>
    /// <param name="name">The emoji reaction name without surrounding colons.</param>
    /// <param name="channelId">The conversation ID containing the target message.</param>
    /// <param name="ts">The Slack timestamp of the target message.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns><see langword="true"/> if the reaction was added; <see langword="false"/> if Slack reported <c>already_reacted</c>.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/>, <paramref name="name"/>, <paramref name="channelId"/>, or <paramref name="ts"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/>, <paramref name="channelId"/>, or <paramref name="ts"/> is empty.</exception>
    /// <exception cref="SlackException">Slack returned an error other than <c>already_reacted</c>.</exception>
    public static async Task<bool> TryAddToMessage(
        this IReactionsApi api,
        string name,
        string channelId,
        string ts,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(name);
        Check.NotEmpty(channelId);
        Check.NotEmpty(ts);

        try
        {
            await api.AddToMessage(name, channelId, ts, cancellationToken).NoCapture();
            return true;
        }
        catch (SlackException ex) when (ex.ErrorCode == "already_reacted")
        {
            return false;
        }
    }
}
