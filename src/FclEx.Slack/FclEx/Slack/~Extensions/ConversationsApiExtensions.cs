using SlackNet.Events;
using SlackNet.WebApi;

namespace FclEx.Slack;

/// <summary>
/// Extension methods for <see cref="IConversationsApi"/> covering single-message retrieval, timestamp-based history/reply queries, auto-join retries, and paginated channel lookup by name.
/// </summary>
public static class ConversationsApiExtensions
{
    /// <summary>
    /// Fetches a single message in <paramref name="channelId"/> whose timestamp exactly matches <paramref name="ts"/>.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="channelId">The target conversation ID.</param>
    /// <param name="ts">The exact Slack message timestamp to retrieve.</param>
    /// <param name="includeAllMetadata">Whether to return all metadata associated with the message.</param>
    /// <param name="retryAfterJoin">When <see langword="true"/>, joins the public channel and retries once if Slack returns <c>not_in_channel</c>.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The matching <see cref="MessageEvent"/>, or <see langword="null"/> if no message with timestamp <paramref name="ts"/> is found.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/>, <paramref name="channelId"/>, or <paramref name="ts"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="channelId"/> or <paramref name="ts"/> is empty.</exception>
    public static async Task<MessageEvent?> GetMessage(
        this IConversationsApi api,
        string channelId,
        string ts,
        bool includeAllMetadata = false,
        bool retryAfterJoin = false,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(channelId);
        Check.NotEmpty(ts);

        var history = await api.History(
            channelId: channelId,
            latestTs: ts,
            oldestTs: ts,
            inclusive: true,
            limit: 1,
            includeAllMetadata: includeAllMetadata,
            retryAfterJoin: retryAfterJoin,
            cancellationToken: cancellationToken).NoCapture();
        return history.Messages.FirstOrDefault(m => string.Equals(m.Ts, ts, StringComparison.Ordinal));
    }

    /// <summary>
    /// Fetches conversation history using Slack timestamp strings, optionally joining the channel and retrying once on <c>not_in_channel</c>.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="channelId">The target conversation ID.</param>
    /// <param name="latestTs">Optional end of time range as a Slack timestamp.</param>
    /// <param name="oldestTs">Optional start of time range as a Slack timestamp.</param>
    /// <param name="inclusive">Whether to include messages with timestamps matching <paramref name="latestTs"/> or <paramref name="oldestTs"/>.</param>
    /// <param name="limit">Maximum number of items to return.</param>
    /// <param name="includeAllMetadata">Whether to return all metadata associated with messages.</param>
    /// <param name="cursor">Optional pagination cursor.</param>
    /// <param name="retryAfterJoin">When <see langword="true"/>, calls <see cref="IConversationsApi.Join"/> and retries once if Slack returns <c>not_in_channel</c>. Only applicable to public channels the bot can join.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The conversation history response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/> or <paramref name="channelId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="channelId"/> is empty.</exception>
    public static Task<ConversationHistoryResponse> History(
        this IConversationsApi api,
        string channelId,
        string? latestTs = null,
        string? oldestTs = null,
        bool inclusive = false,
        int limit = 100,
        bool includeAllMetadata = false,
        string? cursor = null,
        bool retryAfterJoin = false,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(channelId);

        return ExecuteWithJoinRetry(
            api,
            channelId,
            retryAfterJoin,
            () => api.History(channelId, latestTs, oldestTs, inclusive, limit, includeAllMetadata, cursor, cancellationToken),
            cancellationToken);
    }

    /// <summary>
    /// Fetches conversation history using <see cref="DateTimeOffset"/> bounds converted via <see cref="DateTimeOffsetExtensions.ToSlackTs"/>.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="channelId">The target conversation ID.</param>
    /// <param name="latest">Optional end of time range.</param>
    /// <param name="oldest">Optional start of time range.</param>
    /// <param name="inclusive">Whether to include messages with timestamps matching <paramref name="latest"/> or <paramref name="oldest"/>.</param>
    /// <param name="limit">Maximum number of items to return.</param>
    /// <param name="includeAllMetadata">Whether to return all metadata associated with messages.</param>
    /// <param name="cursor">Optional pagination cursor.</param>
    /// <param name="retryAfterJoin">When <see langword="true"/>, calls <see cref="IConversationsApi.Join"/> and retries once if Slack returns <c>not_in_channel</c>.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The conversation history response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/> or <paramref name="channelId"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="channelId"/> is empty.</exception>
    public static Task<ConversationHistoryResponse> History(
        this IConversationsApi api,
        string channelId,
        DateTimeOffset? latest = null,
        DateTimeOffset? oldest = null,
        bool inclusive = false,
        int limit = 100,
        bool includeAllMetadata = false,
        string? cursor = null,
        bool retryAfterJoin = false,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(channelId);

        var latestTs = latest?.ToSlackTs();
        var oldestTs = oldest?.ToSlackTs();
        return api.History(channelId, latestTs, oldestTs, inclusive, limit, includeAllMetadata, cursor, retryAfterJoin, cancellationToken);
    }

