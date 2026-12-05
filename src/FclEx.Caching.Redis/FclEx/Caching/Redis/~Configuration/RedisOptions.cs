namespace FclEx.Caching.Redis;

/// <summary>
/// Configuration options for connecting to Redis and configuring typed Redis collections.
/// </summary>
public sealed class RedisOptions
{
    private readonly List<Action<ConfigurationOptions>> _connectionConfigurators = [];

    /// <summary>
    /// Gets or sets a StackExchange.Redis connection string (for example, <c>"localhost:6379,password=secret"</c>).
    /// Ignored when <see cref="ConfigurationOptions"/> or <see cref="ConnectionFactory"/> is supplied.
    /// </summary>
    public string? Configuration { get; set; }

    /// <summary>
    /// Gets or sets explicit <see cref="StackExchange.Redis.ConfigurationOptions"/> used to establish the Redis connection.
    /// </summary>
    public ConfigurationOptions? ConfigurationOptions { get; set; }

    /// <summary>
    /// Gets or sets an optional factory returning an externally managed <see cref="IConnectionMultiplexer"/>.
    /// When set, the connection provider does not dispose the returned multiplexer unless <see cref="OwnsConnection"/> is <see langword="true"/>.
    /// </summary>
    public Func<IServiceProvider, IConnectionMultiplexer>? ConnectionFactory { get; set; }

    /// <summary>
    /// Gets or sets whether the connection provider should dispose a multiplexer returned by <see cref="ConnectionFactory"/>.
    /// Defaults to <see langword="false"/>. Multiplexers created internally are always disposed by the provider.
    /// </summary>
    public bool OwnsConnection { get; set; }

    /// <summary>
    /// Gets or sets the Redis database index. When set, overrides <see cref="StackExchange.Redis.ConfigurationOptions.DefaultDatabase"/>.
    /// </summary>
    public int? Database { get; set; }

    /// <summary>
    /// Gets or sets an optional Redis-level key prefix applied to every database operation via <c>WithKeyPrefix</c>.
    /// </summary>
    public string? KeyPrefix { get; set; }

    /// <summary>
    /// Gets the list of configurators applied when typed Redis collections are created by <see cref="IRedisManager"/>.
    /// </summary>
    public List<RedisCollectionConfigurator> CollectionConfigurators { get; } = [];

    /// <summary>
    /// Registers a callback to customize the <see cref="StackExchange.Redis.ConfigurationOptions"/> used when creating the Redis connection.
    /// </summary>
    public RedisOptions ConfigureConnection(Action<ConfigurationOptions> configure)
    {
        Check.NotNull(configure);
        _connectionConfigurators.Add(configure);
        return this;
    }

    /// <summary>
    /// Registers a configurator applied when the Redis collection with <paramref name="name"/> is created.
    /// </summary>
    public RedisOptions ConfigureCollection(string name, Action<RedisCollectionOptions> action)
    {
        Check.NotEmpty(name);
        Check.NotNull(action);
        CollectionConfigurators.Add(new RedisCollectionConfigurator(name, action));
        return this;
    }

    /// <summary>
    /// Registers a configurator applied to all Redis collections created by <see cref="IRedisManager"/>.
    /// </summary>
    public RedisOptions ConfigureAllCollections(Action<RedisCollectionOptions> action)
    {
        Check.NotNull(action);
        CollectionConfigurators.Add(new RedisCollectionConfigurator(action));
        return this;
    }

    internal ConfigurationOptions BuildConfigurationOptions()
    {
        var config = ConfigurationOptions is not null
            ? ConfigurationOptions.Clone()
            : !Configuration.IsNullOrWhiteSpace()
                ? ConfigurationOptions.Parse(Configuration)
                : new ConfigurationOptions();

        foreach (var configurator in _connectionConfigurators)
            configurator(config);

        if (Database is { } db)
            config.DefaultDatabase = db;

        return config;
    }
}
