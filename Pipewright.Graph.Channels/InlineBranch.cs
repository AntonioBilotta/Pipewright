using Pipewright.Graph.Execution;

namespace Pipewright.Graph.Channels
{
    /// <summary>
    /// A branch: it runs inside whoever sends the item, with no queue and no worker of its own.
    /// </summary>
    /// <typeparam name="T">The type the predicate and both paths accept.</typeparam>
    /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
    internal sealed class InlineBranch<T, TOut>(Predicate<T> predicate, IItemTarget<T, TOut> whenTrue, IItemTarget<T, TOut> whenFalse)
        : IItemTarget<T, TOut>
    {
        /// <inheritdoc />
        public ValueTask SendAsync(Envelope<T, TOut> envelope)
        {
            IItemTarget<T, TOut> path;
            try
            {
                path = predicate(envelope.Value) ? whenTrue : whenFalse;
            }
            catch (Exception exception)
            {
                envelope.Item.Fail(exception);
                return ValueTask.CompletedTask;
            }

            return path.SendAsync(envelope);
        }
    }
}
