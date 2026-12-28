using AntonioBilotta.Pipeline.Graph.Engines;
using AntonioBilotta.Pipeline.Graph.Nodes;
using AntonioBilotta.Pipeline.Graph.Tests.TestDoubles;

namespace AntonioBilotta.Pipeline.Graph.Tests
{
    public class PipelineChainTests
    {
        private readonly RecordingEngine _engine = new();

        [Fact]
        public void Then_AddsStepNodeWithFunctionTypesAndOptions()
        {
            Func<int, string> step = x => $"{x}";

            var graph = Pipeline.For<int>(_engine)
                .Then(step, name: "format", maxDegreeOfParallelism: 4, boundedCapacity: 10)
                .BuildGraph();

            var node = Assert.IsType<StepNode<int, string>>(Assert.Single(graph.Nodes));
            Assert.Same(step, node.Func);
            Assert.Equal("format", node.Name);
            Assert.Equal(typeof(int), node.InputType);
            Assert.Equal(typeof(string), node.OutputType);
            Assert.Equal(new NodeOptions(4, 10), node.Options);
        }

        [Fact]
        public void ThenAsync_AddsAsyncStepNodeWithFunctionTypesAndOptions()
        {
            Func<int, CancellationToken, Task<string>> step = (x, _) => Task.FromResult($"{x}");

            var graph = Pipeline.For<int>(_engine)
                .ThenAsync(step, name: "load", maxDegreeOfParallelism: 8, boundedCapacity: 20)
                .BuildGraph();

            var node = Assert.IsType<AsyncStepNode<int, string>>(Assert.Single(graph.Nodes));
            Assert.Same(step, node.Func);
            Assert.Equal("load", node.Name);
            Assert.Equal(typeof(int), node.InputType);
            Assert.Equal(typeof(string), node.OutputType);
            Assert.Equal(new NodeOptions(8, 20), node.Options);
        }

        [Fact]
        public void Then_WithoutOptions_IsSequentialAndUnbounded()
        {
            var graph = Pipeline.For<int>(_engine).Then(x => x).BuildGraph();

            Assert.Equal(1, graph.Nodes[0].Options.MaxDegreeOfParallelism);
            Assert.Null(graph.Nodes[0].Options.BoundedCapacity);
        }

        [Fact]
        public void Then_ReturnsNewChain_LeavingThePrefixReusable()
        {
            var prefix = Pipeline.For<int>(_engine).Then(x => x + 1, name: "shared");

            var asText = prefix.Then(x => $"{x}", name: "text").BuildGraph();
            var doubled = prefix.Then(x => x * 2, name: "double").BuildGraph();

            Assert.Equal(["shared", "text"], asText.Nodes.Select(n => n.Name));
            Assert.Equal(["shared", "double"], doubled.Nodes.Select(n => n.Name));
            Assert.Single(prefix.BuildGraph().Nodes);
        }

        [Fact]
        public void BuildGraph_UnnamedNodes_GetPositionalNames()
        {
            var graph = Pipeline.For<int>(_engine)
                .Then(x => x)
                .Then(x => x, name: "middle")
                .ThenAsync((x, _) => Task.FromResult(x))
                .BuildGraph();

            Assert.Equal(["step-1", "middle", "step-3"], graph.Nodes.Select(n => n.Name));
        }

        [Fact]
        public void Build_CompilesTheGraphWithTheEngine()
        {
            ICompiledPipeline<int, string> pipeline = Pipeline.For<int>(_engine).Then(x => $"{x}").Build();

            Assert.NotNull(pipeline);
            Assert.Single(Assert.IsType<PipelineGraph<int, string>>(_engine.CompiledGraph).Nodes);
        }

        [Fact]
        public void NullArguments_ThrowImmediately()
        {
            var chain = Pipeline.For<int>(_engine);

            Assert.Throws<ArgumentNullException>("engine", () => Pipeline.For<int>(null!));
            Assert.Throws<ArgumentNullException>("step", () => chain.Then<int>(null!));
            Assert.Throws<ArgumentNullException>("step", () => chain.ThenAsync<int>(null!));
        }

        [Theory]
        [InlineData("")]
        [InlineData("  ")]
        public void Then_BlankName_Throws(string name)
        {
            Assert.Throws<ArgumentException>("name", () => Pipeline.For<int>(_engine).Then(x => x, name));
        }
    }
}
