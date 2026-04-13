namespace ImportService.Domain.ImportJob;

internal static class ImportJobDomainErrors
{
    internal static string InvalidStatusTransition(string from, string to) =>
        $"Cannot transition import job from '{from}' to '{to}'.";

    internal static string MarkValidatingRequiresAllOrNothing =>
        "MarkValidating() may only be called on an all-or-nothing import job.";

    internal const string TotalRowsMustBePositive = "TotalRows must be greater than zero.";
    internal const string FileNameRequired = "FileName must not be empty.";
    internal const string RowCountExceedsTotal = "SucceededRows + FailedRows cannot exceed TotalRows.";
    internal const string NoFailedRowsToDecrement = "No failed rows to decrement; cannot record a retry.";
}
