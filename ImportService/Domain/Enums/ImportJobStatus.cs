namespace ImportService.Domain.Enums;

public enum ImportJobStatus
{
    Pending,
    Resolving,
    ResolutionFailed,
    Processing,
    Completed,
    Failed,
}
