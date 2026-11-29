namespace FclEx.Utils;

public class FailureCounterTests
{
    [Fact]
    public void FailuresAreIndependentAndSuccessClearsOnlyItsKey()
    {
        var counter = new FailureCounter();
        Assert.Equal(0, counter.Count);
        Assert.Equal(0, counter.GetCount("missing"));
        Assert.Equal(1, counter.RecordFailure("alice"));
        Assert.Equal(2, counter.RecordFailure("alice"));
        counter.RecordFailure("bob");
        Assert.Equal(2, counter.Count);

        counter.RecordSuccess("alice");
        counter.RecordSuccess("missing");
        Assert.Equal(0, counter.GetCount("alice"));
        Assert.Equal(1, counter.GetCount("bob"));
        Assert.Equal(1, counter.Count);
        Assert.Equal(1, counter.RecordFailure("alice"));
    }

    [Fact]
    public void ConstructorCopiesCountsAndUsesTheSuppliedComparer()
    {
        var counts = new Dictionary<string, int> { ["Alice"] = 2 };
        var counter = new FailureCounter(counts, StringComparer.OrdinalIgnoreCase);
        counts["Alice"] = 99;

        Assert.Equal(3, counter.RecordFailure("ALICE"));
        Assert.Equal(1, counter.Count);
        counter.RecordSuccess("alice");
        Assert.Equal(0, counter.Count);
    }

    [Fact]
    public void DefaultComparerKeepsDifferentCasingSeparate()
    {
        var counter = new FailureCounter();
        counter.RecordFailure("Alice");
        counter.RecordFailure("alice");
        Assert.Equal(2, counter.Count);
    }

    [Fact]
    public void RoundDeduplicatesFailuresAndClearsRecoveredKeys()
    {
        var counter = new FailureCounter(comparer: StringComparer.OrdinalIgnoreCase);
        counter.RecordRound(["Alice", "alice", "bob"]);
        Assert.Equal(1, counter.GetCount("ALICE"));
        Assert.Equal(2, counter.Count);

        counter.RecordRound(["ALICE", "carol", "carol"]);
        Assert.Equal(2, counter.GetCount("alice"));
        Assert.Equal(0, counter.GetCount("bob"));
        Assert.Equal(1, counter.GetCount("carol"));
        Assert.Equal(2, counter.Count);

        counter.RecordRound([]);
        Assert.Equal(0, counter.Count);
    }

    [Fact]
    public void PopExhaustedIncludesTheLimitAndRemovesReturnedKeys()
    {
        var counter = new FailureCounter(new Dictionary<string, int>
        {
            ["below"] = 1, ["at"] = 2, ["above"] = 3
        });
        Assert.Equal(["above", "at"], counter.PopExhausted(2).OrderByOrdinal(x => x).ToArray());
        Assert.Equal(1, counter.Count);
        Assert.Equal(1, counter.GetCount("below"));
        Assert.Empty(counter.PopExhausted(2));
        Assert.Equal(1, counter.RecordFailure("at"));
    }

    [Fact]
    public void PopExhausted_WhenNoKeyReachesLimit_LeavesCounterUnchanged()
    {
        var counter = new FailureCounter(new Dictionary<string, int> { ["a"] = 1, ["b"] = 2 });

        Assert.Empty(counter.PopExhausted(3));
        Assert.Equal(2, counter.Count);
        Assert.Equal(1, counter.GetCount("a"));
        Assert.Equal(2, counter.GetCount("b"));
    }

    [Fact]
    public void ToString_WhenEmpty_ReturnsEmptyJsonObject()
    {
        Assert.Equal("{}", new FailureCounter().ToString());
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    [InlineData(" ")]
    [InlineData("invalid")]
    [InlineData("{\"alice\":\"bad\"}")]
    [InlineData("[]")]
    public void FromStringReturnsNullForMissingOrCorruptedData(string? value)
    {
        Assert.Null(FailureCounter.FromString(value));
    }

    [Fact]
    public void SerializationRestoresCountsAndCreatesAnIndependentCounter()
    {
        var original = new FailureCounter(new Dictionary<string, int> { ["用户"] = 3 });
        var restored = Assert.IsType<FailureCounter>(FailureCounter.FromString(original.ToString()));
        Assert.Equal(3, restored.GetCount("用户"));
        restored.RecordSuccess("用户");
        Assert.Equal(3, original.GetCount("用户"));
        Assert.Equal(0, Assert.IsType<FailureCounter>(FailureCounter.FromString("{}")).Count);
    }

    [Fact]
    public void FailedRoundEnumerationDoesNotPartiallyChangeTheCounter()
    {
        var counter = new FailureCounter(new Dictionary<string, int> { ["existing"] = 2 });
        Assert.Throws<InvalidOperationException>(() => counter.RecordRound(FailedKeys()));
        Assert.Equal(2, counter.GetCount("existing"));
        Assert.Equal(0, counter.GetCount("new"));
        Assert.Equal(1, counter.Count);

        static IEnumerable<string> FailedKeys()
        {
            yield return "new";
            throw new InvalidOperationException("Enumeration failed");
        }
    }

    [Fact]
    public async Task ConcurrentFailuresDoNotLoseIncrements()
    {
        var counter = new FailureCounter();
        await Parallel.ForEachAsync(Enumerable.Range(0, 1000),
            TestContext.Current.CancellationToken, (_, _) =>
            {
                counter.RecordFailure("shared");
                return ValueTask.CompletedTask;
            });
        Assert.Equal(1000, counter.GetCount("shared"));
        Assert.Equal(1, counter.Count);
    }
}
