using AntonioBilotta.Pipeline.Abstractions.Interfaces;

namespace AntonioBilotta.Pipeline.Graph.Engines
{
    /// <summary>
    /// A running pipeline. Disposing it is the same as completing it without a token.
    /// </summary>
    /// <typeparam name="TIn">The type of the pipeline input.</typeparam>
    /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
    public interface ICompiledPipeline<TIn, TOut> : IExecutablePipeline<TIn, TOut>, IAsyncDisposable
    {
        /// <summary>
        /// Sends an item through the pipeline.
        /// </summary>
        /// <param name="input">The item to process.</param>
        /// <param name="cancellationToken">Cancels this item only.</param>
        /// <returns>A task that completes with the result, or with the exception of the step that failed.</returns>
        Task<TOut> Execute(TIn input, CancellationToken cancellationToken);

        /// <summary>
        /// Stops accepting items and waits for those already inside to finish.
        /// </summary>
        /// <param name="cancellationToken">When it fires, the items still inside are canceled instead of awaited.</param>
        /// <returns>A task that completes when the pipeline has stopped.</returns>
        Task CompleteAsync(CancellationToken cancellationToken = default);
    }
}
