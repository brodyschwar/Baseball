namespace ImportService.Domain.ImportRow;

internal static class ImportRowDomainErrors
{
    internal static string InvalidStatusTransition(string from, string to) =>
        $"Cannot transition import row from '{from}' to '{to}'.";

    internal const string ExternalIdRequired = "ExternalId must not be empty.";
    internal const string RawPayloadRequired = "RawPayload must not be empty.";
    internal const string ResolvedActionRequired = "ResolvedAction must not be empty.";
}
