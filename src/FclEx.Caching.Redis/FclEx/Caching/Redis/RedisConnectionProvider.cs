namespace FclEx.Caching.Redis;

/// <summary>
/// Default <see cref="IRedisConnectionProvider"/> managing lazy thread-safe connection establishment and disposal.
/// </summary>
public sealed class RedisConnectionProvider : IRedisConnectionProvider
{
    private readonly RedisOptions _options;
    private readonly IServiceProvider? _serviceProvider;
    private readonly AsyncLock _connectLock = new();
    private readonly ConfigurationOptions? _configurationOptions;
    private volatile IConnectionMultiplexer? _connection;
    private bool _ownsConnection;
    private int _disposed;

    /// <inheritdoc />
    public ConfigurationOptions? ConfigurationOptions => _configurationOptions;

    /// <inheritdoc />
    public string? KeyPrefix => _options.KeyPrefix;

    /// <summary>
    /// Initializes a new <see cref="RedisConnectionProvider"/> from <see cref="IOptions{TOptions}"/>.
    /// </summary>
    public RedisConnectionProvider(IOptions<RedisOptions> options, IServiceProvider? serviceProvider = null)
        : this(Check.NotNull(options).Value, serviceProvider)
    {
    }

    /// <summary>
    /// Initializes a new <see cref="RedisConnectionProvider"/> from explicit <see cref="RedisOptions"/>.
    /// </summary>
    public RedisConnectionProvider(RedisOptions options, IServiceProvider? serviceProvider = null)
    {
        _options = Check.NotNull(options);
        _serviceProvider = serviceProvider;
        _configurationOptions = _options.ConnectionFactory is null
            ? _options.BuildConfigurationOptions()
            : null;
    }

    /// <inheritdoc />
    public Task<IConnectionMultiplexer> GetConnectionAsync(CancellationToken cancellationToken = default)
    {
        ThrowIfDisposed();
        cancellationToken.ThrowIfCancellationRequested();

        var existing = _connection;
        return existing is not null
            ? Task.FromResult(existing)
            : ConnectCoreAsync(cancellationToken);
    }

    /// <inheritdoc />
    public async Task<IDatabase> GetDatabaseAsync(int? database = null, CancellationToken cancellationToken = default)
    {
        var db = await GetRawDatabaseAsync(database, cancellationToken).NoCapture();
        if (!_options.KeyPrefix.IsNullOrEmpty())
            db = db.WithKeyPrefix(_options.KeyPrefix);

        return db;
    }

    internal async Task<IDatabase> GetRawDatabaseAsync(int? database = null, CancellationToken cancellationToken = default)
    {
        var connection = await GetConnectionAsync(cancellationToken).NoCapture();
        var dbIndex = database ?? _options.Database ?? _configurationOptions?.DefaultDatabase ?? -1;
        return connection.GetDatabase(dbIndex);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<IServer>> GetMasterServersAsync(CancellationToken cancellationToken = default)
    {
        var connection = await GetConnectionAsync(cancellationToken).NoCapture();
        var masters = new List<IServer>();

        foreach (var endpoint in connection.GetEndPoints())
        {
            var server = connection.GetServer(endpoint);
            if (!server.IsConnected)
                continue;

            if (server.ServerType == ServerType.Cluster)
            {
                var clusterConfig = server.ClusterConfiguration;
                if (clusterConfig is not null)
                {
                    foreach (var node in clusterConfig.Nodes)
                    {
                        if (!node.IsReplica && node.EndPoint is not null)
                            masters.Add(connection.GetServer(node.EndPoint));
                    }
                    break;
                }
            }

            if (!server.IsReplica)
                masters.Add(server);
        }

        return masters;
    }

    private async Task<IConnectionMultiplexer> ConnectCoreAsync(CancellationToken cancellationToken)
    {
        using (await _connectLock.AcquireAsync(cancellationToken).ConfigureAwait(false))
        {
            ThrowIfDisposed();

            if (_connection is { } existing)
                return existing;

            if (_options.ConnectionFactory is { } factory)
            {
                if (_serviceProvider is null)
                    throw new InvalidOperationException("An IServiceProvider is required when RedisOptions.ConnectionFactory is configured.");

                var created = factory(_serviceProvider)
                    ?? throw new InvalidOperationException("RedisOptions.ConnectionFactory returned null.");
                _ownsConnection = _options.OwnsConnection;
                _connection = created;
                return created;
            }

            var connectTask = ConnectionMultiplexer.ConnectAsync(_configurationOptions!);
            ConnectionMultiplexer multiplexer;
            try
            {
                multiplexer = cancellationToken.CanBeCanceled
                    ? await connectTask.WaitAsync(cancellationToken).NoCapture()
                    : await connectTask.NoCapture();
            }
            catch
            {
                ObserveAndDisposeLateConnection(connectTask);
                throw;
            }

            _ownsConnection = true;
            _connection = multiplexer;
            return multiplexer;
        }
    }

    private static void ObserveAndDisposeLateConnection(Task<ConnectionMultiplexer> connectTask)
    {
        _ = connectTask.ContinueWith(
            static t =>
            {
                if (t.Status == TaskStatus.RanToCompletion)
                    t.Result.Dispose();
                else
                    _ = t.Exception;
            },
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        var conn = Interlocked.Exchange(ref _connection, null);
        if (_ownsConnection)
            conn?.Dispose();
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        if (Interlocked.Exchange(ref _disposed, 1) != 0)
            return;

        var conn = Interlocked.Exchange(ref _connection, null);
        if (_ownsConnection && conn is not null)
            await conn.DisposeAsync().ConfigureAwait(false);
    }

    private void ThrowIfDisposed()
    {
        if (Volatile.Read(ref _disposed) != 0)
            throw new ObjectDisposedException(nameof(RedisConnectionProvider));
    }
}