    /// <summary>
    /// Fetches a single message in a thread whose timestamp exactly matches <paramref name="ts"/>.
    /// Requests a limit of 2 when <paramref name="ts"/> differs from <paramref name="threadTs"/> because Slack always includes the parent message first in <c>conversations.replies</c>.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="channelId">The target conversation ID.</param>
    /// <param name="threadTs">The timestamp of the parent thread message.</param>
    /// <param name="ts">The exact timestamp of the reply (or parent message) to retrieve.</param>
    /// <param name="includeAllMetadata">Whether to return all metadata associated with the message.</param>
    /// <param name="retryAfterJoin">When <see langword="true"/>, joins the public channel and retries once if Slack returns <c>not_in_channel</c>.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The matching <see cref="MessageEvent"/>, or <see langword="null"/> if not found.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/>, <paramref name="channelId"/>, <paramref name="threadTs"/>, or <paramref name="ts"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="channelId"/>, <paramref name="threadTs"/>, or <paramref name="ts"/> is empty.</exception>
    public static async Task<MessageEvent?> GetReply(
        this IConversationsApi api,
        string channelId,
        string threadTs,
        string ts,
        bool includeAllMetadata = false,
        bool retryAfterJoin = false,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(channelId);
        Check.NotEmpty(threadTs);
        Check.NotEmpty(ts);

        var limit = string.Equals(ts, threadTs, StringComparison.Ordinal) ? 1 : 2;
        var res = await api.Replies(
            channelId: channelId,
            threadTs: threadTs,
            latestTs: ts,
            oldestTs: ts,
            inclusive: true,
            limit: limit,
            includeAllMetadata: includeAllMetadata,
            retryAfterJoin: retryAfterJoin,
            cancellationToken: cancellationToken).NoCapture();
        return res.Messages.FirstOrDefault(m => string.Equals(m.Ts, ts, StringComparison.Ordinal));
    }

    /// <summary>
    /// Fetches thread replies using Slack timestamp strings, optionally joining the channel and retrying once on <c>not_in_channel</c>.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="channelId">The target conversation ID.</param>
    /// <param name="threadTs">The timestamp of the parent thread message.</param>
    /// <param name="latestTs">Optional end of time range as a Slack timestamp.</param>
    /// <param name="oldestTs">Optional start of time range as a Slack timestamp.</param>
    /// <param name="inclusive">Whether to include messages with timestamps matching <paramref name="latestTs"/> or <paramref name="oldestTs"/>.</param>
    /// <param name="limit">Maximum number of items to return.</param>
    /// <param name="includeAllMetadata">Whether to return all metadata associated with messages.</param>
    /// <param name="cursor">Optional pagination cursor.</param>
    /// <param name="retryAfterJoin">When <see langword="true"/>, calls <see cref="IConversationsApi.Join"/> and retries once if Slack returns <c>not_in_channel</c>.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The conversation replies response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/>, <paramref name="channelId"/>, or <paramref name="threadTs"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="channelId"/> or <paramref name="threadTs"/> is empty.</exception>
    public static Task<ConversationMessagesResponse> Replies(
        this IConversationsApi api,
        string channelId,
        string threadTs,
        string? latestTs = null,
        string? oldestTs = null,
        bool inclusive = false,
        int limit = 10,
        bool includeAllMetadata = false,
        string? cursor = null,
        bool retryAfterJoin = false,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(channelId);
        Check.NotEmpty(threadTs);

        return ExecuteWithJoinRetry(
            api,
            channelId,
            retryAfterJoin,
            () => api.Replies(channelId, threadTs, latestTs, oldestTs, inclusive, limit, includeAllMetadata, cursor, cancellationToken),
            cancellationToken);
    }

