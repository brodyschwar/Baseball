namespace StadiumService.Infrastructure.Persistence.PersistenceModels;

public class StadiumPersistenceModel
{
    public Guid    Id              { get; set; }
    public string  Name            { get; set; } = string.Empty;

    // Location (stored as flat columns; not an EF owned type)
    public string  LocationCity    { get; set; } = string.Empty;
    public string? LocationState   { get; set; }
    public string  LocationCountry { get; set; } = string.Empty;

    public DateOnly  OpenedOn       { get; set; }
    public DateOnly? ClosedOn       { get; set; }
    public int       Type           { get; set; }  // StadiumType enum value
    public int       Orientation    { get; set; }  // StadiumOrientation enum value
    public int       PlayingSurface { get; set; }  // PlayingSurfaceType enum value
    public int       Elevation      { get; set; }
    public int?      Capacity       { get; set; }

    // FieldDimensions (stored as flat nullable columns; all null = not recorded)
    public int? DimensionsLeftField   { get; set; }
    public int? DimensionsLeftCenter  { get; set; }
    public int? DimensionsCenter      { get; set; }
    public int? DimensionsRightCenter { get; set; }
    public int? DimensionsRightField  { get; set; }

    public List<StadiumExternalIdPersistenceModel> ExternalIds { get; set; } = [];
}
