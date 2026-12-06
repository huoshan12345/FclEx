using Moq;
using SlackNet;
using SlackNet.Events;

namespace FclEx.Slack;

public class ConversationsApiExtensionsTests
{
    [Fact]
    public async Task GetMessage_MatchesExactTs_AndReturnsNullOnMismatch_Test()
    {
        var mock = new Mock<IConversationsApi>(MockBehavior.Strict);
        mock.Setup(x => x.History("C1", "100.000001", "100.000001", true, 1, false, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationHistoryResponse
            {
                Messages = [new MessageEvent { Ts = "100.000001", Text = "exact" }],
            });
        mock.Setup(x => x.History("C1", "100.000002", "100.000002", true, 1, false, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationHistoryResponse
            {
                Messages = [new MessageEvent { Ts = "100.000009", Text = "neighbor" }],
            });

        var hit = await mock.Object.GetMessage("C1", "100.000001", cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(hit);
        Assert.Equal("exact", hit.Text);

        var miss = await mock.Object.GetMessage("C1", "100.000002", cancellationToken: TestContext.Current.CancellationToken);
        Assert.Null(miss);
    }

    [Fact]
    public async Task GetReply_FetchesChildReplyWhenParentReturnedFirst_Test()
    {
        var mock = new Mock<IConversationsApi>(MockBehavior.Strict);
        mock.Setup(x => x.Replies("C1", "100.000001", "100.000005", "100.000005", true, 2, true, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationMessagesResponse
            {
                Messages =
                [
                    new MessageEvent { Ts = "100.000001", Text = "parent" },
                    new MessageEvent { Ts = "100.000005", Text = "child" },
                ],
            });
        mock.Setup(x => x.Replies("C1", "100.000001", "100.000001", "100.000001", true, 1, false, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationMessagesResponse
            {
                Messages = [new MessageEvent { Ts = "100.000001", Text = "parent" }],
            });

        var child = await mock.Object.GetReply("C1", "100.000001", "100.000005", includeAllMetadata: true, cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(child);
        Assert.Equal("child", child.Text);

        var parent = await mock.Object.GetReply("C1", "100.000001", "100.000001", cancellationToken: TestContext.Current.CancellationToken);
        Assert.NotNull(parent);
        Assert.Equal("parent", parent.Text);
    }

    [Fact]
    public async Task History_And_Replies_RetryAfterJoin_Test()
    {
        var mock = new Mock<IConversationsApi>(MockBehavior.Strict);
        var historyCalls = 0;
        mock.Setup(x => x.History("C1", "1708238382.500000", "1708238380.000000", false, 100, false, null, It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                historyCalls++;
                if (historyCalls == 1)
                    return Task.FromException<ConversationHistoryResponse>(new SlackException(new ErrorResponse { Error = "not_in_channel" }));

                return Task.FromResult(new ConversationHistoryResponse { Messages = [new MessageEvent { Ts = "1708238381.000000" }] });
            });

        var repliesCalls = 0;
        mock.Setup(x => x.Replies("C1", "100.000001", "1708238382.500000", null, false, 10, false, null, It.IsAny<CancellationToken>()))
            .Returns(() =>
            {
                repliesCalls++;
                if (repliesCalls == 1)
                    return Task.FromException<ConversationMessagesResponse>(new SlackException(new ErrorResponse { Error = "not_in_channel" }));

                return Task.FromResult(new ConversationMessagesResponse { Messages = [new MessageEvent { Ts = "100.000002" }] });
            });

        mock.Setup(x => x.Join("C1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationJoinResponse());

        var latest = new DateTimeOffset(2024, 2, 18, 6, 39, 42, TimeSpan.Zero).AddMilliseconds(500);
        var oldest = new DateTimeOffset(2024, 2, 18, 6, 39, 40, TimeSpan.Zero);

        var history = await mock.Object.History("C1", latest: latest, oldest: oldest, retryAfterJoin: true, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(history.Messages);
        Assert.Equal(2, historyCalls);

        var replies = await mock.Object.Replies("C1", "100.000001", latest: latest, retryAfterJoin: true, cancellationToken: TestContext.Current.CancellationToken);
        Assert.Single(replies.Messages);
        Assert.Equal(2, repliesCalls);

        mock.Verify(x => x.Join("C1", It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task LookupByNames_DeduplicatesNames_StopsEarly_AndHandlesNullMetadata_Test()
    {
        var mock = new Mock<IConversationsApi>(MockBehavior.Strict);
        var listCalls = 0;
        mock.Setup(x => x.List(false, 1000, It.IsAny<IEnumerable<ConversationType>>(), null, "T1", It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                listCalls++;
                return new ConversationListResponse
                {
                    Channels =
                    [
                        new Conversation { Id = "C1", Name = "general" },
                        new Conversation { Id = "D1", Name = null },
                    ],
                    ResponseMetadata = new ResponseMetadata { NextCursor = "cursor-page-2" },
                };
            });

        // Duplicate name in input must not force fetching page 2 once "general" is found.
        var found = await mock.Object.LookupByNames(
            ["general", "general"],
            [ConversationType.PublicChannel],
            excludeArchived: false,
            teamId: "T1",
            cancellationToken: TestContext.Current.CancellationToken);

        Assert.Single(found);
        Assert.Equal("C1", found["general"].Id);
        Assert.Equal(1, listCalls);

        // Null ResponseMetadata stops cleanly without NullReferenceException.
        var mockNullMeta = new Mock<IConversationsApi>(MockBehavior.Strict);
        mockNullMeta.Setup(x => x.List(true, 1000, It.IsAny<IEnumerable<ConversationType>>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ConversationListResponse
            {
                Channels = [new Conversation { Id = "C2", Name = "other" }],
                ResponseMetadata = null!,
            });

        var missing = await mockNullMeta.Object.LookupGroup("missing", cancellationToken: TestContext.Current.CancellationToken);
        Assert.Null(missing);
    }

    [Fact]
    public async Task LookupByNames_HonorsCancellationBetweenPages_Test()
    {
        using var cts = new CancellationTokenSource();
        var mock = new Mock<IConversationsApi>(MockBehavior.Strict);
        mock.Setup(x => x.List(true, 1000, It.IsAny<IEnumerable<ConversationType>>(), null, null, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() =>
            {
                cts.Cancel();
                return new ConversationListResponse
                {
                    Channels = [],
                    ResponseMetadata = new ResponseMetadata { NextCursor = "next" },
                };
            });

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            mock.Object.LookupChannels(["missing"], cancellationToken: cts.Token));
    }

    [Fact]
    public async Task InvalidArguments_Throw_Test()
    {
        IConversationsApi nullApi = null!;
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullApi.GetMessage("C1", "1"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullApi.GetReply("C1", "1", "2"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullApi.LookupByName("general", [ConversationType.PublicChannel]));

        var api = new Mock<IConversationsApi>().Object;
        await Assert.ThrowsAsync<ArgumentException>(() => api.GetMessage("", "1"));
        await Assert.ThrowsAsync<ArgumentException>(() => api.GetMessage("C1", ""));
        await Assert.ThrowsAsync<ArgumentException>(() => api.GetReply("C1", "", "2"));
        await Assert.ThrowsAsync<ArgumentException>(() => api.GetReply("C1", "1", ""));
        await Assert.ThrowsAsync<ArgumentException>(() => api.LookupByNames([""], [ConversationType.PublicChannel]));
        await Assert.ThrowsAsync<ArgumentException>(() => api.LookupByNames(["general"], []));
    }
}
