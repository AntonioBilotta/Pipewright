using System.Collections.Concurrent;
using Pipewright.Graph.Engines;
using Pipewright.Graph.Tests.TestDoubles;

namespace Pipewright.Graph.Tests.Conformance
{
    /// <summary>
    /// What every engine must do. Each engine runs the whole suite by deriving from this class.
    /// </summary>
    public abstract class EngineConformanceTests
    {
        protected abstract IPipelineEngine CreateEngine();

        private PipelineChain<TIn, TIn> For<TIn>() => Pipeline.For<TIn>(CreateEngine());

        private static TaskCompletionSource NewSignal() => new(TaskCreationOptions.RunContinuationsAsynchronously);

        // Results

        [Fact]
        public async Task Execute_SyncAndAsyncSteps_ReturnsTheResult()
        {
            await using var pipeline = For<int>()
                .Then(x => x + 1)
                .ThenAsync(async (x, token) => { await Task.Delay(1, token); return x * 10; })
                .Then(x => $"#{x}")
                .BuildForTest();

            Assert.Equal("#30", await pipeline.Execute(2).WithTimeout());
        }

        [Fact]
        public async Task Execute_ManyItemsInParallel_GivesEachCallerItsOwnResult()
        {
            await using var pipeline = For<int>()
                .ThenAsync(async (x, token) => { await Task.Delay(x % 3, token); return x; }, maxDegreeOfParallelism: 8)
                .Then(x => x * 2, maxDegreeOfParallelism: 4)
                .BuildForTest();

            var results = await Task.WhenAll(Enumerable.Range(0, 500).Select(pipeline.Execute)).WithTimeout();

            Assert.Equal(Enumerable.Range(0, 500).Select(x => x * 2), results);
        }

        [Theory]
        [InlineData(5, "small 5!")]
        [InlineData(50, "medium 50!")]
        [InlineData(500, "large 500!")]
        public async Task Execute_NestedBranches_JoinAtTheNextStep(int input, string expected)
        {
            await using var pipeline = For<int>()
                .Then(x => x)
                .Branch(
                    x => x < 10,
                    small => small.Then(x => $"small {x}"),
                    other => other.Branch(
                        x => x < 100,
                        medium => medium.ThenAsync((x, _) => Task.FromResult($"medium {x}")),
                        large => large.Then(x => x).Then(x => $"large {x}")))
                .Then(text => text + "!")
                .BuildForTest();

            Assert.Equal(expected, await pipeline.Execute(input).WithTimeout());
        }

        [Theory]
        [InlineData(1, 1)]
        [InlineData(-1, 1)]
        public async Task Execute_BranchFirstAndLastWithAnEmptyPath_LetsItemsThrough(int input, int expected)
        {
            await using var pipeline = For<int>().Branch(x => x > 0, positive => positive, negative => negative.Then(x => -x)).BuildForTest();

            Assert.Equal(expected, await pipeline.Execute(input).WithTimeout());
        }

        [Fact]
        public async Task Build_SameChainTwice_CreatesIndependentPipelines()
        {
            var chain = For<int>().Then(x => x + 1);
            await using var first = chain.BuildForTest();
            await using var second = chain.BuildForTest();

            await first.CompleteAsync().WithTimeout();

            Assert.Equal(2, await second.Execute(1).WithTimeout());
        }

        // Failures

        [Fact]
        public async Task Execute_StepThrows_FaultsWithSameExceptionInstance()
        {
            var error = new InvalidOperationException("boom");
            await using var pipeline = For<int>().Then(x => x == 2 ? throw error : x).Then(x => x * 10).BuildForTest();

            var tasks = new[] { pipeline.Execute(1), pipeline.Execute(2), pipeline.Execute(3) };

            Assert.Equal(10, await tasks[0].WithTimeout());
            Assert.Same(error, await Assert.ThrowsAsync<InvalidOperationException>(() => tasks[1].WithTimeout()));
            Assert.Equal(30, await tasks[2].WithTimeout());
        }

        [Fact]
        public async Task Execute_AsyncStepThrows_FaultsWithSameExceptionInstance()
        {
            var beforeAwait = new InvalidOperationException("before");
            var afterAwait = new InvalidOperationException("after");
            await using var pipeline = For<int>()
                .ThenAsync((x, _) => x == 1 ? throw beforeAwait : FailLater(x))
                .BuildForTest();

            var first = pipeline.Execute(1);
            var second = pipeline.Execute(2);

            Assert.Same(beforeAwait, await Assert.ThrowsAsync<InvalidOperationException>(() => first.WithTimeout()));
            Assert.Same(afterAwait, await Assert.ThrowsAsync<InvalidOperationException>(() => second.WithTimeout()));
            Assert.Equal(3, await pipeline.Execute(3).WithTimeout());

            async Task<int> FailLater(int x)
            {
                await Task.Yield();
                return x == 2 ? throw afterAwait : x;
            }
        }

