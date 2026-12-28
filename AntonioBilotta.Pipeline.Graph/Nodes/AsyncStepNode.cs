namespace AntonioBilotta.Pipeline.Graph.Nodes
{
    /// <summary>
    /// An asynchronous step, for I/O such as database queries and HTTP calls.
    /// </summary>
    /// <typeparam name="TIn">The type the step accepts.</typeparam>
    /// <typeparam name="TOut">The type the step produces.</typeparam>
    public sealed class AsyncStepNode<TIn, TOut> : Node
    {
        internal AsyncStepNode(string? name, Func<TIn, CancellationToken, Task<TOut>> func, NodeOptions options)
            : base(name, options) => Func = func;

        /// <summary>
        /// The function to run for each item. Its token fires when the caller cancels or the pipeline is forced to stop.
        /// </summary>
        public Func<TIn, CancellationToken, Task<TOut>> Func { get; }

        /// <inheritdoc />
        public override Type InputType => typeof(TIn);

        /// <inheritdoc />
        public override Type OutputType => typeof(TOut);

        internal override string Kind => "step";

        internal override string Traits => "async, ";

        /// <inheritdoc />
        public override void Accept(INodeVisitor visitor) => visitor.VisitAsyncStep(this);
    }
}
