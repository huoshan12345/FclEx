namespace FclEx.Utils;

public class OptionalExtensionsTests
{
    [Fact]
    public async Task Then_WithOptionalSelector_WhenHasValue_TransformsValue()
    {
        var source = Task.FromResult<Optional<string?>>("42");

        var result = await source.Then(x => Optional.Some(int.Parse(x)));

        Assert.True(result.HasValue);
        Assert.Equal(42, result.Value);
    }

    [Fact]
    public async Task Then_WithOptionalSelector_WhenSelectorReturnsNone_ReturnsNone()
    {
        var source = Task.FromResult<Optional<string?>>("42");

        var result = await source.Then(_ => Optional.None<int>());

        Assert.False(result.HasValue);
    }

    [Fact]
    public async Task Then_WithOptionalSelector_WhenSourceIsNone_SkipsSelectorAndReturnsNone()
    {
        var invoked = false;
        var source = Task.FromResult(Optional.None<string?>());

        var result = await source.Then(_ =>
        {
            invoked = true;
            return Optional.Some(1);
        });

        Assert.False(invoked);
        Assert.False(result.HasValue);
    }

    [Fact]
    public async Task Then_WithValueSelector_WhenHasValue_WrapsReturnedValue()
    {
        var source = Task.FromResult<Optional<string?>>("hello");

        var result = await source.Then(x => x.Length);

        Assert.True(result.HasValue);
        Assert.Equal(5, result.Value);
    }

    [Fact]
    public async Task Then_WithValueSelector_WhenSelectorReturnsNull_ReturnsNone()
    {
        var source = Task.FromResult<Optional<string?>>("hello");
        Func<string, string?> selector = _ => null;

        var result = await source.Then(selector);

        Assert.False(result.HasValue);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task Then_WithValueSelector_WhenSourceIsNone_SkipsSelectorAndReturnsNone()
    {
        var invoked = false;
        var source = Task.FromResult(Optional.None<string?>());

        var result = await source.Then(x =>
        {
            invoked = true;
            return x.Length;
        });

        Assert.False(invoked);
        Assert.False(result.HasValue);
    }

    [Fact]
    public async Task Then_WithAsyncSelector_WhenHasValue_AwaitsAndWrapsValue()
    {
        var source = Task.FromResult<Optional<string?>>("abc");

        var result = await source.Then(async x =>
        {
            await Task.Yield();
            return x.ToUpperInvariant();
        });

        Assert.True(result.HasValue);
        Assert.Equal("ABC", result.Value);
    }

    [Fact]
    public async Task Then_WithAsyncSelector_WhenSelectorReturnsNull_ReturnsNone()
    {
        var source = Task.FromResult<Optional<string?>>("abc");

        var result = await source.Then<string, string?>(async _ =>
        {
            await Task.Yield();
            return null;
        });

        Assert.False(result.HasValue);
        Assert.Null(result.Value);
    }

    [Fact]
    public async Task Then_WithAsyncSelector_WhenSourceIsNone_SkipsSelectorAndReturnsNone()
    {
        var invoked = false;
        var source = Task.FromResult(Optional.None<string?>());

        var result = await source.Then(async x =>
        {
            invoked = true;
            await Task.Yield();
            return x.Length;
        });

        Assert.False(invoked);
        Assert.False(result.HasValue);
    }

    [Fact]
    public async Task OnValue_WithSyncAction_WhenHasValue_InvokesActionAndReturnsOriginalOptional()
    {
        string? observed = null;
        var source = Task.FromResult<Optional<string?>>("item");

        var result = await source.OnValue(x => observed = x);

        Assert.Equal("item", observed);
        Assert.True(result.HasValue);
        Assert.Equal("item", result.Value);
    }

    [Fact]
    public async Task OnValue_WithSyncAction_WhenSourceIsNone_SkipsActionAndReturnsNone()
    {
        var invoked = false;
        var source = Task.FromResult(Optional.None<string?>());

        var result = await source.OnValue(_ => invoked = true);

        Assert.False(invoked);
        Assert.False(result.HasValue);
    }

    [Fact]
    public async Task OnValue_WithAsyncAction_WhenHasValue_AwaitsActionAndReturnsOriginalOptional()
    {
        string? observed = null;
        var source = Task.FromResult<Optional<string?>>("item");

        var result = await source.OnValue(async x =>
        {
            await Task.Yield();
            observed = x;
        });

        Assert.Equal("item", observed);
        Assert.True(result.HasValue);
        Assert.Equal("item", result.Value);
    }

    [Fact]
    public async Task OnValue_WithAsyncAction_WhenSourceIsNone_SkipsActionAndReturnsNone()
    {
        var invoked = false;
        var source = Task.FromResult(Optional.None<string?>());

        var result = await source.OnValue(async _ =>
        {
            invoked = true;
            await Task.Yield();
        });

        Assert.False(invoked);
        Assert.False(result.HasValue);
    }

    [Fact]
    public async Task Chaining_OnValueAndThen_FlowsValueThroughPipeline()
    {
        var steps = new List<string>();
        var source = Task.FromResult<Optional<string?>>("hello");

        var result = await source
            .OnValue(x => steps.Add($"sync:{x}"))
            .OnValue(async x =>
            {
                await Task.Yield();
                steps.Add($"async:{x}");
            })
            .Then(x => x.ToUpperInvariant());

        Assert.Equal(["sync:hello", "async:hello"], steps);
        Assert.True(result.HasValue);
        Assert.Equal("HELLO", result.Value);
    }

    [Fact]
    public async Task Methods_WhenSourceTaskFaults_PropagateExceptionWithoutInvokingCallbacks()
    {
        var invoked = false;
        var faulted = Task.FromException<Optional<string?>>(new InvalidOperationException("source failed"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => faulted.Then(x =>
        {
            invoked = true;
            return x.Length;
        }));
        await Assert.ThrowsAsync<InvalidOperationException>(() => faulted.OnValue(_ => invoked = true));
        await Assert.ThrowsAsync<InvalidOperationException>(() => faulted.OnValue(async _ =>
        {
            invoked = true;
            await Task.Yield();
        }));

        Assert.False(invoked);
    }

    [Fact]
    public async Task Methods_WhenTaskIsNull_ThrowArgumentNullException()
    {
        Task<Optional<string?>> nullTask = null!;

        await Assert.ThrowsAsync<ArgumentNullException>(() => nullTask.Then(x => Optional.Some(x.Length)));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullTask.Then(x => x.Length));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullTask.Then(x => Task.FromResult(x.Length)));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullTask.OnValue(_ => { }));
        await Assert.ThrowsAsync<ArgumentNullException>(() => nullTask.OnValue(_ => Task.CompletedTask));
    }
}
