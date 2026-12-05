using System.Text.Json;

namespace FclEx.Caching.Redis;

/// <summary>
/// <see cref="ICacheBackplane"/> implementation using Redis Pub/Sub via <see cref="StackExchange.Redis.ISubscriber"/>.
/// </summary>
public sealed class RedisCacheBackplane : ICacheBackplane
{
    /// <summary>
    /// The default Redis Pub/Sub channel name used for cache invalidation broadcasts.
    /// </summary>
    public const string DefaultChannelName = "fclex:caching:invalidation";

    private readonly IRedisConnectionProvider _connectionProvider;
    private readonly RedisChannel _channel;
    private readonly AsyncLock _subscribeLock = new();
    private readonly List<ChannelMessageQueue> _queues = [];
    private int _disposed;

    /// <summary>
    /// Gets the resolved Redis Pub/Sub channel name used by this backplane.
    /// </summary>
    public string ChannelName { get; }

    /// <summary>
    /// Initializes a new <see cref="RedisCacheBackplane"/>.
    /// </summary>
    /// <param name="connectionProvider">The Redis connection provider.</param>
    /// <param name="channelName">
    /// Optional explicit Pub/Sub channel name. When <see langword="null"/> or empty, defaults to
    /// <see cref="DefaultChannelName"/> (prefixed with <see cref="IRedisConnectionProvider.KeyPrefix"/> if set).
    /// </param>
    public RedisCacheBackplane(IRedisConnectionProvider connectionProvider, string? channelName = null)
    {
        _connectionProvider = Check.NotNull(connectionProvider);
        ChannelName = !channelName.IsNullOrWhiteSpace()
            ? channelName
            : (_connectionProvider.KeyPrefix ?? string.Empty) + DefaultChannelName;
        _channel = RedisChannel.Literal(ChannelName);
    }

    /// <inheritdoc />
    public async Task SubscribeAsync(Func<CacheInvalidationMessage, Task> handler, CancellationToken cancellationToken = default)
    {
        Check.NotNull(handler);
        ThrowIfDisposed();

        using (await _subscribeLock.AcquireAsync(cancellationToken).ConfigureAwait(false))
        {
            ThrowIfDisposed();

            var connection = await _connectionProvider.GetConnectionAsync(cancellationToken).NoCapture();
            var subscriber = connection.GetSubscriber();
            var queue = await AwaitAsync(subscriber.SubscribeAsync(_channel), cancellationToken).NoCapture();

            queue.OnMessage(async channelMessage =>
            {
                if (Volatile.Read(ref _disposed) != 0)
                    return;

                try
                {
                    if (channelMessage.Message.IsNullOrEmpty)
                        return;

                    var bytes = (ReadOnlyMemory<byte>)channelMessage.Message;
                    var message = JsonSerializer.Deserialize<CacheInvalidationMessage>(bytes.Span);
                    if (message is not null)
                        await handler(message).NoCapture();
                }
                catch
                {
                    // Best-effort invalidation: ignore malformed messages or transient handler errors.
                }
            });

            _queues.Add(queue);
        }
    }

    /// <inheritdoc />
    public async Task PublishAsync(CacheInvalidationMessage message, CancellationToken cancellationToken = default)
    {
        Check.NotNull(message);
        ThrowIfDisposed();

        var connection = await _connectionProvider.GetConnectionAsync(cancellationToken).NoCapture();
        var subscriber = connection.GetSubscriber();
        RedisValue payload = JsonSerializer.SerializeToUtf8Bytes(message);
        await AwaitAsync(subscriber.PublishAsync(_channel, payload), cancellationToken).NoCapture();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        ChannelMessageQueue[] queues;
        using (_subscribeLock.Acquire())
        {
            queues = _queues.ToArray();
            _queues.Clear();
        }

        foreach (var queue in queues)
        {
            try
            {
                queue.Unsubscribe();
            }
            catch
            {
                // Ignore errors during shutdown.
            }
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        ChannelMessageQueue[] queues;
        using (await _subscribeLock.AcquireAsync().ConfigureAwait(false))
        {
            queues = _queues.ToArray();
            _queues.Clear();
        }

        foreach (var queue in queues)
        {
            try
            {
                await queue.UnsubscribeAsync().NoCapture();
            }
            catch
            {
                // Ignore errors during shutdown.
            }
        }
    }

    private static Task<TResult> AwaitAsync<TResult>(Task<TResult> task, CancellationToken cancellationToken)
        => cancellationToken.CanBeCanceled ? task.WaitAsync(cancellationToken) : task;

    private void ThrowIfDisposed()
    {
        if (Volatile.Read(ref _disposed) != 0)
            throw new ObjectDisposedException(nameof(RedisCacheBackplane));
    }
}
