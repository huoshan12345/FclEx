namespace FclEx.Caching;

/// <summary>
/// Provides factory helpers for creating <see cref="CacheValue{T}"/> instances.
/// </summary>
public static class CacheValue
{
    /// <summary>
    /// Creates a cache hit containing <paramref name="value"/>.
    /// </summary>
    /// <typeparam name="T">The cached value type.</typeparam>
    /// <param name="value">The cached value, which may be <see langword="null"/> when null caching is enabled.</param>
    /// <returns>A <see cref="CacheValue{T}"/> representing a cache hit.</returns>
    public static CacheValue<T> Hit<T>(T value) => CacheValue<T>.Hit(value);

    /// <summary>
    /// Creates a cache miss for <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">The cached value type.</typeparam>
    /// <returns>A <see cref="CacheValue{T}"/> representing a cache miss.</returns>
    public static CacheValue<T> Miss<T>() => CacheValue<T>.Miss;
}

/// <summary>
/// Represents the result of a cache lookup, distinguishing between a cache miss, a hit with a <see langword="null"/>
/// value, and a hit with a non-null value.
/// </summary>
/// <typeparam name="T">The cached value type.</typeparam>
public readonly record struct CacheValue<T>
{
    private readonly T? _value;

    /// <summary>
    /// Gets a <see cref="CacheValue{T}"/> representing a cache miss.
    /// </summary>
    public static CacheValue<T> Miss => default;

    /// <summary>
    /// Gets a <see cref="CacheValue{T}"/> representing a cache hit whose stored value is <see langword="null"/>
    /// (or <see langword="default"/> for value types).
    /// </summary>
    public static CacheValue<T> Null { get; } = new(default, hasValue: true);

    private CacheValue(T? value, bool hasValue)
    {
        _value = value;
        HasValue = hasValue;
    }

    /// <summary>
    /// Creates a <see cref="CacheValue{T}"/> representing a cache hit with <paramref name="value"/>.
    /// </summary>
    /// <param name="value">The cached value.</param>
    /// <returns>A <see cref="CacheValue{T}"/> whose <see cref="HasValue"/> is <see langword="true"/>.</returns>
    public static CacheValue<T> Hit(T value) => new(value, hasValue: true);

    /// <summary>
    /// Gets a value indicating whether the key was found in the cache.
    /// </summary>
    public bool HasValue { get; }

    /// <summary>
    /// Gets a value indicating whether the key was found in the cache and its stored value is <see langword="null"/>.
    /// </summary>
    public bool IsNull => HasValue && _value is null;

    /// <summary>
    /// Gets the cached value when <see cref="HasValue"/> is <see langword="true"/>; otherwise, the default value of <typeparamref name="T"/>.
    /// </summary>
    [MaybeNull]
    public T Value => _value!;

    /// <summary>
    /// Attempts to extract the cached value.
    /// </summary>
    /// <param name="value">When this method returns <see langword="true"/>, contains the cached value; otherwise, the default value of <typeparamref name="T"/>.</param>
    /// <returns><see langword="true"/> if the lookup was a cache hit; otherwise, <see langword="false"/>.</returns>
    public bool TryGetValue([MaybeNullWhen(false)] out T value)
    {
        value = _value!;
        return HasValue;
    }

    /// <summary>
    /// Returns the cached value when <see cref="HasValue"/> is <see langword="true"/>; otherwise, returns <paramref name="defaultValue"/>.
    /// </summary>
    /// <param name="defaultValue">The fallback value returned on a cache miss.</param>
    /// <returns>The cached value or <paramref name="defaultValue"/>.</returns>
    public T GetValueOrDefault(T defaultValue = default!) => HasValue ? _value! : defaultValue;

    /// <inheritdoc />
    public override string ToString()
    {
        if (!HasValue)
            return "<miss>";

        return _value?.ToString() ?? "<null>";
    }
}
