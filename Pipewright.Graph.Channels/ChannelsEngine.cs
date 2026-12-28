using Pipewright.Graph.Engines;

namespace Pipewright.Graph.Channels
{
    /// <summary>
    /// Runs pipelines on <c>System.Threading.Channels</c>: every step is a queue with its own workers.
    /// </summary>
    public sealed class ChannelsEngine : IPipelineEngine
    {
        /// <inheritdoc />
        public string Name => "Channels";

        /// <inheritdoc />
        public ICompiledPipeline<TIn, TOut> Compile<TIn, TOut>(PipelineGraph<TIn, TOut> graph)
        {
            ArgumentNullException.ThrowIfNull(graph);

            return ChannelsCompiler<TOut>.Compile(graph);
        }
    }
}
