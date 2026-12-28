namespace Pipewright.Graph.Execution
{
    /// <summary>
    /// What moves between stages: the current value and the item it belongs to.
    /// </summary>
    /// <typeparam name="T">The type of the value at this point of the pipeline.</typeparam>
    /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
    internal readonly record struct Envelope<T, TOut>(T Value, PipelineItem<TOut> Item);
}
