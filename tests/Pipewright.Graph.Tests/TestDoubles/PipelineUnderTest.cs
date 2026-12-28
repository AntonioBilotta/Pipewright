using Pipewright.Graph.Engines;

namespace Pipewright.Graph.Tests.TestDoubles
{
    /// <summary>
    /// A pipeline that is forced to stop if it does not empty itself when disposed. After a failed assertion
    /// some items may be stuck, and waiting for them would hang the test instead of reporting the failure.
    /// </summary>
    internal sealed class PipelineUnderTest<TIn, TOut>(ICompiledPipeline<TIn, TOut> pipeline) : ICompiledPipeline<TIn, TOut>
    {
        public Task<TOut> Execute(TIn input) => pipeline.Execute(input);

        public Task<TOut> Execute(TIn input, CancellationToken cancellationToken) => pipeline.Execute(input, cancellationToken);

        public Task CompleteAsync(CancellationToken cancellationToken = default) => pipeline.CompleteAsync(cancellationToken);

        public async ValueTask DisposeAsync()
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await pipeline.CompleteAsync(limit.Token);
        }
    }

    internal static class PipelineUnderTestExtensions
    {
        /// <summary>
        /// Like <see cref="PipelineChain{TIn, TCurrent}.Build"/>, but disposing the pipeline never hangs.
        /// </summary>
        public static PipelineUnderTest<TIn, TOut> BuildForTest<TIn, TOut>(this PipelineChain<TIn, TOut> chain) => new(chain.Build());
    }
}
