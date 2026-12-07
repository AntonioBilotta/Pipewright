using AntonioBilotta.Pipeline.Abstractions.Interfaces;
using AntonioBilotta.Pipeline.DataFlow.Pipelines;
using AntonioBilotta.Pipeline.DataFlow.Steps;
using System.Threading.Tasks.Dataflow;

namespace AntonioBilotta.Pipeline.DataFlow.Builders
{ 
    /// <summary>
    /// Builds a pipeline using Dataflow blocks, allowing the user to add steps, configure parallelism, and handle branching logic.
    /// </summary>
    /// <typeparam name="TIn">The type of input data for the pipeline.</typeparam>
    /// <typeparam name="TOut">The type of output data from the pipeline.</typeparam>
    public class DataFlowPipelineBuilder<TIn, TOut> : IPipelineBuilder<TIn, TOut>
    {
        private List<IDataflowBlock> _transformBlocks = [];
        private bool _closed = false;
        private bool _branched = false;
        private IDataflowBlock _lastStep;
        private int _globalMaxDegreeOfParallelism = 1;
        private int _globalBoundedCapacity = DataflowBlockOptions.Unbounded;

        /// <summary>
        /// Resets the pipeline builder, clearing all steps and settings to default.
        /// </summary>
        /// <returns>The current pipeline builder instance.</returns>
        public IPipelineBuilder<TIn, TOut> Reset()
        {
            _transformBlocks = [];
            _closed = false;
            _branched = false;
            _lastStep = null;
            _globalMaxDegreeOfParallelism = 1;
            _globalBoundedCapacity = DataflowBlockOptions.Unbounded;
            return this;
        }

        /// <summary>
        /// Sets the global maximum degree of parallelism for all steps in the pipeline.
        /// </summary>
        /// <param name="maxDegreeOfParallelism">The maximum degree of parallelism to set.</param>
        /// <returns>The current pipeline builder instance.</returns>
        /// <exception cref="InvalidOperationException">Thrown if the pipeline has already been closed.</exception>
        public IPipelineBuilder<TIn, TOut> SetGlobalDegreeOfParallelism(int maxDegreeOfParallelism) 
        {
            ThrowIfClosed();
            _globalMaxDegreeOfParallelism = maxDegreeOfParallelism;
            return this;
        }

        /// <summary>
        /// Sets the global bounded capacity for all steps in the pipeline.
        /// </summary>
        /// <param name="boundedCapacity">The bounded capacity to set.</param>
        /// <returns>The current pipeline builder instance.</returns>
        /// <exception cref="InvalidOperationException">Thrown if the pipeline has already been closed.</exception>
        public IPipelineBuilder<TIn, TOut> SetGlobalBoundedCapacity(int boundedCapacity)
        {
            ThrowIfClosed();
            _globalBoundedCapacity = boundedCapacity;
            return this;
        }

        /// <summary>
        /// Adds a step to the pipeline, transforming the input data to the output data.
        /// </summary>
        /// <typeparam name="TStepIn">The type of input data for this step.</typeparam>
        /// <typeparam name="TStepOut">The type of output data for this step.</typeparam>
        /// <param name="func">A function that transforms the input data to output data.</param>
        /// <param name="maxDegreeOfParallelism">The maximum degree of parallelism for this step (optional).</param>
        /// <param name="boundedCapacity">The bounded capacity for this step (optional).</param>
        /// <returns>The current pipeline builder instance.</returns>
        /// <exception cref="InvalidOperationException">Thrown if the pipeline has already been closed or branched.</exception>
        public IPipelineBuilder<TIn, TOut> AddStep<TStepIn, TStepOut>(
            Func<TStepIn, TStepOut> func,
            int? maxDegreeOfParallelism = null,
            int? boundedCapacity = null)
        {
            ThrowIfClosed();
            ThrowIfBranched();

            var step = new TransformBlock<TaskCompletionPipelineStepInput<TStepIn, TOut>, TaskCompletionPipelineStepInput<TStepOut, TOut>>(tc =>
            {
                try
                {
                    return new TaskCompletionPipelineStepInput<TStepOut, TOut>(func(tc.Input), tc.TaskCompletionSource);
                }
                catch (Exception ex)
                {
                    tc.TaskCompletionSource.TrySetException(ex);
                    return new TaskCompletionPipelineStepInput<TStepOut, TOut>(default, tc.TaskCompletionSource);
                }
            },
            new ExecutionDataflowBlockOptions
            {
                MaxDegreeOfParallelism = maxDegreeOfParallelism ?? _globalMaxDegreeOfParallelism,
                BoundedCapacity = boundedCapacity ?? _globalBoundedCapacity
            });

            if (_transformBlocks.Count > 0)
            {
                var lastStep = _transformBlocks.Last();
                var sourceBlock = (ISourceBlock<TaskCompletionPipelineStepInput<TStepIn, TOut>>)lastStep;

                sourceBlock.LinkTo(step, new DataflowLinkOptions(), tc => !tc.TaskCompletionSource.Task.IsFaulted);
                sourceBlock.LinkTo(DataflowBlock.NullTarget<TaskCompletionPipelineStepInput<TStepIn, TOut>>(), new DataflowLinkOptions(), tc => tc.TaskCompletionSource.Task.IsFaulted);
            }

            _transformBlocks.Add(step);
            _lastStep = step;

            return this;
        }

