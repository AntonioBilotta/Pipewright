using AntonioBilotta.Pipeline.Graph.Nodes;
using AntonioBilotta.Pipeline.Graph.Tests.TestDoubles;

namespace AntonioBilotta.Pipeline.Graph.Tests
{
    public class PipelineChainBranchTests
    {
        private readonly RecordingEngine _engine = new();

        [Fact]
        public void Branch_AddsNodeWithPredicateAndBothPaths()
        {
            Predicate<int> isEven = x => x % 2 == 0;

            var graph = Pipeline.For<int>(_engine)
                .Branch(
                    isEven,
                    whenTrue: b => b.Then(x => $"even {x}", name: "even"),
                    whenFalse: b => b.Then(x => x + 1, name: "increment").Then(x => $"odd {x}", name: "odd"),
                    name: "parity")
                .BuildGraph();

            var node = Assert.IsType<BranchNode<int, string>>(Assert.Single(graph.Nodes));
            Assert.Equal("parity", node.Name);
            Assert.Same(isEven, node.Predicate);
            Assert.Equal(typeof(int), node.InputType);
            Assert.Equal(typeof(string), node.OutputType);
            Assert.Equal(["even"], node.WhenTrue.Select(n => n.Name));
            Assert.Equal(["increment", "odd"], node.WhenFalse.Select(n => n.Name));
        }

        [Fact]
        public void Branch_CanBeFollowedByAStepThatAcceptsTheCommonType()
        {
            PipelineGraph<int, int> graph = Pipeline.For<int>(_engine)
                .Branch(x => x > 0, b => b.Then(x => $"{x}"), b => b.Then(_ => "none"))
                .Then(text => text.Length)
                .BuildGraph();

            Assert.Equal(["branch-1", "step-2"], graph.Nodes.Select(n => n.Name));
        }

        [Fact]
        public void Branch_EmptyBranch_IsAllowedWhenTypesMatch()
        {
            var graph = Pipeline.For<int>(_engine)
                .Branch(x => x < 0, whenTrue: b => b.Then(x => -x), whenFalse: b => b)
                .BuildGraph();

            var node = Assert.IsType<BranchNode<int, int>>(Assert.Single(graph.Nodes));
            Assert.Single(node.WhenTrue);
            Assert.Empty(node.WhenFalse);
        }

        [Fact]
        public void Branch_UnnamedNodesInside_GetNamesPrefixedByTheirPath()
        {
            var graph = Pipeline.For<int>(_engine)
                .Then(x => x)
                .Branch(
                    x => x > 0,
                    whenTrue: b => b.Then(x => x).Branch(x => x > 9, c => c.Then(x => x), c => c, name: "large"),
                    whenFalse: b => b.Then(x => x))
                .BuildGraph();

            var outer = Assert.IsAssignableFrom<BranchNode>(graph.Nodes[1]);
            var inner = Assert.IsAssignableFrom<BranchNode>(outer.WhenTrue[1]);

            Assert.Equal("branch-2", outer.Name);
            Assert.Equal("branch-2/true/step-1", outer.WhenTrue[0].Name);
            Assert.Equal("branch-2/false/step-1", outer.WhenFalse[0].Name);
            Assert.Equal("large/true/step-1", inner.WhenTrue[0].Name);
        }

        [Fact]
        public void Branch_SharedAsPrefix_KeepsNamesOfEachGraph()
        {
            var branch = Pipeline.For<int>(_engine).Branch(x => x > 0, b => b.Then(x => x), b => b);

            var first = branch.BuildGraph();
            branch.Then(x => x).BuildGraph();

            var node = Assert.IsAssignableFrom<BranchNode>(first.Nodes[0]);
            Assert.Equal("branch-1/true/step-1", node.WhenTrue[0].Name);
        }

        [Fact]
        public void Branch_NullArguments_ThrowImmediately()
        {
            var chain = Pipeline.For<int>(_engine);

            Assert.Throws<ArgumentNullException>("predicate", () => chain.Branch(null!, b => b, b => b));
            Assert.Throws<ArgumentNullException>("whenTrue", () => chain.Branch<int>(_ => true, null!, b => b));
            Assert.Throws<ArgumentNullException>("whenFalse", () => chain.Branch<int>(_ => true, b => b, null!));
        }

        [Fact]
        public void Branch_CallbackReturningNull_Throws()
        {
            var chain = Pipeline.For<int>(_engine);

            Assert.Throws<ArgumentException>("whenTrue", () => chain.Branch<int>(_ => true, _ => null!, b => b));
            Assert.Throws<ArgumentException>("whenFalse", () => chain.Branch<int>(_ => true, b => b, _ => null!));
        }
    }
}
