using System.Collections.Immutable;

namespace AntonioBilotta.Pipeline.Graph.Nodes
{
    /// <summary>
    /// A node of the graph. It describes what a step does and knows nothing about how an engine runs it.
    /// </summary>
    public abstract class Node
    {
        private protected Node(string? name, NodeOptions options)
        {
            Name = name ?? string.Empty;
            Options = options;
        }

        /// <summary>
        /// The name of the node, unique in its graph. Nodes left unnamed get one from their position when the graph is built.
        /// </summary>
        public string Name { get; private set; }

        /// <summary>
        /// Parallelism and capacity of the node.
        /// </summary>
        public NodeOptions Options { get; }

        /// <summary>
        /// The type the node accepts.
        /// </summary>
        public abstract Type InputType { get; }

        /// <summary>
        /// The type the node produces.
        /// </summary>
        public abstract Type OutputType { get; }

        /// <summary>
        /// The kind of node, used to build positional names.
        /// </summary>
        internal abstract string Kind { get; }

        /// <summary>
        /// What sets the node apart from a plain step, shown before its parallelism when the graph is drawn.
        /// </summary>
        internal virtual string Traits => string.Empty;

        /// <summary>
        /// Whether the engine uses what the node's function returns as it is, without awaiting it.
        /// </summary>
        internal virtual bool IsSynchronous => false;

        /// <summary>
        /// Hands the node to the visitor with its real generic types, so that engines need no reflection.
        /// </summary>
        /// <param name="visitor">The visitor to call.</param>
        public abstract void Accept(INodeVisitor visitor);

        /// <summary>
        /// Returns a copy that has a name: its own, or one made of <paramref name="prefix"/>, kind and position.
        /// A copy because the same node can belong to several graphs, when they share a chain prefix.
        /// </summary>
        internal virtual Node Named(string prefix, int position)
        {
            var copy = (Node)MemberwiseClone();
            if (Name.Length == 0)
                copy.Name = $"{prefix}{Kind}-{position}";

            return copy;
        }

        /// <summary>
        /// Names a sequence of nodes, numbering them from 1.
        /// </summary>
        internal static IReadOnlyList<Node> NameAll(IReadOnlyList<Node> nodes, string prefix) =>
            nodes.Select((node, index) => node.Named(prefix, index + 1)).ToImmutableArray();
    }
}
