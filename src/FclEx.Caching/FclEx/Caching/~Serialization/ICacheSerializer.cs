namespace FclEx.Caching;

/// <summary>
/// Serializes and deserializes cached values as UTF-8 or binary payloads for backends that require byte storage.
/// </summary>
public interface ICacheSerializer : IMemoryBytesSerializer
{
    /// <summary>
    /// Serializes a strongly typed value into a byte sequence.
    /// </summary>
    /// <typeparam name="T">The declared value type.</typeparam>
    /// <param name="value">The value to serialize.</param>
    /// <returns>The serialized payload.</returns>
    ReadOnlyMemory<byte> Serialize<T>(T value);

    /// <summary>
    /// Deserializes a byte sequence into <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The target value type.</typeparam>
    /// <param name="data">The serialized payload.</param>
    /// <returns>The deserialized value.</returns>
    T? Deserialize<T>(ReadOnlyMemory<byte> data);
}
