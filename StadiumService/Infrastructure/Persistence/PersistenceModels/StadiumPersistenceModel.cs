namespace StadiumService.Infrastructure.Persistence.PersistenceModels;

public class StadiumPersistenceModel
{
    public Guid    Id              { get; set; }
    public string  Name            { get; set; } = string.Empty;

    // Location (stored as flat columns; not an EF owned type)
    public string  LocationCity    { get; set; } = string.Empty;
    public string? LocationState   { get; set; }
    public string  LocationCountry { get; set; } = string.Empty;

    public DateOnly  OpenedOn    { get; set; }
    public DateOnly? ClosedOn    { get; set; }
    public int       Orientation { get; set; }  // StadiumOrientation enum value
    public int       Elevation   { get; set; }

    public List<StadiumExternalIdPersistenceModel>       ExternalIds      { get; set; } = [];
    public List<StadiumAttributesPeriodPersistenceModel> AttributePeriods { get; set; } = [];
}
