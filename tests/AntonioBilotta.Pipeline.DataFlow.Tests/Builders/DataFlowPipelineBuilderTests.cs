using AntonioBilotta.Pipeline.Abstractions.Interfaces;
using AntonioBilotta.Pipeline.DataFlow.Builders;
using AntonioBilotta.Pipeline.DataFlow.Pipelines;

namespace AntonioBilotta.Pipeline.DataFlow.Tests.Builders
{
    public class DataFlowPipelineBuilderTests
    {
        [Fact]
        public async Task Execute_SingleStep_ReturnsStepResult()
        {
            var pipeline = new DataFlowPipelineBuilder<int, int>()
                .AddStep<int, int>(x => x + 1)
                .CreatePipeline();

            Assert.Equal(42, await pipeline.Execute(41).WithTimeout());
        }

        [Fact]
        public async Task Execute_MultipleStepsWithDifferentTypes_ChainsResults()
        {
            var pipeline = new DataFlowPipelineBuilder<int, int>()
                .AddStep<int, string>(x => new string('a', x))
                .AddStep<string, string>(s => s + "bc")
                .AddStep<string, int>(s => s.Length)
                .CreatePipeline();

            Assert.Equal(5, await pipeline.Execute(3).WithTimeout());
        }

        [Fact]
        public async Task Execute_StepWithLogicWrapper_UsesWrapper()
        {
            var pipeline = new DataFlowPipelineBuilder<int, int>()
                .AddStep(new DoubleStep())
                .CreatePipeline();

            Assert.Equal(20, await pipeline.Execute(10).WithTimeout());
        }

        [Fact]
        public async Task Execute_StepThrows_FaultsTaskWithStepException()
        {
            var pipeline = new DataFlowPipelineBuilder<int, int>()
                .AddStep<int, int>(x => throw new ArgumentException("boom"))
                .CreatePipeline();

            var ex = await Assert.ThrowsAsync<ArgumentException>(() => pipeline.Execute(1).WithTimeout());
            Assert.Equal("boom", ex.Message);
        }

        [Fact]
        public async Task Execute_MiddleStepThrows_SkipsFollowingSteps()
        {
            var lastStepCalls = 0;
            var pipeline = new DataFlowPipelineBuilder<int, int>()
                .AddStep<int, int>(x => x)
                .AddStep<int, int>(x => x < 0 ? throw new InvalidOperationException("negative") : x)
                .AddStep<int, int>(x => { Interlocked.Increment(ref lastStepCalls); return x; })
                .CreatePipeline();

            await Assert.ThrowsAsync<InvalidOperationException>(() => pipeline.Execute(-1).WithTimeout());
            Assert.Equal(0, lastStepCalls);
        }

        [Fact]
        public async Task Execute_FailedItem_DoesNotBlockFollowingItems()
        {
            var pipeline = new DataFlowPipelineBuilder<int, int>()
                .AddStep<int, int>(x => x == 1 ? throw new InvalidOperationException() : x)
                .AddStep<int, int>(x => x * 2)
                .CreatePipeline();

            var failed = pipeline.Execute(1);
            var succeeded = pipeline.Execute(2);

            await Assert.ThrowsAsync<InvalidOperationException>(() => failed.WithTimeout());
            Assert.Equal(4, await succeeded.WithTimeout());
        }

        [Fact]
        public async Task Execute_ManyConcurrentInputsWithParallelism_ReturnsEveryResult()
        {
            var pipeline = new DataFlowPipelineBuilder<int, int>()
                .SetGlobalDegreeOfParallelism(4)
                .SetGlobalBoundedCapacity(16)
                .AddStep<int, int>(x => x + 1)
                .AddStep<int, int>(x => x * 2, maxDegreeOfParallelism: 2, boundedCapacity: 8)
                .CreatePipeline();

            var inputs = Enumerable.Range(0, 1000).ToArray();
            var results = await Task.WhenAll(inputs.Select(i => pipeline.Execute(i))).WithTimeout(10000);

            Assert.Equal(inputs.Select(i => (i + 1) * 2), results);
        }

        [Fact]
        public async Task Execute_AddBranches_RoutesByFilter()
        {
            var pipeline = new DataFlowPipelineBuilder<int, string>()
                .AddStep<int, int>(x => x)
                .AddBranches<int>(
                    x => x % 2 == 0,
                    b => b.AddStep<int, string>(x => $"even {x}"),
                    b => b.AddStep<int, string>(x => $"odd {x}"))
                .CreatePipeline();

            var even = pipeline.Execute(2);
            var odd = pipeline.Execute(3);

            Assert.Equal("even 2", await even.WithTimeout());
            Assert.Equal("odd 3", await odd.WithTimeout());
        }

