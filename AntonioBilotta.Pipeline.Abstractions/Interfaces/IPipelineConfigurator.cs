namespace AntonioBilotta.Pipeline.Abstractions.Interfaces
{

    /// <summary>
    /// Defines an interface for configuring a pipeline builder that processes an input of type <typeparamref name="TIn"/>
    /// and produces an output of type <typeparamref name="TOut"/>.
    /// </summary>
    /// <typeparam name="TIn">The type of the input to the pipeline.</typeparam>
    /// <typeparam name="TOut">The type of the output from the pipeline.</typeparam>
    public interface IPipelineConfigurator<TIn, TOut>
    {
        /// <summary>
        /// Configures the specified pipeline builder.
        /// </summary>
        /// <param name="pipelineBuilder">The pipeline builder to configure.</param>
        /// <returns>The configured pipeline builder.</returns>
        IPipelineBuilder<TIn, TOut> ConfigureBuilder(IPipelineBuilder<TIn, TOut> pipelineBuilder);
    }
}
