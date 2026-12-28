namespace AntonioBilotta.Pipeline.Graph.Nodes
{
    /// <summary>
    /// How an engine runs a node.
    /// </summary>
    /// <param name="MaxDegreeOfParallelism">How many items the node processes at the same time.</param>
    /// <param name="BoundedCapacity">How many items can wait for the node, or <see langword="null"/> for no limit.</param>
    public sealed record NodeOptions(int MaxDegreeOfParallelism = 1, int? BoundedCapacity = null);
}
