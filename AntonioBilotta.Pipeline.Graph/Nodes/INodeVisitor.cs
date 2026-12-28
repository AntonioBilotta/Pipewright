namespace AntonioBilotta.Pipeline.Graph.Nodes
{
    /// <summary>
    /// Implemented by engines: one method per kind of node, each called with the node's real types.
    /// </summary>
    public interface INodeVisitor
    {
        /// <summary>
        /// Visits a synchronous step.
        /// </summary>
        /// <typeparam name="TIn">The type the step accepts.</typeparam>
        /// <typeparam name="TOut">The type the step produces.</typeparam>
        /// <param name="node">The node to visit.</param>
        void VisitStep<TIn, TOut>(StepNode<TIn, TOut> node);

        /// <summary>
        /// Visits an asynchronous step.
        /// </summary>
        /// <typeparam name="TIn">The type the step accepts.</typeparam>
        /// <typeparam name="TOut">The type the step produces.</typeparam>
        /// <param name="node">The node to visit.</param>
        void VisitAsyncStep<TIn, TOut>(AsyncStepNode<TIn, TOut> node);
    }
}