        [Fact]
        public async Task Execute_StepThrowsOperationCanceledOnItsOwn_FaultsInsteadOfCanceling()
        {
            var timeout = new TaskCanceledException("The HTTP call timed out.");
            await using var pipeline = For<int>().ThenAsync<int>((_, _) => throw timeout).BuildForTest();

            var task = pipeline.Execute(1, new CancellationTokenSource().Token);

            Assert.Same(timeout, await Assert.ThrowsAsync<TaskCanceledException>(() => task.WithTimeout()));
            Assert.True(task.IsFaulted);
        }

        [Fact]
        public async Task Execute_PredicateThrows_FaultsOnlyThatItem()
        {
            var error = new InvalidOperationException("predicate");
            await using var pipeline = For<int>()
                .Then(x => x)
                .Branch(x => x == 2 ? throw error : x > 2, big => big.Then(x => x * 10), small => small)
                .BuildForTest();

            var tasks = new[] { pipeline.Execute(1), pipeline.Execute(2), pipeline.Execute(3) };

            Assert.Equal(1, await tasks[0].WithTimeout());
            Assert.Same(error, await Assert.ThrowsAsync<InvalidOperationException>(() => tasks[1].WithTimeout()));
            Assert.Equal(30, await tasks[2].WithTimeout());
        }

        [Fact]
        public async Task Execute_PredicateOfAFirstBranchThrows_FaultsTheTaskInsteadOfTheCall()
        {
            var error = new InvalidOperationException("predicate");
            await using var pipeline = For<int>().Branch(_ => throw error, yes => yes.Then(x => x), no => no.Then(x => x)).BuildForTest();

            var task = pipeline.Execute(1);

            Assert.Same(error, await Assert.ThrowsAsync<InvalidOperationException>(() => task.WithTimeout()));
        }

        [Fact]
        public async Task Execute_Predicate_IsEvaluatedOncePerItem()
        {
            var calls = 0;
            await using var pipeline = For<int>()
                .Then(x => x)
                .Branch(x => { Interlocked.Increment(ref calls); return x % 2 == 0; }, even => even.Then(x => x), odd => odd.Then(x => x))
                .BuildForTest();

            await Task.WhenAll(Enumerable.Range(0, 50).Select(pipeline.Execute)).WithTimeout();

            Assert.Equal(50, calls);
        }

        // Capacity and parallelism

        [Fact]
        public async Task Execute_BoundedNextStep_LosesNoItem()
        {
            await using var pipeline = For<int>()
                .Then(x => x, maxDegreeOfParallelism: 4)
                .ThenAsync(async (x, token) => { await Task.Delay(1, token); return x; }, boundedCapacity: 2)
                .BuildForTest();

            var results = await Task.WhenAll(Enumerable.Range(0, 100).Select(pipeline.Execute)).WithTimeout();

            Assert.Equal(Enumerable.Range(0, 100), results);
        }

        [Fact]
        public async Task Execute_FullPipeline_WaitsForSpace()
        {
            var release = NewSignal();
            await using var pipeline = For<int>()
                .ThenAsync(async (x, _) => { await release.Task; return x; }, boundedCapacity: 1)
                .BuildForTest();
            using var impatient = new CancellationTokenSource();

            var tasks = Enumerable.Range(0, 10).Select(pipeline.Execute).ToList();
            var waiting = pipeline.Execute(10, impatient.Token);
            impatient.Cancel();

            // The step is still blocked: only an item that is waiting outside can be canceled now.
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => waiting.WithTimeout());
            Assert.All(tasks, task => Assert.False(task.IsCompleted));

            release.SetResult();
            Assert.Equal(Enumerable.Range(0, 10), await Task.WhenAll(tasks).WithTimeout());
        }

        [Fact]
        public async Task Execute_MaxDegreeOfParallelism_IsReachedAndNotExceeded()
        {
            const int limit = 4;
            var running = 0;
            var highest = 0;
            var gate = new object();
            var reached = NewSignal();
            var release = NewSignal();
            await using var pipeline = For<int>()
                .ThenAsync(async (x, _) =>
                {
                    lock (gate)
                    {
                        highest = Math.Max(highest, ++running);
                        if (running == limit)
                            reached.TrySetResult();
                    }

                    await release.Task;
                    lock (gate)
                        running--;

                    return x;
                }, maxDegreeOfParallelism: limit)
                .BuildForTest();

            var tasks = Enumerable.Range(0, 20).Select(pipeline.Execute).ToList();
            await reached.Task.WithTimeout();
            await Task.Delay(50);
            release.SetResult();
            await Task.WhenAll(tasks).WithTimeout();

            Assert.Equal(limit, highest);
        }

