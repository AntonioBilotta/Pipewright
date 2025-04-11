namespace AntonioBilotta.Pipeline.Abstractions.Interfaces
{

    /// <summary>
    /// Defines an interface for a logic wrapper that processes a step in a pipeline.
    /// </summary>
    /// <typeparam name="TStepIn">The type of the input to the step.</typeparam>
    /// <typeparam name="TStepOut">The type of the output from the step.</typeparam>
    public interface IPipelineStepLogicWrapper<TStepIn, TStepOut>
    {
        /// <summary>
        /// Executes the logic for the step with the specified input and returns the output.
        /// </summary>
        /// <param name="input">The input to the step.</param>
        /// <returns>The output from the step.</returns>
        TStepOut DoStepLogic(TStepIn input);
    }
}
