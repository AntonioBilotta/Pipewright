namespace Pipewright.Graph.Tests.TestDoubles
{
    internal static class TaskExtensions
    {
        private static readonly TimeSpan Limit = TimeSpan.FromSeconds(10);

        /// <summary>
        /// Awaits the task, failing the test instead of hanging when it never completes.
        /// </summary>
        public static Task WithTimeout(this Task task) => task.WaitAsync(Limit);

        /// <inheritdoc cref="WithTimeout(Task)" />
        public static Task<T> WithTimeout<T>(this Task<T> task) => task.WaitAsync(Limit);
    }
}
