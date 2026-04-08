namespace StadiumService.Domain.ValueObjects;

/// <summary>
/// Outfield dimensions in feet from home plate. A load-bearing park-factor input.
/// The entire value object is nullable on the aggregate root — many historical stadiums
/// have no recorded dimensions. Within a non-null instance, <see cref="LeftField"/>,
/// <see cref="Center"/>, and <see cref="RightField"/> are always required;
/// <see cref="LeftCenter"/> and <see cref="RightCenter"/> are optional.
/// </summary>
public record FieldDimensions
{
    public FieldDimensions(
        int leftField,
        int center,
        int rightField,
        int? leftCenter  = null,
        int? rightCenter = null)
    {
        if (leftField <= 0)
            throw new DomainException("FieldDimensions LeftField must be a positive value.");
        if (center <= 0)
            throw new DomainException("FieldDimensions Center must be a positive value.");
        if (rightField <= 0)
            throw new DomainException("FieldDimensions RightField must be a positive value.");
        if (leftCenter.HasValue && leftCenter.Value <= 0)
            throw new DomainException("FieldDimensions LeftCenter must be a positive value when provided.");
        if (rightCenter.HasValue && rightCenter.Value <= 0)
            throw new DomainException("FieldDimensions RightCenter must be a positive value when provided.");

        LeftField   = leftField;
        Center      = center;
        RightField  = rightField;
        LeftCenter  = leftCenter;
        RightCenter = rightCenter;
    }

    /// <summary>Feet from home plate to the left-field foul pole.</summary>
    public int LeftField { get; }

    /// <summary>Feet to the left-center power alley; null if not recorded.</summary>
    public int? LeftCenter { get; }

    /// <summary>Feet to the deepest center-field point.</summary>
    public int Center { get; }

    /// <summary>Feet to the right-center power alley; null if not recorded.</summary>
    public int? RightCenter { get; }

    /// <summary>Feet from home plate to the right-field foul pole.</summary>
    public int RightField { get; }
}
