namespace AntonioBilotta.Pipeline.Abstractions.Interfaces
{

    /// <summary>
    /// Defines an interface for an executable pipeline that processes an input of type <typeparamref name="TIn"/>
    /// and produces an output of type <typeparamref name="TOut"/>.
    /// </summary>
    /// <typeparam name="TIn">The type of the input to the pipeline.</typeparam>
    /// <typeparam name="TOut">The type of the output from the pipeline.</typeparam>
    public interface IExecutablePipeline<TIn, TOut>
    {
        /// <summary>
        /// Executes the pipeline with the specified input and returns the output.
        /// </summary>
        /// <param name="input">The input to the pipeline.</param>
        /// <returns>A task that represents the asynchronous operation. The task result contains the output of the pipeline.</returns>
        Task<TOut> Execute(TIn input);
    }
}
