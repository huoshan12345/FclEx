namespace FclEx.Utils;

/// <summary>
/// Asynchronous continuation helpers for tasks that produce <see cref="Optional{T}"/> values.
/// </summary>
public static class OptionalExtensions
{
    /// <summary>
    /// Transforms the value inside a completed <see cref="Optional{T}"/> into another <see cref="Optional{T}"/>,
    /// propagating an empty optional without invoking <paramref name="next"/>.
    /// </summary>
    /// <typeparam name="T">The unwrapped input value type.</typeparam>
    /// <typeparam name="TNext">The unwrapped output value type.</typeparam>
    /// <param name="task">The source task producing an optional value.</param>
    /// <param name="next">The transformation invoked with the non-null value when <see cref="Optional{T}.HasValue"/> is <see langword="true"/>.</param>
    /// <returns>A task producing the transformed optional, or <see cref="Optional.None{T}"/> when the source has no value.</returns>
    /// <remarks>
    /// Uses lower overload resolution priority so <c>TaskExtensions.Then</c> remains preferred when a callback operates directly on the <see cref="Optional{T}"/> wrapper.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static Task<Optional<TNext>> Then<T, TNext>(this Task<Optional<T?>> task, Func<T, Optional<TNext>> next)
    {
        return task.Then(m => m.HasValue
            ? next(m.Value)
            : Optional.None<TNext>());
    }

    /// <summary>
    /// Transforms the value inside a completed <see cref="Optional{T}"/> and wraps the result in a new <see cref="Optional{T}"/>,
    /// propagating an empty optional without invoking <paramref name="next"/>.
    /// </summary>
    /// <typeparam name="T">The unwrapped input value type.</typeparam>
    /// <typeparam name="TNext">The unwrapped output value type.</typeparam>
    /// <param name="task">The source task producing an optional value.</param>
    /// <param name="next">The transformation invoked with the non-null value when <see cref="Optional{T}.HasValue"/> is <see langword="true"/>. Returning <see langword="null"/> produces an empty optional.</param>
    /// <returns>A task producing the wrapped result, or <see cref="Optional.None{T}"/> when the source has no value or <paramref name="next"/> returns <see langword="null"/>.</returns>
    /// <remarks>
    /// Uses lower overload resolution priority so <c>TaskExtensions.Then</c> remains preferred when a callback operates directly on the <see cref="Optional{T}"/> wrapper.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static Task<Optional<TNext>> Then<T, TNext>(this Task<Optional<T?>> task, Func<T, TNext> next)
    {
        return task.Then(m => m.HasValue
            ? new Optional<TNext>(next(m.Value))
            : Optional.None<TNext>());
    }

    /// <summary>
    /// Asynchronously transforms the value inside a completed <see cref="Optional{T}"/> and wraps the result in a new <see cref="Optional{T}"/>,
    /// propagating an empty optional without invoking <paramref name="next"/>.
    /// </summary>
    /// <typeparam name="T">The unwrapped input value type.</typeparam>
    /// <typeparam name="TNext">The unwrapped output value type.</typeparam>
    /// <param name="task">The source task producing an optional value.</param>
    /// <param name="next">The asynchronous transformation invoked with the non-null value when <see cref="Optional{T}.HasValue"/> is <see langword="true"/>. Producing <see langword="null"/> yields an empty optional.</param>
    /// <returns>A task producing the wrapped result, or <see cref="Optional.None{T}"/> when the source has no value or <paramref name="next"/> produces <see langword="null"/>.</returns>
    /// <remarks>
    /// Uses lower overload resolution priority so <c>TaskExtensions.Then</c> remains preferred when a callback operates directly on the <see cref="Optional{T}"/> wrapper.
    /// </remarks>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <see langword="null"/>.</exception>
    [OverloadResolutionPriority(-1)]
    public static Task<Optional<TNext>> Then<T, TNext>(this Task<Optional<T?>> task, Func<T, Task<TNext>> next)
    {
        return task.Then(m => m.HasValue
            ? next(m.Value).Then(x => new Optional<TNext>(x))
            : Task.FromResult(Optional.None<TNext>()));
    }

    /// <summary>
    /// Runs a side-effect callback when the completed <see cref="Optional{T}"/> contains a value and returns the original optional unchanged.
    /// </summary>
    /// <typeparam name="T">The unwrapped value type.</typeparam>
    /// <param name="task">The source task producing an optional value.</param>
    /// <param name="action">The callback invoked with the non-null value when <see cref="Optional{T}.HasValue"/> is <see langword="true"/>.</param>
    /// <returns>A task producing the original optional value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <see langword="null"/>.</exception>
    public static Task<Optional<T?>> OnValue<T>(this Task<Optional<T?>> task, Action<T> action)
    {
        return task.Then(m =>
        {
            if (m.HasValue)
            {
                action(m.Value);
            }
            return m;
        });
    }

    /// <summary>
    /// Runs an asynchronous side-effect callback when the completed <see cref="Optional{T}"/> contains a value and returns the original optional unchanged.
    /// </summary>
    /// <typeparam name="T">The unwrapped value type.</typeparam>
    /// <param name="task">The source task producing an optional value.</param>
    /// <param name="action">The asynchronous callback invoked with the non-null value when <see cref="Optional{T}.HasValue"/> is <see langword="true"/>.</param>
    /// <returns>A task that completes after <paramref name="action"/> finishes and produces the original optional value.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="task"/> is <see langword="null"/>.</exception>
    public static Task<Optional<T?>> OnValue<T>(this Task<Optional<T?>> task, Func<T, Task> action)
    {
        return task.Then(m => m.HasValue
            ? action(m.Value).Then(() => m)
            : Task.FromResult(m));
    }
}
