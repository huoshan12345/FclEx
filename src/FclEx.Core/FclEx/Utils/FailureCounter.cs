namespace FclEx.Utils;

/// <summary>
/// Tracks consecutive failure counts per key. Thread-safe.
/// </summary>
public class FailureCounter
#if NET6_0_OR_GREATER
    : IFromString<FailureCounter>
#endif
{

    private readonly
#if NET9_0_OR_GREATER
        Lock
#else
        object
#endif
    _lock = new();

    private readonly Dictionary<string, int> _counts;

    public FailureCounter(
        IDictionary<string, int>? counts = null,
        IEqualityComparer<string>? comparer = null)
    {
        _counts = counts is null
            ? new Dictionary<string, int>(comparer)
            : new Dictionary<string, int>(counts, comparer);
    }

    /// <summary>Number of keys currently tracked (i.e. with at least one recorded failure).</summary>
    public int Count
    {
        get
        {
            lock (_lock)
                return _counts.Count;
        }
    }

    /// <summary>Returns the current consecutive failure count for the key, or 0 if none.</summary>
    public int GetCount(string key)
    {
        lock (_lock)
            return _counts.Get(key);
    }

    /// <summary>Records a failure for the key and returns the updated consecutive failure count.</summary>
    public int RecordFailure(string key)
    {
        lock (_lock)
            return IncrementUnsafe(key);
    }

    /// <summary>Records a success for the key, clearing its failure count.</summary>
    public void RecordSuccess(string key)
    {
        lock (_lock)
            _counts.Remove(key);
    }

    /// <summary>
    /// Records the outcome of one round atomically: every key in <paramref name="failedKeys"/> has its
    /// failure count incremented (duplicates are counted once), and every tracked key
    /// that is absent from the list is considered recovered and has its count cleared.
    /// </summary>
    public void RecordRound(IEnumerable<string> failedKeys)
    {
        // Materialize outside the lock so a slow or lazy enumerable never blocks other threads.
        // The comparer is immutable, so reading it without the lock is safe.
        // ReSharper disable once InconsistentlySynchronizedField
        var failed = failedKeys.ToHashSet(_counts.Comparer);

        lock (_lock)
        {
            foreach (var key in _counts.Keys.Where(k => !failed.Contains(k)).ToList())
                _counts.Remove(key);

            foreach (var key in failed)
                IncrementUnsafe(key);
        }
    }

    /// <summary>
    /// Atomically removes and returns all keys whose failure count has reached <paramref name="limit"/>.
    /// </summary>
    public List<string> PopExhausted(int limit)
    {
        lock (_lock)
        {
            var exhausted = _counts
                .Where(p => p.Value >= limit)
                .Select(p => p.Key)
                .ToList();

            foreach (var key in exhausted)
                _counts.Remove(key);

            return exhausted;
        }
    }

    public override string ToString()
    {
        Dictionary<string, int> snapshot;

        lock (_lock)
            snapshot = new Dictionary<string, int>(_counts);

        return snapshot.ToJson(); // serialize outside the lock
    }

    public static FailureCounter? FromString(string? str)
    {
        if (str.IsNullOrEmpty())
            return null;

        try
        {
            var dict = str.FromJson<Dictionary<string, int>>();
            return dict is null ? null : new FailureCounter(dict);
        }
        catch (JsonException)
        {
            // Corrupted persisted data: treat as no record rather than crashing the job.
            return null;
        }
    }

    // Caller must hold _lock.
    private int IncrementUnsafe(string key)
        => _counts[key] = _counts.Get(key) + 1;
}