namespace ImportService.Domain.Enums;

public enum ImportJobStatus
{
    Pending,
    Validating,
    ValidationFailed,
    Processing,
    Completed,
    Failed,
}