    /// <summary>
    /// Fetches thread replies using <see cref="DateTimeOffset"/> bounds converted via <see cref="DateTimeOffsetExtensions.ToSlackTs"/>.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="channelId">The target conversation ID.</param>
    /// <param name="threadTs">The timestamp of the parent thread message.</param>
    /// <param name="latest">Optional end of time range.</param>
    /// <param name="oldest">Optional start of time range.</param>
    /// <param name="inclusive">Whether to include messages with timestamps matching <paramref name="latest"/> or <paramref name="oldest"/>.</param>
    /// <param name="limit">Maximum number of items to return.</param>
    /// <param name="includeAllMetadata">Whether to return all metadata associated with messages.</param>
    /// <param name="cursor">Optional pagination cursor.</param>
    /// <param name="retryAfterJoin">When <see langword="true"/>, calls <see cref="IConversationsApi.Join"/> and retries once if Slack returns <c>not_in_channel</c>.</param>
    /// <param name="cancellationToken">Token used to cancel the request.</param>
    /// <returns>The conversation replies response.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/>, <paramref name="channelId"/>, or <paramref name="threadTs"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="channelId"/> or <paramref name="threadTs"/> is empty.</exception>
    public static Task<ConversationMessagesResponse> Replies(
        this IConversationsApi api,
        string channelId,
        string threadTs,
        DateTimeOffset? latest = null,
        DateTimeOffset? oldest = null,
        bool inclusive = false,
        int limit = 10,
        bool includeAllMetadata = false,
        string? cursor = null,
        bool retryAfterJoin = false,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(channelId);
        Check.NotEmpty(threadTs);

        var latestTs = latest?.ToSlackTs();
        var oldestTs = oldest?.ToSlackTs();
        return api.Replies(channelId, threadTs, latestTs, oldestTs, inclusive, limit, includeAllMetadata, cursor, retryAfterJoin, cancellationToken);
    }

    /// <summary>
    /// Paginates through conversations of the specified <paramref name="conversationTypes"/> to find a single conversation by exact ordinal name.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="name">The channel name without a leading <c>#</c>.</param>
    /// <param name="conversationTypes">The conversation types to query.</param>
    /// <param name="excludeArchived">Whether to exclude archived channels from the search.</param>
    /// <param name="teamId">Optional Enterprise Grid team ID to scope the listing.</param>
    /// <param name="cancellationToken">Token used to cancel pagination and inter-page delays.</param>
    /// <returns>The matching <see cref="Conversation"/>, or <see langword="null"/> if not found.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/>, <paramref name="name"/>, or <paramref name="conversationTypes"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="name"/> or <paramref name="conversationTypes"/> is empty.</exception>
    public static async Task<Conversation?> LookupByName(
        this IConversationsApi api,
        string name,
        IReadOnlyCollection<ConversationType> conversationTypes,
        bool excludeArchived = true,
        string? teamId = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(name);
        Check.NotEmpty(conversationTypes);

        var dic = await api.LookupByNames([name], conversationTypes, excludeArchived, teamId, cancellationToken).NoCapture();
        return dic.Get(name);
    }

    /// <summary>
    /// Paginates through conversations of the specified <paramref name="conversationTypes"/> and returns all matches keyed by exact ordinal name.
    /// Stops early once every distinct requested name has been found and pauses 500 ms between pages to respect rate limits.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="names">One or more non-empty channel names without leading <c>#</c> prefixes. Duplicate names are deduplicated.</param>
    /// <param name="conversationTypes">The conversation types to query.</param>
    /// <param name="excludeArchived">Whether to exclude archived channels from the search.</param>
    /// <param name="teamId">Optional Enterprise Grid team ID to scope the listing.</param>
    /// <param name="cancellationToken">Token used to cancel pagination and inter-page delays.</param>
    /// <returns>A dictionary mapping each found channel name to its <see cref="Conversation"/>. Missing names are omitted.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="api"/>, <paramref name="names"/>, <paramref name="conversationTypes"/>, or any element in <paramref name="names"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException"><paramref name="names"/>, any element in <paramref name="names"/>, or <paramref name="conversationTypes"/> is empty.</exception>
    public static async Task<Dictionary<string, Conversation>> LookupByNames(
        this IConversationsApi api,
        IReadOnlyCollection<string> names,
        IReadOnlyCollection<ConversationType> conversationTypes,
        bool excludeArchived = true,
        string? teamId = null,
        CancellationToken cancellationToken = default)
    {
        Check.NotNull(api);
        Check.NotEmpty(names);
        Check.NotEmpty(conversationTypes);

        var targetNames = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in names)
        {
            Check.NotEmpty(name);
            targetNames.Add(name);
        }

