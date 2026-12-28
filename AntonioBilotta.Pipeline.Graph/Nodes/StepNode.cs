namespace AntonioBilotta.Pipeline.Graph.Nodes
{
    /// <summary>
    /// A synchronous step.
    /// </summary>
    /// <typeparam name="TIn">The type the step accepts.</typeparam>
    /// <typeparam name="TOut">The type the step produces.</typeparam>
    public sealed class StepNode<TIn, TOut> : Node
    {
        internal StepNode(string? name, Func<TIn, TOut> func, NodeOptions options)
            : base(name, options) => Func = func;

        /// <summary>
        /// The function to run for each item.
        /// </summary>
        public Func<TIn, TOut> Func { get; }

        /// <inheritdoc />
        public override Type InputType => typeof(TIn);

        /// <inheritdoc />
        public override Type OutputType => typeof(TOut);

        internal override string Kind => "step";

        internal override bool IsSynchronous => true;

        /// <inheritdoc />
        public override void Accept(INodeVisitor visitor) => visitor.VisitStep(this);
    }
}
