using Moq;
using SlackNet;

namespace FclEx.Slack;

public class ReactionsApiExtensionsTests
{
    [Fact]
    public async Task TryAddToMessage_ReturnsTrueOnSuccess_AndFalseOnAlreadyReacted_Test()
    {
        var mock = new Mock<IReactionsApi>(MockBehavior.Strict);
        mock.Setup(x => x.AddToMessage("thumbsup", "C1", "1.000000", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        mock.Setup(x => x.AddToMessage("smile", "C1", "1.000000", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SlackException(new ErrorResponse { Error = "already_reacted" }));
        mock.Setup(x => x.AddToMessage("boom", "C1", "1.000000", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SlackException(new ErrorResponse { Error = "channel_not_found" }));

        Assert.True(await mock.Object.TryAddToMessage("thumbsup", "C1", "1.000000", TestContext.Current.CancellationToken));
        Assert.False(await mock.Object.TryAddToMessage("smile", "C1", "1.000000", TestContext.Current.CancellationToken));
        var ex = await Assert.ThrowsAsync<SlackException>(() =>
            mock.Object.TryAddToMessage("boom", "C1", "1.000000", TestContext.Current.CancellationToken));
        Assert.Equal("channel_not_found", ex.ErrorCode);
    }

    [Fact]
    public async Task TryRemoveFromMessage_ReturnsTrueOnSuccess_AndFalseOnNoReaction_Test()
    {
        var mock = new Mock<IReactionsApi>(MockBehavior.Strict);
        mock.Setup(x => x.RemoveFromMessage("thumbsup", "C1", "1.000000", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        mock.Setup(x => x.RemoveFromMessage("smile", "C1", "1.000000", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SlackException(new ErrorResponse { Error = "no_reaction" }));
        mock.Setup(x => x.RemoveFromMessage("boom", "C1", "1.000000", It.IsAny<CancellationToken>()))
            .ThrowsAsync(new SlackException(new ErrorResponse { Error = "message_not_found" }));

        Assert.True(await mock.Object.TryRemoveFromMessage("thumbsup", "C1", "1.000000", TestContext.Current.CancellationToken));
        Assert.False(await mock.Object.TryRemoveFromMessage("smile", "C1", "1.000000", TestContext.Current.CancellationToken));
        var ex = await Assert.ThrowsAsync<SlackException>(() =>
            mock.Object.TryRemoveFromMessage("boom", "C1", "1.000000", TestContext.Current.CancellationToken));
        Assert.Equal("message_not_found", ex.ErrorCode);
    }

    [Fact]
    public async Task InvalidArguments_Throw_Test()
    {
        IReactionsApi nullApi = null!;
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullApi.TryAddToMessage("a", "C1", "1"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullApi.TryRemoveFromMessage("a", "C1", "1"));

        var api = new Mock<IReactionsApi>().Object;
        await Assert.ThrowsAsync<ArgumentException>(() => api.TryAddToMessage("", "C1", "1"));
        await Assert.ThrowsAsync<ArgumentException>(() => api.TryAddToMessage("a", "", "1"));
        await Assert.ThrowsAsync<ArgumentException>(() => api.TryAddToMessage("a", "C1", ""));
        await Assert.ThrowsAsync<ArgumentException>(() => api.TryRemoveFromMessage("", "C1", "1"));
        await Assert.ThrowsAsync<ArgumentException>(() => api.TryRemoveFromMessage("a", "", "1"));
        await Assert.ThrowsAsync<ArgumentException>(() => api.TryRemoveFromMessage("a", "C1", ""));
    }
}
