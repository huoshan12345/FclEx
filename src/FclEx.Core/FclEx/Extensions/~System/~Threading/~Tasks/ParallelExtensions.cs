namespace FclEx.Extensions;

/// <summary>
/// Compatibility extensions for <see cref="Parallel"/> on target frameworks prior to .NET 6.
/// </summary>
public static class ParallelExtensions
{
    extension(Parallel)
    {
#if !NET5_0_OR_GREATER
        /// <summary>
        /// Executes an asynchronous <c>for each</c> operation on an <see cref="IEnumerable{T}"/> in which iterations may run in parallel.
        /// </summary>
        /// <typeparam name="TSource">The type of the elements in <paramref name="source"/>.</typeparam>
        /// <param name="source">The enumerable data source.</param>
        /// <param name="parallelOptions">Configures maximum degree of parallelism, cancellation token, and task scheduler.</param>
        /// <param name="body">The asynchronous delegate invoked once per element with a linked cancellation token.</param>
        /// <returns>A task that completes when all iterations have finished, canceled, or faulted.</returns>
        /// <remarks>
        /// Backfills .NET 6's <c>Parallel.ForEachAsync</c> on older target frameworks.
        /// When <see cref="ParallelOptions.MaxDegreeOfParallelism"/> is -1, <see cref="Environment.ProcessorCount"/> is used.
        /// If any iteration throws an unhandled exception, remaining workers are signaled to cancel via the token passed to <paramref name="body"/>.
        /// </remarks>
        /// <exception cref="ArgumentNullException"><paramref name="source"/>, <paramref name="parallelOptions"/>, or <paramref name="body"/> is <see langword="null"/>.</exception>
        /// <exception cref="OperationCanceledException">The operation was canceled through <see cref="ParallelOptions.CancellationToken"/>.</exception>
        public static async Task ForEachAsync<TSource>(
            IEnumerable<TSource> source,
            ParallelOptions parallelOptions,
            Func<TSource, CancellationToken, ValueTask> body)
        {
            Check.NotNull(source);
            Check.NotNull(parallelOptions);
            Check.NotNull(body);

            var dop = parallelOptions.MaxDegreeOfParallelism;
            if (dop == -1) dop = Environment.ProcessorCount;
            if (dop <= 0) throw new ArgumentOutOfRangeException(nameof(parallelOptions));

            var scheduler = parallelOptions.TaskScheduler ?? TaskScheduler.Default;
            var externalToken = parallelOptions.CancellationToken;

            using (var cts = CancellationTokenSource.CreateLinkedTokenSource(externalToken))
            {
                var ct = cts.Token;

                async Task Worker(IEnumerator<TSource> partition)
                {
                    using (partition)
                    {
                        try
                        {
                            while (!ct.IsCancellationRequested && partition.MoveNext())
                            {
                                await body(partition.Current, ct).ConfigureAwait(false);
                            }
                        }
                        catch (OperationCanceledException) when (ct.IsCancellationRequested)
                        {
                            // cancelled by external token or internal token, just exit silently
                        }
                        catch
                        {
                            // ReSharper disable once AccessToDisposedClosure
                            cts.Cancel(); // notify other workers to stop as soon as possible
                            throw;
                        }
                    }
                }

                var workers = Partitioner
                    .Create(source, EnumerablePartitionerOptions.NoBuffering)
                    .GetPartitions(dop)
                    .Select(partition => Task.Factory.StartNew(
                        () => Worker(partition),
                        CancellationToken.None,
                        TaskCreationOptions.DenyChildAttach,
                        scheduler).Unwrap())
                    .ToArray();

                await Task.WhenAll(workers).ConfigureAwait(false);
            }

            // When the external token is canceled, workers exit silently, so we throw here to propagate the cancellation
            externalToken.ThrowIfCancellationRequested();
        }

        /// <summary>
        /// Executes an asynchronous <c>for each</c> operation on an <see cref="IEnumerable{T}"/> in which iterations may run in parallel.
        /// </summary>
        /// <typeparam name="TSource">The type of the elements in <paramref name="source"/>.</typeparam>
        /// <param name="source">The enumerable data source.</param>
        /// <param name="cancellationToken">A cancellation token that can be used to cancel the operation.</param>
        /// <param name="body">The asynchronous delegate invoked once per element with a linked cancellation token.</param>
        /// <returns>A task that completes when all iterations have finished, canceled, or faulted.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="body"/> is <see langword="null"/>.</exception>
        /// <exception cref="OperationCanceledException">The operation was canceled through <paramref name="cancellationToken"/>.</exception>
        public static Task ForEachAsync<TSource>(
            IEnumerable<TSource> source,
            CancellationToken cancellationToken,
            Func<TSource, CancellationToken, ValueTask> body)
        {
            return Parallel.ForEachAsync(source, new ParallelOptions { CancellationToken = cancellationToken }, body);
        }

        /// <summary>
        /// Executes an asynchronous <c>for each</c> operation on an <see cref="IEnumerable{T}"/> in which iterations may run in parallel.
        /// </summary>
        /// <typeparam name="TSource">The type of the elements in <paramref name="source"/>.</typeparam>
        /// <param name="source">The enumerable data source.</param>
        /// <param name="body">The asynchronous delegate invoked once per element with a linked cancellation token.</param>
        /// <returns>A task that completes when all iterations have finished or faulted.</returns>
        /// <exception cref="ArgumentNullException"><paramref name="source"/> or <paramref name="body"/> is <see langword="null"/>.</exception>
        public static Task ForEachAsync<TSource>(
            IEnumerable<TSource> source,
            Func<TSource, CancellationToken, ValueTask> body)
        {
            return Parallel.ForEachAsync(source, new ParallelOptions { CancellationToken = CancellationToken.None }, body);
        }
#endif
    }
}
