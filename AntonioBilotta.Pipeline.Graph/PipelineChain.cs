using System.Collections.Immutable;
using AntonioBilotta.Pipeline.Graph.Engines;
using AntonioBilotta.Pipeline.Graph.Nodes;
using AntonioBilotta.Pipeline.Graph.Validation;

namespace AntonioBilotta.Pipeline.Graph
{
    /// <summary>
    /// A pipeline under construction. The compiler checks that each step accepts what the previous one produces.
    /// </summary>
    /// <remarks>
    /// Immutable: every call returns a new chain, so a chain can be the common prefix of several pipelines.
    /// </remarks>
    /// <typeparam name="TIn">The type of the pipeline input.</typeparam>
    /// <typeparam name="TCurrent">The type produced by the last step, which the next one must accept.</typeparam>
    public sealed class PipelineChain<TIn, TCurrent>
    {
        private readonly IPipelineEngine _engine;
        private readonly ImmutableArray<Node> _nodes;

        internal PipelineChain(IPipelineEngine engine, ImmutableArray<Node> nodes)
        {
            _engine = engine;
            _nodes = nodes;
        }

        /// <summary>
        /// Adds a synchronous step. A function that returns a task is rejected when the graph is built: use <see cref="ThenAsync"/>.
        /// </summary>
        /// <typeparam name="TNext">The type the step produces.</typeparam>
        /// <param name="step">The function to run for each item.</param>
        /// <param name="name">The name of the step, unique in the pipeline. By default it comes from the position.</param>
        /// <param name="maxDegreeOfParallelism">How many items the step processes at the same time.</param>
        /// <param name="boundedCapacity">How many items can wait for the step, or <see langword="null"/> for no limit.</param>
        /// <returns>A new chain that ends with the step.</returns>
        public PipelineChain<TIn, TNext> Then<TNext>(
            Func<TCurrent, TNext> step, string? name = null, int maxDegreeOfParallelism = 1, int? boundedCapacity = null)
        {
            ArgumentNullException.ThrowIfNull(step);
            ThrowIfBlank(name);

            return Add<TNext>(new StepNode<TCurrent, TNext>(name, step, new NodeOptions(maxDegreeOfParallelism, boundedCapacity)));
        }

        /// <summary>
        /// Adds an asynchronous step, for I/O such as database queries and HTTP calls.
        /// </summary>
        /// <typeparam name="TNext">The type the step produces.</typeparam>
        /// <param name="step">
        /// The function to run for each item. Its token fires when the caller cancels or the pipeline is forced to stop.
        /// </param>
        /// <param name="name">The name of the step, unique in the pipeline. By default it comes from the position.</param>
        /// <param name="maxDegreeOfParallelism">How many items the step processes at the same time.</param>
        /// <param name="boundedCapacity">How many items can wait for the step, or <see langword="null"/> for no limit.</param>
        /// <returns>A new chain that ends with the step.</returns>
        public PipelineChain<TIn, TNext> ThenAsync<TNext>(
            Func<TCurrent, CancellationToken, Task<TNext>> step, string? name = null, int maxDegreeOfParallelism = 1, int? boundedCapacity = null)
        {
            ArgumentNullException.ThrowIfNull(step);
            ThrowIfBlank(name);

            return Add<TNext>(new AsyncStepNode<TCurrent, TNext>(name, step, new NodeOptions(maxDegreeOfParallelism, boundedCapacity)));
        }

        /// <summary>
        /// Sends each item down one of two paths, which must end with the same type. The chain continues where they join.
        /// </summary>
        /// <typeparam name="TNext">The type both paths produce.</typeparam>
        /// <param name="predicate">Chooses the path of each item.</param>
        /// <param name="whenTrue">Builds the path of the items that satisfy the predicate. Return the chain as it is to let them pass through.</param>
        /// <param name="whenFalse">Builds the path of the items that do not. Return the chain as it is to let them pass through.</param>
        /// <param name="name">The name of the branch, unique in the pipeline. By default it comes from the position.</param>
        /// <returns>A new chain that ends with the branch.</returns>
        public PipelineChain<TIn, TNext> Branch<TNext>(
            Predicate<TCurrent> predicate,
            Func<PipelineChain<TCurrent, TCurrent>, PipelineChain<TCurrent, TNext>> whenTrue,
            Func<PipelineChain<TCurrent, TCurrent>, PipelineChain<TCurrent, TNext>> whenFalse,
            string? name = null)
        {
            ArgumentNullException.ThrowIfNull(predicate);
            ArgumentNullException.ThrowIfNull(whenTrue);
            ArgumentNullException.ThrowIfNull(whenFalse);
            ThrowIfBlank(name);

            return Add<TNext>(new BranchNode<TCurrent, TNext>(
                name, predicate, BuildPath(whenTrue, nameof(whenTrue)), BuildPath(whenFalse, nameof(whenFalse))));
        }

        /// <summary>
        /// Returns the graph without compiling it, to inspect it or draw it.
        /// </summary>
        /// <returns>The graph of the pipeline.</returns>
        /// <exception cref="PipelineValidationException">The definition is not valid. The exception lists every error.</exception>
        public PipelineGraph<TIn, TCurrent> BuildGraph()
        {
            var nodes = Node.NameAll(_nodes, prefix: string.Empty);
            GraphValidator.Validate(nodes);
            return new PipelineGraph<TIn, TCurrent>(nodes);
        }

        /// <summary>
        /// Builds the graph and compiles it with the engine.
        /// </summary>
        /// <returns>The running pipeline.</returns>
        /// <exception cref="PipelineValidationException">The definition is not valid. The exception lists every error.</exception>
        public ICompiledPipeline<TIn, TCurrent> Build() => _engine.Compile(BuildGraph());

        private PipelineChain<TIn, TNext> Add<TNext>(Node node) => new(_engine, _nodes.Add(node));

        private ImmutableArray<Node> BuildPath<TNext>(
            Func<PipelineChain<TCurrent, TCurrent>, PipelineChain<TCurrent, TNext>> configure, string parameterName)
        {
            var path = configure(new PipelineChain<TCurrent, TCurrent>(_engine, ImmutableArray<Node>.Empty))
                ?? throw new ArgumentException("The callback must return the chain it built, not null.", parameterName);

            return path._nodes;
        }

        private static void ThrowIfBlank(string? name)
        {
            if (name is not null)
                ArgumentException.ThrowIfNullOrWhiteSpace(name);
        }
    }
}
