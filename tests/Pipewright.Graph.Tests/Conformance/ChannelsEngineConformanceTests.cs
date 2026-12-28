using Pipewright.Graph.Channels;
using Pipewright.Graph.Engines;

namespace Pipewright.Graph.Tests.Conformance
{
    public sealed class ChannelsEngineConformanceTests : EngineConformanceTests
    {
        protected override IPipelineEngine CreateEngine() => new ChannelsEngine();
    }
}
