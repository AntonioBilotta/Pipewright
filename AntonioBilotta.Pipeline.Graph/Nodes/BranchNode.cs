namespace AntonioBilotta.Pipeline.Graph.Nodes
{
    /// <summary>
    /// A fork in the graph. Both paths end with the same type and join at the node that follows, or at the result.
    /// </summary>
    public abstract class BranchNode : Node
    {
        private protected BranchNode(string? name, IReadOnlyList<Node> whenTrue, IReadOnlyList<Node> whenFalse)
            : base(name, new NodeOptions())
        {
            WhenTrue = whenTrue;
            WhenFalse = whenFalse;
        }

        /// <summary>
        /// The nodes for the items that satisfy the predicate. Empty when those items pass through unchanged.
        /// </summary>
        public IReadOnlyList<Node> WhenTrue { get; private set; }

        /// <summary>
        /// The nodes for the items that do not satisfy the predicate. Empty when those items pass through unchanged.
        /// </summary>
        public IReadOnlyList<Node> WhenFalse { get; private set; }

        internal override string Kind => "branch";

        internal override Node Named(string prefix, int position)
        {
            var copy = (BranchNode)base.Named(prefix, position);
            copy.WhenTrue = NameAll(WhenTrue, $"{copy.Name}/true/");
            copy.WhenFalse = NameAll(WhenFalse, $"{copy.Name}/false/");
            return copy;
        }
    }

    /// <summary>
    /// A fork in the graph, with its real types.
    /// </summary>
    /// <typeparam name="T">The type the predicate and both paths accept.</typeparam>
    /// <typeparam name="TOut">The type both paths produce.</typeparam>
    public sealed class BranchNode<T, TOut> : BranchNode
    {
        internal BranchNode(string? name, Predicate<T> predicate, IReadOnlyList<Node> whenTrue, IReadOnlyList<Node> whenFalse)
            : base(name, whenTrue, whenFalse) => Predicate = predicate;

        /// <summary>
        /// Chooses the path of each item.
        /// </summary>
        public Predicate<T> Predicate { get; }

        /// <inheritdoc />
        public override Type InputType => typeof(T);

        /// <inheritdoc />
        public override Type OutputType => typeof(TOut);

        /// <inheritdoc />
        public override void Accept(INodeVisitor visitor) => visitor.VisitBranch(this);
    }
}
