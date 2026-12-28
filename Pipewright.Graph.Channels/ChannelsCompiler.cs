using Pipewright.Graph.Engines;
using Pipewright.Graph.Execution;
using Pipewright.Graph.Nodes;

namespace Pipewright.Graph.Channels
{
    /// <summary>
    /// Turns the nodes of a graph into stages. It goes from the last node to the first, so that each stage
    /// is created with the one that follows it.
    /// </summary>
    /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
    internal sealed class ChannelsCompiler<TOut> : INodeVisitor
    {
        private readonly List<IStage> _stages = [];

        // The IItemTarget that follows the node being visited. Its value type changes at every node.
        private object _next = new ResultSink<TOut>();

        private ChannelsCompiler()
        {
        }

        public static ICompiledPipeline<TIn, TOut> Compile<TIn>(PipelineGraph<TIn, TOut> graph)
        {
            var compiler = new ChannelsCompiler<TOut>();
            compiler.VisitBackwards(graph.Nodes);
            compiler._stages.Reverse();
            return new CompiledPipeline<TIn, TOut>(compiler.Next<TIn>(), compiler._stages);
        }

        /// <inheritdoc />
        public void VisitStep<TIn, TNext>(StepNode<TIn, TNext> node)
        {
            var func = node.Func;
            AddStage<TIn, TNext>((value, _) => new ValueTask<TNext>(func(value)), node.Options);
        }

        /// <inheritdoc />
        public void VisitAsyncStep<TIn, TNext>(AsyncStepNode<TIn, TNext> node)
        {
            var func = node.Func;
            AddStage<TIn, TNext>((value, token) => new ValueTask<TNext>(func(value, token)), node.Options);
        }

        /// <inheritdoc />
        public void VisitBranch<T, TNext>(BranchNode<T, TNext> node)
        {
            var join = _next;
            VisitBackwards(node.WhenFalse);
            var whenFalse = Next<T>();

            _next = join;
            VisitBackwards(node.WhenTrue);
            _next = new InlineBranch<T, TOut>(node.Predicate, whenTrue: Next<T>(), whenFalse);
        }

        private void VisitBackwards(IReadOnlyList<Node> nodes)
        {
            for (var i = nodes.Count - 1; i >= 0; i--)
                nodes[i].Accept(this);
        }

        private void AddStage<TIn, TNext>(Func<TIn, CancellationToken, ValueTask<TNext>> step, NodeOptions options)
        {
            var stage = new WorkerStage<TIn, TNext, TOut>(step, options, Next<TNext>());
            _stages.Add(stage);
            _next = stage;
        }

        private IItemTarget<T, TOut> Next<T>() => (IItemTarget<T, TOut>)_next;
    }
}
