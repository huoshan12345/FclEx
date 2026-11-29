namespace FclEx.Extensions;

public static class ParallelExtensions
{
    extension(Parallel)
    {
#if !NET5_0_OR_GREATER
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

        public static Task ForEachAsync<TSource>(
            IEnumerable<TSource> source,
            CancellationToken cancellationToken,
            Func<TSource, CancellationToken, ValueTask> body)
        {
            return Parallel.ForEachAsync(source, new ParallelOptions { CancellationToken = cancellationToken }, body);
        }

        public static Task ForEachAsync<TSource>(
            IEnumerable<TSource> source,
            Func<TSource, CancellationToken, ValueTask> body)
        {
            return Parallel.ForEachAsync(source, new ParallelOptions { CancellationToken = CancellationToken.None }, body);
        }
#endif
    }
}