        var dic = new Dictionary<string, Conversation>(StringComparer.Ordinal);
        string? cursor = null;
        while (true)
        {
            var list = await api.List(excludeArchived, 1000, conversationTypes, cursor, teamId, cancellationToken).NoCapture();
            foreach (var item in list.Channels)
            {
                if (item.Name is { Length: > 0 } channelName && targetNames.Contains(channelName))
                {
                    dic[channelName] = item;
                }
            }

            cursor = list.ResponseMetadata?.NextCursor;

            if (cursor.IsNullOrEmpty() || dic.Count >= targetNames.Count)
                return dic;

            await Task.Delay(TimeSpan.FromMilliseconds(500), cancellationToken).NoCapture();
        }
    }

    /// <summary>
    /// Looks up a public or private channel by exact ordinal name.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="name">The channel name without a leading <c>#</c>.</param>
    /// <param name="isPrivate">When <see langword="true"/>, searches private channels; otherwise searches public channels.</param>
    /// <param name="excludeArchived">Whether to exclude archived channels from the search.</param>
    /// <param name="teamId">Optional Enterprise Grid team ID to scope the listing.</param>
    /// <param name="cancellationToken">Token used to cancel pagination and inter-page delays.</param>
    /// <returns>The matching <see cref="Conversation"/>, or <see langword="null"/> if not found.</returns>
    public static Task<Conversation?> LookupChannel(
        this IConversationsApi api,
        string name,
        bool isPrivate = false,
        bool excludeArchived = true,
        string? teamId = null,
        CancellationToken cancellationToken = default)
    {
        var type = isPrivate
            ? ConversationType.PrivateChannel
            : ConversationType.PublicChannel;
        return api.LookupByName(name, [type], excludeArchived, teamId, cancellationToken);
    }

    /// <summary>
    /// Looks up multiple public or private channels by exact ordinal name.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="names">One or more non-empty channel names without leading <c>#</c> prefixes.</param>
    /// <param name="isPrivate">When <see langword="true"/>, searches private channels; otherwise searches public channels.</param>
    /// <param name="excludeArchived">Whether to exclude archived channels from the search.</param>
    /// <param name="teamId">Optional Enterprise Grid team ID to scope the listing.</param>
    /// <param name="cancellationToken">Token used to cancel pagination and inter-page delays.</param>
    /// <returns>A dictionary mapping each found channel name to its <see cref="Conversation"/>.</returns>
    public static Task<Dictionary<string, Conversation>> LookupChannels(
        this IConversationsApi api,
        IReadOnlyCollection<string> names,
        bool isPrivate = false,
        bool excludeArchived = true,
        string? teamId = null,
        CancellationToken cancellationToken = default)
    {
        var type = isPrivate
            ? ConversationType.PrivateChannel
            : ConversationType.PublicChannel;
        return api.LookupByNames(names, [type], excludeArchived, teamId, cancellationToken);
    }

    /// <summary>
    /// Looks up a private channel (legacy Slack private group) by exact ordinal name.
    /// </summary>
    /// <param name="api">The Slack conversations API client.</param>
    /// <param name="name">The private channel name without a leading <c>#</c>.</param>
    /// <param name="excludeArchived">Whether to exclude archived channels from the search.</param>
    /// <param name="teamId">Optional Enterprise Grid team ID to scope the listing.</param>
    /// <param name="cancellationToken">Token used to cancel pagination and inter-page delays.</param>
    /// <returns>The matching <see cref="Conversation"/>, or <see langword="null"/> if not found.</returns>
    public static Task<Conversation?> LookupGroup(
        this IConversationsApi api,
        string name,
        bool excludeArchived = true,
        string? teamId = null,
        CancellationToken cancellationToken = default)
    {
        return api.LookupByName(name, [ConversationType.PrivateChannel], excludeArchived, teamId, cancellationToken);
    }

    private static async Task<TResponse> ExecuteWithJoinRetry<TResponse>(
        IConversationsApi api,
        string channelId,
        bool retryAfterJoin,
        Func<Task<TResponse>> action,
        CancellationToken cancellationToken)
    {
        try
        {
            return await action().NoCapture();
        }
        catch (SlackException ex) when (ex.ErrorCode == "not_in_channel" && retryAfterJoin)
        {
            await api.Join(channelId, cancellationToken).NoCapture();
            return await action().NoCapture();
        }
    }
}
