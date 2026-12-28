namespace Pipewright.Graph.Execution
{
    /// <summary>
    /// A point of the pipeline that accepts items.
    /// </summary>
    /// <typeparam name="T">The type of the values it accepts.</typeparam>
    /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
    internal interface IItemTarget<T, TOut>
    {
        /// <summary>
        /// Hands over an item, waiting for space if needed. It never throws: an item that cannot enter ends here.
        /// </summary>
        ValueTask SendAsync(Envelope<T, TOut> envelope);
    }
}
