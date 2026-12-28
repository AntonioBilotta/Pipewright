namespace Pipewright.Graph.Execution
{
    /// <summary>
    /// A part of a running pipeline that holds items and must be emptied at shutdown.
    /// </summary>
    internal interface IStage
    {
        /// <summary>
        /// Stops accepting items and waits until those inside have moved on.
        /// </summary>
        Task CompleteAsync();
    }
}
