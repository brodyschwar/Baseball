namespace ImportService.Application.RowDtos;

/// <summary>
/// Implemented by all row DTOs to guarantee a stable ExternalId property
/// that the upload handler can read without reflection.
/// </summary>
public interface IHasExternalId
{
    string ExternalId { get; }
}
