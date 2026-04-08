using StadiumService.Domain.Enums;

namespace StadiumService.Domain.ValueObjects;

/// <summary>
/// A reference to a stadium in an external data source. The combination of
/// <see cref="Source"/> and <see cref="Value"/> is globally unique across all stadiums.
/// </summary>
public record StadiumExternalId
{
    public const int MaxLength = 64;

    public StadiumExternalId(StadiumExternalIdSource source, string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new DomainException("Stadium external id value must not be empty.");
        if (value.Length > MaxLength)
            throw new DomainException($"Stadium external id value must not exceed {MaxLength} characters.");

        Source = source;
        Value  = value.Trim();
    }

    public StadiumExternalIdSource Source { get; }
    public string Value { get; }
}
