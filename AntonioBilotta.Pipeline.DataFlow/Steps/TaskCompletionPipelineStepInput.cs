namespace AntonioBilotta.Pipeline.DataFlow.Steps
{
    /// <summary>
    /// Represents the input to a step in the pipeline, containing the input data and a TaskCompletionSource.
    /// </summary>
    /// <typeparam name="TIn">The type of the input data.</typeparam>
    /// <typeparam name="TOut">The type of the output data (used for task completion).</typeparam>
    public class TaskCompletionPipelineStepInput<TIn, TOut>
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="TaskCompletionPipelineStepInput{TIn, TOut}"/> class.
        /// </summary>
        /// <param name="input">The input data for the pipeline step.</param>
        /// <param name="tcs">The <see cref="TaskCompletionSource{TOut}"/> that will be completed once the pipeline step finishes.</param>
        /// <exception cref="ArgumentNullException">Thrown if <paramref name="tcs"/> is null.</exception>
        public TaskCompletionPipelineStepInput(TIn input, TaskCompletionSource<TOut> tcs)
        {
            Input = input;
            TaskCompletionSource = tcs ?? throw new ArgumentNullException(nameof(tcs)); ;
        }

        /// <summary>
        /// Gets or sets the input data for the pipeline step.
        /// </summary>
        public TIn Input { get; set; }

        /// <summary>
        /// Gets the TaskCompletionSource associated with the pipeline step.
        /// </summary>
        public TaskCompletionSource<TOut> TaskCompletionSource { get; }
    }
}
