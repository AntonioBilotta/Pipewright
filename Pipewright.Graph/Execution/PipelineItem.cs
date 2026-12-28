namespace Pipewright.Graph.Execution
{
    /// <summary>
    /// The outcome of one <c>Execute</c> call, which travels with the item. Only the stage that holds the item may end it.
    /// </summary>
    /// <typeparam name="TOut">The type of the pipeline output.</typeparam>
    internal sealed class PipelineItem<TOut> : TaskCompletionSource<TOut>
    {
        private readonly CancellationToken _callerToken;
        private readonly CancellationTokenSource? _linkedSource;

        /// <param name="callerToken">Cancels this item only.</param>
        /// <param name="stopToken">Cancels every item, when the shutdown is forced.</param>
        public PipelineItem(CancellationToken callerToken, CancellationToken stopToken)
            : base(TaskCreationOptions.RunContinuationsAsynchronously)
        {
            _callerToken = callerToken;
            if (callerToken.CanBeCanceled)
                _linkedSource = CancellationTokenSource.CreateLinkedTokenSource(callerToken, stopToken);

            Token = _linkedSource?.Token ?? stopToken;
        }

        /// <summary>
        /// Fires when the caller cancels or the shutdown is forced.
        /// </summary>
        public CancellationToken Token { get; }

        /// <summary>
        /// Ends the item with its result, or as canceled when its token has fired in the meantime.
        /// </summary>
        public void Complete(TOut result)
        {
            if (TryCancel())
                return;

            TrySetResult(result);
            _linkedSource?.Dispose();
        }

        /// <summary>
        /// Ends the item with the exception of a step. An <see cref="OperationCanceledException"/> cancels the item
        /// only when its token has fired: otherwise it is a failure, such as an HTTP timeout.
        /// </summary>
        public void Fail(Exception exception)
        {
            if (exception is OperationCanceledException && TryCancel())
                return;

            TrySetException(exception);
            _linkedSource?.Dispose();
        }

        /// <summary>
        /// Ends the item as canceled if its token has fired.
        /// </summary>
        /// <returns>Whether the item was canceled.</returns>
        public bool TryCancel()
        {
            if (!Token.IsCancellationRequested)
                return false;

            // The caller recognizes its own token, not the linked one.
            TrySetCanceled(_callerToken.IsCancellationRequested ? _callerToken : Token);
            _linkedSource?.Dispose();
            return true;
        }
    }
}