        [Fact]
        public async Task Execute_AddBranches_StepBeforeBranchThrows_FaultsTask()
        {
            var pipeline = new DataFlowPipelineBuilder<int, string>()
                .AddStep<int, int>(x => throw new InvalidOperationException("before branch"))
                .AddBranches<int>(
                    x => x % 2 == 0,
                    b => b.AddStep<int, string>(x => "even"),
                    b => b.AddStep<int, string>(x => "odd"))
                .CreatePipeline();

            await Assert.ThrowsAsync<InvalidOperationException>(() => pipeline.Execute(1).WithTimeout());
        }

        [Fact]
        public async Task Execute_AddBranch_MatchingInput_RunsBranch()
        {
            var pipeline = new DataFlowPipelineBuilder<int, int>()
                .AddStep<int, int>(x => x)
                .AddBranch<int>(x => x % 2 == 0, b => b.AddStep<int, int>(x => x * 10))
                .CreatePipeline();

            Assert.Equal(20, await pipeline.Execute(2).WithTimeout());
        }

        [Fact]
        public async Task Execute_AddBranch_NonMatchingInput_FaultsTaskWithoutBlockingOthers()
        {
            var pipeline = new DataFlowPipelineBuilder<int, int>()
                .AddStep<int, int>(x => x)
                .AddBranch<int>(x => x % 2 == 0, b => b.AddStep<int, int>(x => x * 10))
                .CreatePipeline();

            var odd = pipeline.Execute(1);
            var even = pipeline.Execute(2);

            await Assert.ThrowsAsync<InvalidOperationException>(() => odd.WithTimeout());
            Assert.Equal(20, await even.WithTimeout());
        }

        [Fact]
        public async Task Execute_AddBranch_FailedNonMatchingInput_FaultsTaskWithoutBlockingOthers()
        {
            var pipeline = new DataFlowPipelineBuilder<int, int>()
                .AddStep<int, int>(x => x == 2 ? throw new ArgumentException("boom") : x)
                .AddBranch<int>(x => x % 2 == 1, b => b.AddStep<int, int>(x => x * 10))
                .CreatePipeline();

            // A failed item carries default(int) = 0, which does not match the "odd" filter.
            var failed = pipeline.Execute(2);
            var odd = pipeline.Execute(3);

            await Assert.ThrowsAsync<ArgumentException>(() => failed.WithTimeout());
            Assert.Equal(30, await odd.WithTimeout());
        }

        [Fact]
        public void AddBranch_AsFirstStep_Throws()
        {
            var builder = new DataFlowPipelineBuilder<int, int>();

            Assert.Throws<InvalidOperationException>(() =>
                builder.AddBranch<int>(x => true, b => b.AddStep<int, int>(x => x)));
        }

        [Fact]
        public void AddStep_AfterBranch_Throws()
        {
            var builder = new DataFlowPipelineBuilder<int, int>()
                .AddStep<int, int>(x => x)
                .AddBranches<int>(x => true, b => b.AddStep<int, int>(x => x), b => b.AddStep<int, int>(x => x));

            Assert.Throws<InvalidOperationException>(() => builder.AddStep<int, int>(x => x));
        }

        [Fact]
        public void CreatePipeline_Twice_Throws()
        {
            var builder = new DataFlowPipelineBuilder<int, int>().AddStep<int, int>(x => x);
            builder.CreatePipeline();

            Assert.Throws<InvalidOperationException>(() => builder.CreatePipeline());
        }

        [Fact]
        public void CreatePipeline_WithoutSteps_ThrowsWithClearMessage()
        {
            var builder = new DataFlowPipelineBuilder<int, int>();

            var ex = Assert.Throws<InvalidOperationException>(() => builder.CreatePipeline());
            Assert.Contains("without steps", ex.Message);
        }

        [Fact]
        public async Task Execute_FirstStepNoLongerAcceptsInput_FaultsTask()
        {
            var pipeline = (DataFlowExecutablePipeline<int, int>)new DataFlowPipelineBuilder<int, int>()
                .AddStep<int, int>(x => x)
                .CreatePipeline();
            pipeline.GetFirstStep().Complete();

            await Assert.ThrowsAsync<InvalidOperationException>(() => pipeline.Execute(1).WithTimeout());
        }

        [Fact]
        public async Task Reset_AfterCreatePipeline_AllowsBuildingNewPipeline()
        {
            var builder = new DataFlowPipelineBuilder<int, int>().AddStep<int, int>(x => x);
            builder.CreatePipeline();

            var pipeline = builder.Reset().AddStep<int, int>(x => x * 3).CreatePipeline();

            Assert.Equal(9, await pipeline.Execute(3).WithTimeout());
        }

        private sealed class DoubleStep : IPipelineStepLogicWrapper<int, int>
        {
            public int DoStepLogic(int input) => input * 2;
        }
    }
}
