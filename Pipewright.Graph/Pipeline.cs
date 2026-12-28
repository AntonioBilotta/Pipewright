using System.Collections.Immutable;
using Pipewright.Graph.Engines;

namespace Pipewright.Graph
{
    /// <summary>
    /// Entry point of the fluent API.
    /// </summary>
    public static class Pipeline
    {
        /// <summary>
        /// Starts a pipeline.
        /// </summary>
        /// <typeparam name="TIn">The type of the pipeline input.</typeparam>
        /// <param name="engine">The engine that will run the pipeline.</param>
        /// <returns>An empty chain, whose first step must accept <typeparamref name="TIn"/>.</returns>
        public static PipelineChain<TIn, TIn> For<TIn>(IPipelineEngine engine)
        {
            ArgumentNullException.ThrowIfNull(engine);

            return new PipelineChain<TIn, TIn>(engine, ImmutableArray<Nodes.Node>.Empty);
        }
    }
}
