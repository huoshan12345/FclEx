namespace FclEx.Extensions;

public class ParallelExtensionsTests
{
    [Fact]
    public async Task ForEachAsync_ProcessesAllItems()
    {
        var items = Enumerable.Range(0, 64).ToArray();
        var seen = new ConcurrentBag<int>();

        await Parallel.ForEachAsync(items, async (item, ct) =>
        {
            await Task.Yield();
            seen.Add(item);
        });

        Assert.Equal(items, seen.OrderBy(x => x).ToArray());
    }

    [Fact]
    public async Task ForEachAsync_WithEmptySource_DoesNotInvokeBody()
    {
        var called = false;

        await Parallel.ForEachAsync(Array.Empty<int>(), (_, _) =>
        {
            called = true;
            return ValueTask.CompletedTask;
        });

        Assert.False(called);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    public async Task ForEachAsync_RespectsMaxDegreeOfParallelism(int maxDegreeOfParallelism)
    {
        var current = 0;
        var peak = 0;
        var processed = 0;
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = maxDegreeOfParallelism,
            CancellationToken = TestContext.Current.CancellationToken,
        };

        await Parallel.ForEachAsync(Enumerable.Range(0, 32), options, async (_, ct) =>
        {
            var active = Interlocked.Increment(ref current);
            int observed;
            do
            {
                observed = Volatile.Read(ref peak);
                if (active <= observed)
                    break;
            }
            while (Interlocked.CompareExchange(ref peak, active, observed) != observed);

            await Task.Delay(5, ct);
            Interlocked.Decrement(ref current);
            Interlocked.Increment(ref processed);
        });

        Assert.Equal(32, processed);
        Assert.InRange(peak, 1, maxDegreeOfParallelism);
    }

    [Fact]
    public async Task ForEachAsync_WithPreCanceledToken_ThrowsWithoutInvokingBody()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();
        var invoked = false;

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Parallel.ForEachAsync(Enumerable.Range(0, 10), cts.Token, (_, _) =>
            {
                invoked = true;
                return ValueTask.CompletedTask;
            }));

        Assert.False(invoked);
    }

    [Fact]
    public async Task ForEachAsync_WhenCanceledDuringExecution_StopsAndThrows()
    {
        using var cts = new CancellationTokenSource();
        var count = 0;
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = 2,
            CancellationToken = cts.Token,
        };

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            Parallel.ForEachAsync(Enumerable.Range(0, 100), options, async (_, ct) =>
            {
                if (Interlocked.Increment(ref count) >= 3)
                    cts.Cancel();

                await Task.Delay(50, ct);
            }));

        Assert.True(count < 100);
    }

    [Fact]
    public async Task ForEachAsync_WhenBodyThrows_PropagatesExceptionAndCancelsOtherWorkers()
    {
        var otherWorkerCanceled = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var options = new ParallelOptions { MaxDegreeOfParallelism = 2 };

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Parallel.ForEachAsync([1, 2], options, async (item, ct) =>
            {
                if (item == 1)
                {
                    await Task.Delay(20, ct);
                    throw new InvalidOperationException("worker failure");
                }

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(10), ct);
                }
                catch (OperationCanceledException)
                {
                    otherWorkerCanceled.TrySetResult(true);
                    throw;
                }
            }));

        Assert.Equal("worker failure", exception.Message);
        Assert.True(await otherWorkerCanceled.Task.WaitAsync(TimeSpan.FromSeconds(2), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task ForEachAsync_UsesConfiguredTaskScheduler()
    {
        var scheduler = new TrackingTaskScheduler();
        var options = new ParallelOptions
        {
            MaxDegreeOfParallelism = 2,
            TaskScheduler = scheduler,
            CancellationToken = TestContext.Current.CancellationToken,
        };

        await Parallel.ForEachAsync(Enumerable.Range(0, 8), options, (_, _) => ValueTask.CompletedTask);

        Assert.True(scheduler.QueuedTaskCount > 0);
    }

    [Fact]
    public async Task ForEachAsync_WhenArgumentsAreNull_ThrowsArgumentNullException()
    {
        IEnumerable<int> nullSource = null!;
        var options = new ParallelOptions();
        Func<int, CancellationToken, ValueTask> body = (_, _) => ValueTask.CompletedTask;

        await Assert.ThrowsAsync<ArgumentNullException>(() => Parallel.ForEachAsync(nullSource, body));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Parallel.ForEachAsync([1], null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Parallel.ForEachAsync(nullSource, CancellationToken.None, body));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Parallel.ForEachAsync([1], CancellationToken.None, null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Parallel.ForEachAsync(nullSource, options, body));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Parallel.ForEachAsync([1], (ParallelOptions)null!, body));
        await Assert.ThrowsAsync<ArgumentNullException>(() => Parallel.ForEachAsync([1], options, null!));
    }

    private sealed class TrackingTaskScheduler : TaskScheduler
    {
        private int _queuedTaskCount;

        public int QueuedTaskCount => Volatile.Read(ref _queuedTaskCount);

        protected override IEnumerable<Task>? GetScheduledTasks() => null;

        protected override void QueueTask(Task task)
        {
            Interlocked.Increment(ref _queuedTaskCount);
            ThreadPool.UnsafeQueueUserWorkItem(_ => TryExecuteTask(task), null);
        }

        protected override bool TryExecuteTaskInline(Task task, bool taskWasPreviouslyQueued) => false;
    }
}