        [Fact]
        public async Task Execute_CallerContinuation_DoesNotRunOnPipelineWorker()
        {
            var release = NewSignal();
            await using var pipeline = For<int>()
                .ThenAsync(async (x, _) => { await release.Task; return x; })
                .BuildForTest();

            var first = pipeline.Execute(1);
            // Blocks its thread until the only worker processes another item.
            var continuation = first.ContinueWith(
                _ => pipeline.Execute(2).Wait(TimeSpan.FromSeconds(5)),
                CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            release.SetResult();

            Assert.True(await continuation.WithTimeout());
        }

        // Cancellation of one item

        [Fact]
        public async Task Execute_TokenAlreadyCanceled_ReturnsCanceledTask()
        {
            var calls = 0;
            await using var pipeline = For<int>().Then(x => { calls++; return x; }).BuildForTest();

            var task = pipeline.Execute(1, new CancellationToken(canceled: true));

            Assert.True(task.IsCanceled);
            await pipeline.CompleteAsync().WithTimeout();
            Assert.Equal(0, calls);
        }

        [Fact]
        public async Task Execute_CanceledWhileRunning_CancelsTaskAndSkipsNextSteps()
        {
            var started = NewSignal();
            var reachedNext = new ConcurrentBag<int>();
            await using var pipeline = For<int>()
                .ThenAsync(async (x, token) =>
                {
                    if (x == 1)
                    {
                        started.SetResult();
                        await Task.Delay(Timeout.Infinite, token);
                    }

                    return x;
                })
                .Then(x => { reachedNext.Add(x); return x; })
                .BuildForTest();
            using var source = new CancellationTokenSource();

            var canceled = pipeline.Execute(1, source.Token);
            var other = pipeline.Execute(2);
            await started.Task.WithTimeout();
            source.Cancel();

            var error = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => canceled.WithTimeout());
            Assert.Equal(source.Token, error.CancellationToken);
            Assert.True(canceled.IsCanceled);
            Assert.Equal(2, await other.WithTimeout());
            Assert.Equal([2], reachedNext);
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public async Task Execute_CanceledInAStepThatIgnoresTheToken_CancelsWhenTheStepEnds(bool hasNextStep)
        {
            var started = NewSignal();
            var release = NewSignal();
            var nextCalls = 0;
            var chain = For<int>().ThenAsync(async (x, _) => { started.SetResult(); await release.Task; return x; });
            await using var pipeline = (hasNextStep ? chain.Then(x => { nextCalls++; return x; }) : chain).BuildForTest();
            using var source = new CancellationTokenSource();

            var task = pipeline.Execute(1, source.Token);
            await started.Task.WithTimeout();
            source.Cancel();
            Assert.False(task.IsCompleted);
            release.SetResult();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task.WithTimeout());
            Assert.True(task.IsCanceled);
            Assert.Equal(0, nextCalls);
        }

        [Fact]
        public async Task Execute_CallerCancels_IsNotHeldUpByTheNextItem()
        {
            var started = NewSignal();
            using var release = new ManualResetEventSlim();
            await using var pipeline = For<int>()
                .ThenAsync(async (x, token) =>
                {
                    if (x == 2)
                    {
                        release.Wait(token);
                        return x;
                    }

                    // Resumes inside Cancel, unlike Task.Delay, which moves to another thread by itself.
                    var never = new TaskCompletionSource();
                    using var registration = token.Register(() => never.TrySetCanceled(token));
                    started.SetResult();
                    await never.Task;
                    return x;
                })
                .BuildForTest();
            using var source = new CancellationTokenSource();

            var first = pipeline.Execute(1, source.Token);
            var second = pipeline.Execute(2);
            await started.Task.WithTimeout();
            var cancel = Task.Run(source.Cancel);

            try
            {
                // Item 2 blocks its thread, which must not be the one that called Cancel.
                await cancel.WithTimeout();
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => first.WithTimeout());
            }
            finally
            {
                release.Set();
            }

