using Pipewright.Graph.Engines;

namespace Pipewright.Graph.Execution
{
    /// <summary>
    /// The entrance and the life cycle of a running pipeline, the same for every engine.
    /// </summary>
    /// <typeparam name="TIn">The type of the pipeline input.</typeparam>
    /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
    internal sealed class CompiledPipeline<TIn, TOut> : ICompiledPipeline<TIn, TOut>
    {
        private readonly IItemTarget<TIn, TOut> _entrance;
        private readonly IReadOnlyList<IStage> _stages;
        private readonly Lock _lock = new();

        // Never disposed: a step that ignores its token can outlive a forced shutdown and still use it.
        private readonly CancellationTokenSource _stop = new();

        private volatile Task? _drained;

        /// <param name="entrance">Where new items go.</param>
        /// <param name="stages">Every stage, each one after all those that send items to it.</param>
        public CompiledPipeline(IItemTarget<TIn, TOut> entrance, IReadOnlyList<IStage> stages)
        {
            _entrance = entrance;
            _stages = stages;
        }

        /// <inheritdoc />
        public Task<TOut> Execute(TIn input) => Execute(input, CancellationToken.None);

        /// <inheritdoc />
        public Task<TOut> Execute(TIn input, CancellationToken cancellationToken)
        {
            if (cancellationToken.IsCancellationRequested)
                return Task.FromCanceled<TOut>(cancellationToken);

            if (_drained is not null)
                return Task.FromException<TOut>(NewClosedException());

            var item = new PipelineItem<TOut>(cancellationToken, _stop.Token);
            // Not awaited: whatever happens at the entrance ends in the task of the item.
            _ = _entrance.SendAsync(new Envelope<TIn, TOut>(input, item));
            return item.Task;
        }

        /// <inheritdoc />
        public async Task CompleteAsync(CancellationToken cancellationToken = default)
        {
            try
            {
                await StartDraining().WaitAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                // Not awaited: it runs the callbacks that steps have registered, which can take any time.
                _ = _stop.CancelAsync();
            }
        }

        /// <inheritdoc />
        public ValueTask DisposeAsync() => new(CompleteAsync());

        /// <summary>
        /// What callers get when the pipeline no longer accepts items.
        /// </summary>
        internal static ObjectDisposedException NewClosedException() =>
            new(objectName: null, "The pipeline has been completed and accepts no more items.");

        private Task StartDraining()
        {
            lock (_lock)
                return _drained ??= DrainAsync();
        }

        /// <summary>
        /// Closes one stage at a time. Closing them together would lose items where two branches join:
        /// the faster one would close the common step while the other still has items for it.
        /// </summary>
        private async Task DrainAsync()
        {
            foreach (var stage in _stages)
                await stage.CompleteAsync().ConfigureAwait(false);
        }
    }
}
