using System.Threading.Channels;
using Pipewright.Graph.Execution;
using Pipewright.Graph.Nodes;

namespace Pipewright.Graph.Channels
{
    /// <summary>
    /// A step: a queue and the workers that empty it.
    /// </summary>
    /// <typeparam name="TIn">The type the step accepts.</typeparam>
    /// <typeparam name="TNext">The type the step produces.</typeparam>
    /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
    internal sealed class WorkerStage<TIn, TNext, TOut> : IItemTarget<TIn, TOut>, IStage
    {
        private readonly Func<TIn, CancellationToken, ValueTask<TNext>> _step;
        private readonly IItemTarget<TNext, TOut> _next;
        private readonly Channel<Envelope<TIn, TOut>> _queue;
        private readonly Task _workers;

        public WorkerStage(Func<TIn, CancellationToken, ValueTask<TNext>> step, NodeOptions options, IItemTarget<TNext, TOut> next)
        {
            _step = step;
            _next = next;

            var singleReader = options.MaxDegreeOfParallelism == 1;
            _queue = options.BoundedCapacity is { } capacity
                ? Channel.CreateBounded<Envelope<TIn, TOut>>(new BoundedChannelOptions(capacity) { SingleReader = singleReader })
                : Channel.CreateUnbounded<Envelope<TIn, TOut>>(new UnboundedChannelOptions { SingleReader = singleReader });

            _workers = Task.WhenAll(Enumerable.Range(0, options.MaxDegreeOfParallelism).Select(_ => Task.Run(WorkAsync)));
        }

        /// <inheritdoc />
        public ValueTask SendAsync(Envelope<TIn, TOut> envelope) =>
            _queue.Writer.TryWrite(envelope) ? ValueTask.CompletedTask : WaitForSpaceAsync(envelope);

        /// <inheritdoc />
        public Task CompleteAsync()
        {
            _queue.Writer.TryComplete();
            return _workers;
        }

        private async ValueTask WaitForSpaceAsync(Envelope<TIn, TOut> envelope)
        {
            try
            {
                await _queue.Writer.WriteAsync(envelope, envelope.Item.Token).ConfigureAwait(false);
            }
            catch (OperationCanceledException exception)
            {
                envelope.Item.Fail(exception);
            }
            catch (ChannelClosedException)
            {
                envelope.Item.Fail(CompiledPipeline<TIn, TOut>.NewClosedException());
            }
        }

        private async Task WorkAsync()
        {
            await foreach (var (value, item) in _queue.Reader.ReadAllAsync().ConfigureAwait(false))
            {
                if (item.TryCancel())
                    continue;

                TNext result;
                try
                {
                    result = await _step(value, item.Token).ConfigureAwait(false);
                }
                catch (Exception exception)
                {
                    item.Fail(exception);
                    await LeaveCancelingThreadAsync(item).ConfigureAwait(false);
                    continue;
                }

                await LeaveCancelingThreadAsync(item).ConfigureAwait(false);
                await _next.SendAsync(new Envelope<TNext, TOut>(result, item)).ConfigureAwait(false);
            }
        }

        /// <summary>
        /// A step that reacts to its token resumes on the thread that called <c>Cancel</c>.
        /// The worker must leave it, or the caller would process the next items before <c>Cancel</c> returns.
        /// </summary>
        private static async ValueTask LeaveCancelingThreadAsync(PipelineItem<TOut> item)
        {
            if (item.Token.IsCancellationRequested)
                await Task.CompletedTask.ConfigureAwait(ConfigureAwaitOptions.ForceYielding);
        }
    }
}
