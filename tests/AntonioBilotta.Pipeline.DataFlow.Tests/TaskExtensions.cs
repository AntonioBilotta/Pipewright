namespace AntonioBilotta.Pipeline.DataFlow.Tests
{
    internal static class TaskExtensions
    {
        /// <summary>
        /// Awaits the task, failing the test instead of hanging when the pipeline never completes it.
        /// </summary>
        public static async Task<T> WithTimeout<T>(this Task<T> task, int milliseconds = 5000)
        {
            var completed = await Task.WhenAny(task, Task.Delay(milliseconds));
            if (completed != task)
                throw new TimeoutException($"The pipeline did not complete the task within {milliseconds} ms.");

            return await task;
        }
    }
}
