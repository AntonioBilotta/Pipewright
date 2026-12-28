using AntonioBilotta.Pipeline.Graph.Nodes;

namespace AntonioBilotta.Pipeline.Graph
{
    /// <summary>
    /// The immutable description of a pipeline, independent of the engine that runs it.
    /// </summary>
    /// <typeparam name="TIn">The type of the pipeline input.</typeparam>
    /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
    public sealed class PipelineGraph<TIn, TOut>
    {
        internal PipelineGraph(IReadOnlyList<Node> nodes) => Nodes = nodes;

        /// <summary>
        /// The nodes in execution order.
        /// </summary>
        public IReadOnlyList<Node> Nodes { get; }
    }
}
