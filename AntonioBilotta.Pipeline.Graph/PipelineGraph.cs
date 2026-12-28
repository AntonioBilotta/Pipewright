using AntonioBilotta.Pipeline.Graph.Nodes;
using AntonioBilotta.Pipeline.Graph.Rendering;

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

        /// <summary>
        /// Draws the graph as a Mermaid flowchart.
        /// </summary>
        /// <returns>The text of the flowchart.</returns>
        public string ToMermaid() => MermaidRenderer.Render(typeof(TIn), typeof(TOut), Nodes);
    }
}
