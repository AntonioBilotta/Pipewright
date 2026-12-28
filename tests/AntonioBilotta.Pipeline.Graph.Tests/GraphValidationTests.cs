using AntonioBilotta.Pipeline.Graph.Tests.TestDoubles;
using AntonioBilotta.Pipeline.Graph.Validation;

namespace AntonioBilotta.Pipeline.Graph.Tests
{
    public class GraphValidationTests
    {
        private readonly RecordingEngine _engine = new();

        [Fact]
        public void BuildGraph_EmptyChain_Throws()
        {
            var ex = Assert.Throws<PipelineValidationException>(() => Pipeline.For<int>(_engine).BuildGraph());

            Assert.Equal(["The pipeline has no steps."], ex.Errors);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(-1)]
        public void BuildGraph_ParallelismBelowOne_Throws(int parallelism)
        {
            var chain = Pipeline.For<int>(_engine).Then(x => x, name: "load", maxDegreeOfParallelism: parallelism);

            var ex = Assert.Throws<PipelineValidationException>(() => chain.BuildGraph());

            Assert.Equal([$"load: maxDegreeOfParallelism must be at least 1, but is {parallelism}."], ex.Errors);
        }

        [Fact]
        public void BuildGraph_CapacityBelowOne_Throws()
        {
            var chain = Pipeline.For<int>(_engine).ThenAsync((x, _) => Task.FromResult(x), boundedCapacity: 0);

            var ex = Assert.Throws<PipelineValidationException>(() => chain.BuildGraph());

            Assert.Equal(["step-1: boundedCapacity must be at least 1, or null for no limit, but is 0."], ex.Errors);
        }

        [Fact]
        public void BuildGraph_DuplicateNameAcrossBranches_Throws()
        {
            var chain = Pipeline.For<int>(_engine)
                .Branch(x => x > 0, b => b.Then(x => x, name: "index"), b => b.Then(x => x, name: "index"))
                .Then(x => x, name: "index");

            var ex = Assert.Throws<PipelineValidationException>(() => chain.BuildGraph());

            Assert.Equal(["index: 3 nodes have this name, but names must be unique."], ex.Errors);
        }

        [Fact]
        public void BuildGraph_NameEqualToAPositionalName_Throws()
        {
            var chain = Pipeline.For<int>(_engine).Then(x => x).Then(x => x, name: "step-1");

            Assert.Throws<PipelineValidationException>(() => chain.BuildGraph());
        }

        [Fact]
        public void BuildGraph_SeveralErrors_ReportsAllWithNodeNames()
        {
            var chain = Pipeline.For<int>(_engine)
                .Then(x => x, name: "first", maxDegreeOfParallelism: 0, boundedCapacity: 0)
                .Branch(x => x > 0, b => b.Then(x => x, maxDegreeOfParallelism: 0), b => b);

            var ex = Assert.Throws<PipelineValidationException>(() => chain.BuildGraph());

            Assert.Equal(
                [
                    "first: maxDegreeOfParallelism must be at least 1, but is 0.",
                    "first: boundedCapacity must be at least 1, or null for no limit, but is 0.",
                    "branch-2/true/step-1: maxDegreeOfParallelism must be at least 1, but is 0."
                ],
                ex.Errors);
            Assert.StartsWith("Pipeline validation failed (3 errors):", ex.Message);
            Assert.All(ex.Errors, error => Assert.Contains($"- {error}", ex.Message));
        }

        [Fact]
        public void Build_InvalidGraph_ThrowsWithoutCallingTheEngine()
        {
            Assert.Throws<PipelineValidationException>(() => Pipeline.For<int>(_engine).Build());

            Assert.Null(_engine.CompiledGraph);
        }
    }
}
