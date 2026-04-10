namespace ImportService.Application.Abstractions.Importing;

public record ImportResult(bool IsSuccess, string? ErrorMessage = null)
{
    public static ImportResult Success() => new(true);
    public static ImportResult Failure(string error) => new(false, error);
}
