namespace AntonioBilotta.Pipeline.Graph.Engines
{
    /// <summary>
    /// Turns a graph into a running pipeline.
    /// </summary>
    public interface IPipelineEngine
    {
        /// <summary>
        /// The name of the engine, for logs and reports.
        /// </summary>
        string Name { get; }

        /// <summary>
        /// Compiles a graph into a pipeline that is ready to run.
        /// </summary>
        /// <typeparam name="TIn">The type of the pipeline input.</typeparam>
        /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
        /// <param name="graph">The graph to compile.</param>
        /// <returns>The running pipeline.</returns>
        ICompiledPipeline<TIn, TOut> Compile<TIn, TOut>(PipelineGraph<TIn, TOut> graph);
    }
}