        /// <summary>
        /// Adds a step to the pipeline using a wrapper that provides additional step logic.
        /// </summary>
        /// <typeparam name="TStepIn">The type of input data for this step.</typeparam>
        /// <typeparam name="TStepOut">The type of output data for this step.</typeparam>
        /// <param name="stepLogicWrapper">An object that wraps the logic for this step.</param>
        /// <param name="maxDegreeOfParallelism">The maximum degree of parallelism for this step (optional).</param>
        /// <param name="boundedCapacity">The bounded capacity for this step (optional).</param>
        /// <returns>The current pipeline builder instance.</returns>
        public IPipelineBuilder<TIn, TOut> AddStep<TStepIn, TStepOut>(
        IPipelineStepLogicWrapper<TStepIn, TStepOut> stepLogicWrapper,
        int? maxDegreeOfParallelism = null,
        int? boundedCapacity = null)
        {
            return AddStep<TStepIn, TStepOut>(stepLogicWrapper.DoStepLogic, maxDegreeOfParallelism, boundedCapacity);
        }

        /// <summary>
        /// Adds a branching step to the pipeline, where different paths are followed based on a predicate.
        /// </summary>
        /// <typeparam name="TStepIn">The type of input data for the branching step.</typeparam>
        /// <param name="filter">A predicate that determines the branching condition.</param>
        /// <param name="configure">A function that configures the pipeline builder for the branch.</param>
        /// <returns>The current pipeline builder instance.</returns>
        /// <remarks>Inputs that do not satisfy <paramref name="filter"/> complete their task with an <see cref="InvalidOperationException"/>.</remarks>
        /// <exception cref="InvalidOperationException">Thrown if the pipeline has already been branched or closed.</exception>
        public IPipelineBuilder<TIn, TOut> AddBranch<TStepIn>(Predicate<TStepIn> filter, Action<IPipelineBuilder<TStepIn, TOut>> configure)
        {
            ThrowIfClosed();
            ThrowBranchingOnFirstStep();

            var builder = new DataFlowPipelineBuilder<TStepIn, TOut>();
            configure(builder);

            var branch = (DataFlowExecutablePipeline<TStepIn, TOut>)builder.CreatePipeline();

            var sourceBlock = (ISourceBlock<TaskCompletionPipelineStepInput<TStepIn, TOut>>)_lastStep;

            // Links are evaluated in order: every item must find a target, otherwise it stays at the head
            // of the source block's output buffer and blocks all the following items.
            sourceBlock.LinkTo(DataflowBlock.NullTarget<TaskCompletionPipelineStepInput<TStepIn, TOut>>(), new DataflowLinkOptions(), (tc) =>
            {
                return tc.TaskCompletionSource.Task.IsFaulted;
            });

            sourceBlock.LinkTo(branch.GetFirstStep(), new DataflowLinkOptions(), (tc) =>
            {
                return filter(tc.Input);
            });

            sourceBlock.LinkTo(CreateNoMatchingBranchTarget<TStepIn>());

            _branched = true;

            return this;
        }

