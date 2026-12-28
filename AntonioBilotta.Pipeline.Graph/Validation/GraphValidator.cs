using AntonioBilotta.Pipeline.Graph.Nodes;

namespace AntonioBilotta.Pipeline.Graph.Validation
{
    /// <summary>
    /// Checks what the compiler cannot: parameters, unique names, empty pipelines. Types are already guaranteed by the chain.
    /// </summary>
    internal static class GraphValidator
    {
        /// <summary>
        /// Throws one <see cref="PipelineValidationException"/> with every error found.
        /// </summary>
        public static void Validate(IReadOnlyList<Node> nodes)
        {
            var errors = new List<string>();
            if (nodes.Count == 0)
                errors.Add("The pipeline has no steps.");

            var allNodes = Flatten(nodes).ToList();
            errors.AddRange(allNodes.SelectMany(CheckNode));
            errors.AddRange(allNodes
                .GroupBy(node => node.Name)
                .Where(group => group.Count() > 1)
                .Select(group => $"{group.Key}: {group.Count()} nodes have this name, but names must be unique."));

            if (errors.Count > 0)
                throw new PipelineValidationException(errors);
        }

        private static IEnumerable<string> CheckNode(Node node)
        {
            var (parallelism, capacity) = node.Options;
            if (parallelism < 1)
                yield return $"{node.Name}: maxDegreeOfParallelism must be at least 1, but is {parallelism}.";

            if (capacity < 1)
                yield return $"{node.Name}: boundedCapacity must be at least 1, or null for no limit, but is {capacity}.";

            if (node.IsSynchronous && IsTask(node.OutputType))
                yield return $"{node.Name}: the step returns a task that nothing would await. Use ThenAsync, whose function also receives a CancellationToken.";
        }

        private static bool IsTask(Type type) =>
            typeof(Task).IsAssignableFrom(type)
            || type == typeof(ValueTask)
            || (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ValueTask<>));

        private static IEnumerable<Node> Flatten(IEnumerable<Node> nodes) =>
            nodes.SelectMany(node => node is BranchNode branch
                ? Flatten(branch.WhenTrue).Concat(Flatten(branch.WhenFalse)).Prepend(node)
                : [node]);
    }
}
