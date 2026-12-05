namespace FclEx.Caching;

internal sealed class KeyedAsyncLock
{
    private sealed class RefCountedSemaphore
    {
        public readonly SemaphoreSlim Semaphore = new(1, 1);
        public int RefCount = 1;
    }

    private readonly Dictionary<string, RefCountedSemaphore> _locks = new(StringComparer.Ordinal);
#if NET9_0_OR_GREATER
    private readonly Lock _sync = new();
#else
    private readonly object _sync = new();
#endif

    public async Task<IDisposable> AcquireAsync(string key, CancellationToken cancellationToken)
    {
        var entry = IncrementRef(key);
        try
        {
            await entry.Semaphore.WaitAsync(cancellationToken).NoCapture();
            return new Releaser(this, key, entry);
        }
        catch
        {
            DecrementRef(key, entry);
            throw;
        }
    }

    public IDisposable Acquire(string key)
    {
        var entry = IncrementRef(key);
        try
        {
            entry.Semaphore.Wait();
            return new Releaser(this, key, entry);
        }
        catch
        {
            DecrementRef(key, entry);
            throw;
        }
    }

    private RefCountedSemaphore IncrementRef(string key)
    {
        lock (_sync)
        {
            if (_locks.TryGetValue(key, out var entry))
            {
                entry.RefCount++;
                return entry;
            }

            entry = new RefCountedSemaphore();
            _locks[key] = entry;
            return entry;
        }
    }

    private void Release(string key, RefCountedSemaphore entry)
    {
        entry.Semaphore.Release();
        DecrementRef(key, entry);
    }

    private void DecrementRef(string key, RefCountedSemaphore entry)
    {
        var shouldDispose = false;
        lock (_sync)
        {
            entry.RefCount--;
            if (entry.RefCount == 0)
            {
                _locks.Remove(key);
                shouldDispose = true;
            }
        }

        if (shouldDispose)
            entry.Semaphore.Dispose();
    }

    private sealed class Releaser(KeyedAsyncLock owner, string key, RefCountedSemaphore entry) : IDisposable
    {
        private int _disposed;

        public void Dispose()
        {
            if (Interlocked.Exchange(ref _disposed, 1) == 0)
                owner.Release(key, entry);
        }
    }
}
