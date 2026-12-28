namespace AntonioBilotta.Pipeline.Graph.Validation
{
    /// <summary>
    /// The pipeline definition is not valid. Carries every error found, not only the first.
    /// </summary>
    public sealed class PipelineValidationException : Exception
    {
        internal PipelineValidationException(IReadOnlyList<string> errors)
            : base(FormatMessage(errors)) => Errors = errors;

        /// <summary>
        /// The errors, each with the name of the node it refers to.
        /// </summary>
        public IReadOnlyList<string> Errors { get; }

        private static string FormatMessage(IReadOnlyList<string> errors)
        {
            var count = errors.Count == 1 ? "1 error" : $"{errors.Count} errors";
            return $"Pipeline validation failed ({count}):\n" + string.Join('\n', errors.Select(error => $"- {error}"));
        }
    }
}
