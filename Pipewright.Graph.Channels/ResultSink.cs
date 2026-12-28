using Pipewright.Graph.Execution;

namespace Pipewright.Graph.Channels
{
    /// <summary>
    /// The end of the pipeline: it hands each result to the caller.
    /// </summary>
    /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
    internal sealed class ResultSink<TOut> : IItemTarget<TOut, TOut>
    {
        /// <inheritdoc />
        public ValueTask SendAsync(Envelope<TOut, TOut> envelope)
        {
            envelope.Item.Complete(envelope.Value);
            return ValueTask.CompletedTask;
        }
    }
}
