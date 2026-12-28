using AntonioBilotta.Pipeline.Graph.Engines;

namespace AntonioBilotta.Pipeline.Graph.Tests.TestDoubles
{
    /// <summary>
    /// An engine that only remembers the graph it was asked to compile.
    /// </summary>
    internal sealed class RecordingEngine : IPipelineEngine
    {
        public string Name => "Recording";

        public object? CompiledGraph { get; private set; }

        public ICompiledPipeline<TIn, TOut> Compile<TIn, TOut>(PipelineGraph<TIn, TOut> graph)
        {
            CompiledGraph = graph;
            return new NotRunnablePipeline<TIn, TOut>();
        }

        private sealed class NotRunnablePipeline<TIn, TOut> : ICompiledPipeline<TIn, TOut>
        {
            public Task<TOut> Execute(TIn input) => throw new NotSupportedException();

            public Task<TOut> Execute(TIn input, CancellationToken cancellationToken) => throw new NotSupportedException();

            public Task CompleteAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
