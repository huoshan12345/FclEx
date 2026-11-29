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

    /// <summary>
    /// Initializes a new <see cref="FailureCounter"/>, optionally seeded with existing failure counts and a key comparer.
    /// </summary>
    /// <param name="counts">Optional initial counts to copy into the counter; later changes to the supplied dictionary do not affect this instance.</param>
    /// <param name="comparer">Optional comparer used to match keys. When <see langword="null"/>, <see cref="EqualityComparer{T}.Default"/> is used.</param>
    public FailureCounter(
        IDictionary<string, int>? counts = null,
        IEqualityComparer<string>? comparer = null)
    {
        _counts = counts is null
            ? new Dictionary<string, int>(comparer)
            : new Dictionary<string, int>(counts, comparer);
    }

    /// <summary>
    /// Gets the number of keys currently tracked with a recorded failure count.
    /// </summary>
    public int Count
    {
        get
        {
            lock (_lock)
                return _counts.Count;
        }
    }

    /// <summary>
    /// Returns the current consecutive failure count for <paramref name="key"/>, or 0 if the key is not tracked.
    /// </summary>
    /// <param name="key">The key to look up.</param>
    /// <returns>The consecutive failure count for <paramref name="key"/>, or 0.</returns>
    public int GetCount(string key)
    {
        lock (_lock)
            return _counts.Get(key);
    }

    /// <summary>
    /// Increments the consecutive failure count for <paramref name="key"/> by 1 and returns the updated count.
    /// </summary>
    /// <param name="key">The key that failed.</param>
    /// <returns>The updated consecutive failure count for <paramref name="key"/>.</returns>
    public int RecordFailure(string key)
    {
        lock (_lock)
            return IncrementUnsafe(key);
    }

    /// <summary>
    /// Clears the failure count for <paramref name="key"/>, removing it from the counter if present.
    /// </summary>
    /// <param name="key">The key that succeeded.</param>
    public void RecordSuccess(string key)
    {
        lock (_lock)
            _counts.Remove(key);
    }

    /// <summary>
    /// Records the outcome of one round atomically: every key in <paramref name="failedKeys"/> has its
    /// failure count incremented (duplicates are counted once), and every tracked key
    /// that is absent from the sequence is considered recovered and has its count cleared.
    /// </summary>
    /// <param name="failedKeys">The keys that failed during this round. Materialized before updating state so an enumeration failure leaves the counter unchanged.</param>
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
    /// Atomically removes and returns all tracked keys whose consecutive failure count is greater than or equal to <paramref name="limit"/>.
    /// </summary>
    /// <param name="limit">The inclusive failure-count threshold.</param>
    /// <returns>A list of keys removed from the counter.</returns>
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

    /// <summary>
    /// Serializes a point-in-time snapshot of all tracked failure counts as a JSON object.
    /// </summary>
    /// <returns>A JSON object mapping each tracked key to its failure count (or <c>{}</c> when empty).</returns>
    public override string ToString()
    {
        Dictionary<string, int> snapshot;

        lock (_lock)
            snapshot = new Dictionary<string, int>(_counts);

        return snapshot.ToJson(); // serialize outside the lock
    }

    /// <summary>
    /// Restores a <see cref="FailureCounter"/> from a JSON object produced by <see cref="ToString"/>.
    /// </summary>
    /// <param name="str">The JSON string to parse.</param>
    /// <returns>
    /// A new <see cref="FailureCounter"/> initialized with the parsed counts (using the default key comparer),
    /// or <see langword="null"/> when <paramref name="str"/> is <see langword="null"/>, empty, invalid JSON, or does not represent a key-count object.
    /// </returns>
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