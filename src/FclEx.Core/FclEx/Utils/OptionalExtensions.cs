namespace FclEx.Utils;

public static class OptionalExtensions
{
    [OverloadResolutionPriority(-1)]
    public static Task<Optional<TNext>> Then<T, TNext>(this Task<Optional<T?>> task, Func<T, Optional<TNext>> next)
    {
        return task.Then(m => m.HasValue
            ? next(m.Value)
            : Optional.None<TNext>());
    }

    [OverloadResolutionPriority(-1)]
    public static Task<Optional<TNext>> Then<T, TNext>(this Task<Optional<T?>> task, Func<T, TNext> next)
    {
        return task.Then(m => m.HasValue
            ? new Optional<TNext>(next(m.Value))
            : Optional.None<TNext>());
    }

    [OverloadResolutionPriority(-1)]
    public static Task<Optional<TNext>> Then<T, TNext>(this Task<Optional<T?>> task, Func<T, Task<TNext>> next)
    {
        return task.Then(m => m.HasValue
            ? next(m.Value).Then(x => new Optional<TNext>(x))
            : Task.FromResult(Optional.None<TNext>()));
    }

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

    public static Task<Optional<T?>> OnValue<T>(this Task<Optional<T?>> task, Func<T, Task> action)
    {
        return task.Then(m => m.HasValue
            ? action(m.Value).Then(() => m)
            : Task.FromResult(m));
    }
}
