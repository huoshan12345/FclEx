namespace FclEx.Caching;

/// <summary>
/// Default <see cref="ICacheSerializer"/> implementation backed by <see cref="System.Text.Json.JsonSerializer"/>
/// using <see cref="JsonHelper.DefaultOptions"/> by default.
/// </summary>
public sealed class SystemTextJsonCacheSerializer : ICacheSerializer
{
    private readonly JsonSerializerOptions _options;

    /// <summary>
    /// Gets a shared serializer instance configured with <see cref="JsonHelper.DefaultOptions"/>.
    /// </summary>
    public static SystemTextJsonCacheSerializer Default { get; } = new();

    /// <summary>
    /// Initializes a new <see cref="SystemTextJsonCacheSerializer"/>.
    /// </summary>
    /// <param name="options">Optional <see cref="JsonSerializerOptions"/>; defaults to <see cref="JsonHelper.DefaultOptions"/>.</param>
    public SystemTextJsonCacheSerializer(JsonSerializerOptions? options = null)
    {
        _options = options ?? JsonHelper.DefaultOptions;
    }

    /// <inheritdoc />
    public ReadOnlyMemory<byte> Serialize<T>(T value)
    {
        return JsonSerializer.SerializeToUtf8Bytes(value, _options);
    }

    /// <inheritdoc />
    public ReadOnlyMemory<byte> Serialize(object? obj, Type type)
    {
        Check.NotNull(type);
        return JsonSerializer.SerializeToUtf8Bytes(obj, type, _options);
    }

    /// <inheritdoc />
    public T? Deserialize<T>(ReadOnlyMemory<byte> data)
    {
        return JsonSerializer.Deserialize<T>(data.Span, _options);
    }

    /// <inheritdoc />
    public object? Deserialize(ReadOnlyMemory<byte> data, Type type)
    {
        Check.NotNull(type);
        return JsonSerializer.Deserialize(data.Span, type, _options);
    }
}