        /// <summary>
        /// Adds multiple branching steps to the pipeline, where different paths are followed based on a predicate.
        /// </summary>
        /// <typeparam name="TStepIn">The type of input data for the branching steps.</typeparam>
        /// <param name="filter">A predicate that determines the branching condition.</param>
        /// <param name="configureTrue">A function that configures the pipeline builder for the "true" branch.</param>
        /// <param name="configureFalse">A function that configures the pipeline builder for the "false" branch.</param>
        /// <returns>The current pipeline builder instance.</returns>
        /// <exception cref="InvalidOperationException">Thrown if the pipeline has already been branched or closed.</exception>
        public IPipelineBuilder<TIn, TOut> AddBranches<TStepIn>(Predicate<TStepIn> filter, Action<IPipelineBuilder<TStepIn, TOut>> configureTrue, Action<IPipelineBuilder<TStepIn, TOut>> configureFalse)
        {
            ThrowIfClosed();
            ThrowBranchingOnFirstStep();

            var builderTrue = new DataFlowPipelineBuilder<TStepIn, TOut>();           
            configureTrue(builderTrue);
            var branchTrue = (DataFlowExecutablePipeline<TStepIn, TOut>)builderTrue.CreatePipeline();

            var builderFalse = new DataFlowPipelineBuilder<TStepIn, TOut>();
            configureFalse(builderFalse);
            var branchFalse = (DataFlowExecutablePipeline<TStepIn, TOut>)builderFalse.CreatePipeline();

            var sourceBlock = (ISourceBlock<TaskCompletionPipelineStepInput<TStepIn, TOut>>)_lastStep;

            // Faulted items are discarded first, so the filter only ever sees inputs of successful items.
            sourceBlock.LinkTo(DataflowBlock.NullTarget<TaskCompletionPipelineStepInput<TStepIn, TOut>>(), new DataflowLinkOptions(), (tc) =>
            {
                return tc.TaskCompletionSource.Task.IsFaulted;
            });

            sourceBlock.LinkTo(branchTrue.GetFirstStep(), new DataflowLinkOptions(), (tc) =>
            {
                return filter(tc.Input);
            });

            sourceBlock.LinkTo(branchFalse.GetFirstStep());

            _branched = true;

            return this;
        }

        /// <summary>
        /// Creates the executable pipeline from the steps that have been added to the builder.
        /// </summary>
        /// <returns>An executable pipeline that can be executed with input data.</returns>
        /// <exception cref="InvalidOperationException">Thrown if the pipeline has already been closed or has no steps.</exception>
        public IExecutablePipeline<TIn, TOut> CreatePipeline()
        {
            ThrowIfClosed();

            if (_transformBlocks.Count == 0)
                throw new InvalidOperationException("Cannot create a pipeline without steps: add at least one step before calling CreatePipeline.");

            if (!_branched)
            {
                var setResultStep = new ActionBlock<TaskCompletionPipelineStepInput<TOut, TOut>>(tc =>
                {
                    tc.TaskCompletionSource.TrySetResult(tc.Input);
                });

                var lastStep = _transformBlocks.Last();
                var sourceBlock = (ISourceBlock<TaskCompletionPipelineStepInput<TOut, TOut>>)lastStep;

                sourceBlock.LinkTo(setResultStep);
            }
            
            _closed = true;

            return new DataFlowExecutablePipeline<TIn, TOut>(_transformBlocks.First());
        }


        // Private helper methods

        private static ITargetBlock<TaskCompletionPipelineStepInput<TStepIn, TOut>> CreateNoMatchingBranchTarget<TStepIn>()
        {
            return new ActionBlock<TaskCompletionPipelineStepInput<TStepIn, TOut>>(tc =>
            {
                tc.TaskCompletionSource.TrySetException(
                    new InvalidOperationException("No branch matches the input: it does not satisfy the AddBranch filter."));
            });
        }

        private void ThrowIfClosed()
        {
            if (_closed) throw new InvalidOperationException("Pipeline is already closed");
        }

        private void ThrowIfBranched()
        {
            if (_branched) throw new InvalidOperationException("Pipeline is already branched");
        }

        private void ThrowBranchingOnFirstStep()
        {
            if (_lastStep == null) throw new InvalidOperationException("Branching is not allowed on the first step");
        }
    }
}
