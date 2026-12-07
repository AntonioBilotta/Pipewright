using AntonioBilotta.Pipeline.Abstractions.Interfaces;
using AntonioBilotta.Pipeline.DataFlow.Steps;
using System.Threading.Tasks.Dataflow;

namespace AntonioBilotta.Pipeline.DataFlow.Pipelines
{
    /// <summary>
    /// Represents an executable pipeline that processes input data through a series of dataflow blocks.
    /// </summary>
    /// <typeparam name="TIn">The type of input data for the pipeline.</typeparam>
    /// <typeparam name="TOut">The type of output data from the pipeline.</typeparam>
    public class DataFlowExecutablePipeline<TIn, TOut> : IExecutablePipeline<TIn, TOut>
    {
        private readonly IDataflowBlock _firstBlock;

        /// <summary>
        /// Initializes a new instance of the <see cref="DataFlowExecutablePipeline{TIn, TOut}"/> class.
        /// </summary>
        /// <param name="firstBlock">The first block in the pipeline.</param>
        public DataFlowExecutablePipeline(IDataflowBlock firstBlock)
        {
            _firstBlock = firstBlock;
        }

        /// <summary>
        /// Gets the first step (target block) in the pipeline.
        /// </summary>
        /// <returns>The first step of the pipeline as an <see cref="ITargetBlock{TaskCompletionPipelineStepInput{TIn, TOut}}"/>.</returns>
        public ITargetBlock<TaskCompletionPipelineStepInput<TIn, TOut>> GetFirstStep()
        {
            return (ITargetBlock<TaskCompletionPipelineStepInput<TIn, TOut>>)_firstBlock;
        }

        /// <summary>
        /// Executes the pipeline with the given input and returns the output as a Task.
        /// </summary>
        /// <param name="input">The input data to be processed by the pipeline.</param>
        /// <returns>A Task representing the execution result of the pipeline.</returns>
        public Task<TOut> Execute(TIn input)
        {
            var firstStep = (ITargetBlock<TaskCompletionPipelineStepInput<TIn, TOut>>)_firstBlock;
            // Continuations of the caller must not run on the pipeline's threads.
            var tcs = new TaskCompletionSource<TOut>(TaskCreationOptions.RunContinuationsAsynchronously);
            var sendTask = firstStep.SendAsync(new TaskCompletionPipelineStepInput<TIn, TOut>(input, tcs));

            if (sendTask.IsCompletedSuccessfully)
            {
                if (!sendTask.Result)
                    tcs.TrySetException(CreateRejectedInputException());
            }
            else
            {
                sendTask.ContinueWith(
                    t =>
                    {
                        if (t.IsFaulted)
                            tcs.TrySetException(t.Exception!.InnerExceptions);
                        else if (t.IsCanceled || !t.Result)
                            tcs.TrySetException(CreateRejectedInputException());
                    },
                    CancellationToken.None,
                    TaskContinuationOptions.ExecuteSynchronously,
                    TaskScheduler.Default);
            }

            return tcs.Task;
        }

        private static InvalidOperationException CreateRejectedInputException()
        {
            return new InvalidOperationException("The pipeline rejected the input: its first step no longer accepts messages.");
        }
    }
}
