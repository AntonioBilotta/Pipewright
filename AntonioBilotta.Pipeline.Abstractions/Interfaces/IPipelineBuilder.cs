namespace AntonioBilotta.Pipeline.Abstractions.Interfaces
{

    /// <summary>
    /// Defines an interface for building a pipeline that processes an input of type <typeparamref name="TIn"/>
    /// and produces an output of type <typeparamref name="TOut"/>.
    /// </summary>
    /// <typeparam name="TIn">The type of the input to the pipeline.</typeparam>
    /// <typeparam name="TOut">The type of the output from the pipeline.</typeparam>
    public interface IPipelineBuilder<TIn, TOut>
    {
        /// <summary>
        /// Resets the pipeline builder to its initial state.
        /// </summary>
        /// <returns>The current instance of the pipeline builder.</returns>
        IPipelineBuilder<TIn, TOut> Reset();

        /// <summary>
        /// Sets the global degree of parallelism for the pipeline.
        /// </summary>
        /// <param name="maxDegreeOfParallelism">The maximum degree of parallelism.</param>
        /// <returns>The current instance of the pipeline builder.</returns>
        IPipelineBuilder<TIn, TOut> SetGlobalDegreeOfParallelism(int maxDegreeOfParallelism);

        /// <summary>
        /// Sets the global bounded capacity for the pipeline.
        /// </summary>
        /// <param name="boundedCapacity">The bounded capacity.</param>
        /// <returns>The current instance of the pipeline builder.</returns>
        IPipelineBuilder<TIn, TOut> SetGlobalBoundedCapacity(int boundedCapacity);

        /// <summary>
        /// Adds a branch to the pipeline with a filter and a configuration action.
        /// </summary>
        /// <typeparam name="TStepIn">The type of the input to the branch.</typeparam>
        /// <param name="filter">The predicate to filter the input.</param>
        /// <param name="configure">The action to configure the branch.</param>
        /// <returns>The current instance of the pipeline builder.</returns>
        IPipelineBuilder<TIn, TOut> AddBranch<TStepIn>(Predicate<TStepIn> filter, Action<IPipelineBuilder<TStepIn, TOut>> configure);

        /// <summary>
        /// Adds two branches to the pipeline with a filter and configuration actions for both true and false conditions.
        /// </summary>
        /// <typeparam name="TStepIn">The type of the input to the branches.</typeparam>
        /// <param name="filter">The predicate to filter the input.</param>
        /// <param name="configureTrue">The action to configure the branch for the true condition.</param>
        /// <param name="configureFalse">The action to configure the branch for the false condition.</param>
        /// <returns>The current instance of the pipeline builder.</returns>
        IPipelineBuilder<TIn, TOut> AddBranches<TStepIn>(Predicate<TStepIn> filter, Action<IPipelineBuilder<TStepIn, TOut>> configureTrue, Action<IPipelineBuilder<TStepIn, TOut>> configureFalse);

        /// <summary>
        /// Adds a step to the pipeline with a function to process the input and produce the output.
        /// </summary>
        /// <typeparam name="TStepIn">The type of the input to the step.</typeparam>
        /// <typeparam name="TStepOut">The type of the output from the step.</typeparam>
        /// <param name="func">The function to process the input and produce the output.</param>
        /// <param name="maxDegreeOfParallelism">The maximum degree of parallelism for the step.</param>
        /// <param name="boundedCapacity">The bounded capacity for the step.</param>
        /// <returns>The current instance of the pipeline builder.</returns>
        IPipelineBuilder<TIn, TOut> AddStep<TStepIn, TStepOut>(Func<TStepIn, TStepOut> func, int? maxDegreeOfParallelism = null, int? boundedCapacity = null);

        /// <summary>
        /// Adds a step to the pipeline with a logic wrapper to process the input and produce the output.
        /// </summary>
        /// <typeparam name="TStepIn">The type of the input to the step.</typeparam>
        /// <typeparam name="TStepOut">The type of the output from the step.</typeparam>
        /// <param name="stepLogicWrapper">The logic wrapper to process the input and produce the output.</param>
        /// <param name="maxDegreeOfParallelism">The maximum degree of parallelism for the step.</param>
        /// <param name="boundedCapacity">The bounded capacity for the step.</param>
        /// <returns>The current instance of the pipeline builder.</returns>
        IPipelineBuilder<TIn, TOut> AddStep<TStepIn, TStepOut>(IPipelineStepLogicWrapper<TStepIn, TStepOut> stepLogicWrapper, int? maxDegreeOfParallelism = null, int? boundedCapacity = null);

        /// <summary>
        /// Creates the executable pipeline.
        /// </summary>
        /// <returns>An instance of <see cref="IExecutablePipeline{TIn, TOut}"/>.</returns>
        IExecutablePipeline<TIn, TOut> CreatePipeline();
    }
}
