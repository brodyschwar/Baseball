namespace ImportService.Domain.ImportScriptRun;

internal static class ImportScriptRunDomainErrors
{
    internal static string InvalidStatusTransition(string from, string to) =>
        $"Cannot transition import script run from '{from}' to '{to}'.";

    internal static string StepNotFound(int stepIndex) =>
        $"No running step found at index {stepIndex}.";

    internal const string ScriptIdRequired = "ScriptId must not be empty.";
    internal const string ScriptNameRequired = "ScriptName must not be empty.";
    internal const string TotalItemsMustBePositive = "TotalItems must be greater than zero.";
    internal const string TotalItemsCannotDecrease = "TotalItems cannot be set to a value lower than the current value.";
    internal const string ItemCountExceedsTotal = "ProcessedItems cannot exceed TotalItems.";
    internal const string ItemCountersMismatch = "SucceededItems + FailedItems cannot exceed ProcessedItems.";
    internal const string ErrorMessageRequired = "ErrorMessage must not be empty when marking a run as Failed.";
}
