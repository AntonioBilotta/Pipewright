using System.Text;
using AntonioBilotta.Pipeline.Graph.Nodes;

namespace AntonioBilotta.Pipeline.Graph.Rendering
{
    /// <summary>
    /// Writes a graph as a Mermaid flowchart: each node, then the links that reach it.
    /// </summary>
    internal sealed class MermaidRenderer
    {
        private readonly StringBuilder _text = new("flowchart LR\n");
        private int _nodeCount;

        private MermaidRenderer()
        {
        }

        public static string Render(Type inputType, Type outputType, IReadOnlyList<Node> nodes)
        {
            var renderer = new MermaidRenderer();
            renderer.AppendLine($"input([\"{TypeName(inputType)}\"])");
            var exits = renderer.AppendNodes(nodes, [new Exit("input")]);
            renderer.AppendLine($"output([\"{TypeName(outputType)}\"])");
            renderer.AppendLinks(exits, "output");
            return renderer._text.ToString();
        }

        /// <summary>
        /// Appends a sequence of nodes reached from <paramref name="exits"/> and returns the exits of its end.
        /// </summary>
        private IReadOnlyList<Exit> AppendNodes(IReadOnlyList<Node> nodes, IReadOnlyList<Exit> exits)
        {
            foreach (var node in nodes)
            {
                var id = $"n{++_nodeCount}";
                if (node is BranchNode branch)
                {
                    AppendLine($"{id}{{\"{Escape(node.Name)}<br/>{TypeName(node.InputType)}\"}}");
                    AppendLinks(exits, id);
                    exits =
                    [
                        .. AppendNodes(branch.WhenTrue, [new Exit(id, "true")]),
                        .. AppendNodes(branch.WhenFalse, [new Exit(id, "false")])
                    ];
                }
                else
                {
                    AppendLine($"{id}[\"{Escape(node.Name)}<br/>{TypeName(node.InputType)} → {TypeName(node.OutputType)}<br/>{Describe(node)}\"]");
                    AppendLinks(exits, id);
                    exits = [new Exit(id)];
                }
            }

            return exits;
        }

        private void AppendLinks(IReadOnlyList<Exit> exits, string target)
        {
            foreach (var exit in exits)
                AppendLine(exit.Label is null ? $"{exit.NodeId} --> {target}" : $"{exit.NodeId} -->|{exit.Label}| {target}");
        }

        private void AppendLine(string line) => _text.Append("  ").Append(line).Append('\n');

        private static string Describe(Node node)
        {
            var (parallelism, capacity) = node.Options;
            return $"{node.Traits}x{parallelism}{(capacity is null ? "" : $", capacity {capacity}")}";
        }

        private static string TypeName(Type type) => Escape(ReadableName(type));

        private static string ReadableName(Type type)
        {
            if (type.IsArray)
                return $"{ReadableName(type.GetElementType()!)}[{new string(',', type.GetArrayRank() - 1)}]";

            var arityMark = type.Name.IndexOf('`');
            return arityMark < 0
                ? type.Name
                : $"{type.Name[..arityMark]}<{string.Join(", ", type.GetGenericArguments().Select(ReadableName))}>";
        }

        /// <summary>
        /// Replaces what has a meaning in Mermaid or HTML with Mermaid entity codes.
        /// </summary>
        private static string Escape(string text) => text
            .Replace("#", "#35;")
            .Replace("&", "#amp;")
            .Replace("\"", "#quot;")
            .Replace("<", "#lt;")
            .Replace(">", "#gt;");

        /// <summary>
        /// Where a link starts, with the label it carries when it leaves a branch.
        /// </summary>
        private sealed record Exit(string NodeId, string? Label = null);
    }
}