            Assert.Equal(2, await second.WithTimeout());
        }

        // Shutdown

        [Fact]
        public async Task Execute_AfterComplete_FaultsWithObjectDisposed()
        {
            var steps = For<int>().Then(x => x).Build();
            var onlyBranch = For<int>().Branch(x => x > 0, yes => yes, no => no).Build();

            foreach (var pipeline in new[] { steps, onlyBranch })
            {
                await pipeline.CompleteAsync().WithTimeout();
                var task = pipeline.Execute(1);
                await Assert.ThrowsAsync<ObjectDisposedException>(() => task.WithTimeout());
            }
        }

        [Fact]
        public async Task CompleteAsync_ItemsWaitingForSpace_FaultWithObjectDisposed()
        {
            var started = NewSignal();
            var release = NewSignal();
            await using var pipeline = For<int>()
                .ThenAsync(async (x, _) => { started.TrySetResult(); await release.Task; return x; }, boundedCapacity: 1)
                .BuildForTest();

            var first = pipeline.Execute(0);
            await started.Task.WithTimeout();
            var others = Enumerable.Range(1, 5).Select(pipeline.Execute).ToList();
            var completed = pipeline.CompleteAsync();

            await Assert.ThrowsAsync<ObjectDisposedException>(() => others[^1].WithTimeout());
            Assert.False(completed.IsCompleted);

            release.SetResult();
            await completed.WithTimeout();
            Assert.Equal(0, await first.WithTimeout());
            Assert.All(others, task => Assert.True(task.IsCompleted));
        }

        [Fact]
        public async Task CompleteAsync_DrainsItemsInBothBranches()
        {
            await using var pipeline = For<int>()
                .Then(x => x)
                .Branch(
                    x => x % 2 == 0,
                    fast => fast.Then(x => x),
                    slow => slow.ThenAsync(async (x, token) => { await Task.Delay(5, token); return x; }))
                .Then(x => x * 10)
                .BuildForTest();

            var tasks = Enumerable.Range(0, 20).Select(pipeline.Execute).ToList();
            await pipeline.CompleteAsync().WithTimeout();

            Assert.All(tasks, task => Assert.True(task.IsCompletedSuccessfully));
            Assert.Equal(Enumerable.Range(0, 20).Select(x => x * 10), await Task.WhenAll(tasks));
        }

        [Fact]
        public async Task CompleteAsync_TokenFires_CancelsItemsInFlight()
        {
            var started = NewSignal();
            await using var pipeline = For<int>()
                .ThenAsync(async (x, token) => { started.TrySetResult(); await Task.Delay(Timeout.Infinite, token); return x; }, boundedCapacity: 2)
                .BuildForTest();
            using var callerSource = new CancellationTokenSource();
            using var shutdown = new CancellationTokenSource();

            var tasks = Enumerable.Range(0, 3).Select(x => pipeline.Execute(x, x == 0 ? callerSource.Token : default)).ToList();
            await started.Task.WithTimeout();
            var completed = pipeline.CompleteAsync(shutdown.Token);
            Assert.False(completed.IsCompleted);
            shutdown.Cancel();

            await completed.WithTimeout();
            foreach (var task in tasks)
                await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task.WithTimeout());
        }

        [Fact]
        public async Task CompleteAsync_TokenFires_DoesNotWaitForAStepThatIgnoresIt()
        {
            var started = NewSignal();
            var release = NewSignal();
            var pipeline = For<int>()
                .ThenAsync(async (x, _) => { started.SetResult(); await release.Task; return x; })
                .Build();

            var task = pipeline.Execute(1);
            await started.Task.WithTimeout();
            await pipeline.CompleteAsync(new CancellationToken(canceled: true)).WithTimeout();
            Assert.False(task.IsCompleted);

            release.SetResult();
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task.WithTimeout());
        }

        [Fact]
        public async Task CompleteAsync_CalledTwice_IsSafe()
        {
            var started = NewSignal();
            var pipeline = For<int>()
                .ThenAsync(async (x, token) => { started.SetResult(); await Task.Delay(Timeout.Infinite, token); return x; })
                .Build();

            var task = pipeline.Execute(1);
            await started.Task.WithTimeout();
            var patient = pipeline.CompleteAsync();
            // The second call can still force the shutdown that the first one is waiting for.
            await pipeline.CompleteAsync(new CancellationToken(canceled: true)).WithTimeout();

            await patient.WithTimeout();
            await pipeline.DisposeAsync().AsTask().WithTimeout();
            Assert.True(task.IsCanceled);
        }

        [Fact]
        public async Task DisposeAsync_WaitsForTheItemsInside()
        {
            var pipeline = For<int>().ThenAsync(async (x, token) => { await Task.Delay(20, token); return x; }).Build();

            var task = pipeline.Execute(1);
            await pipeline.DisposeAsync().AsTask().WithTimeout();

            Assert.True(task.IsCompletedSuccessfully);
        }
    }
}
