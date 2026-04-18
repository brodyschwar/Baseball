namespace StadiumService.Infrastructure.Persistence.PersistenceModels;

public class StadiumAttributesPeriodPersistenceModel
{
    public Guid     Id             { get; set; }
    public Guid     StadiumId      { get; set; }

    public int      PlayingSurface { get; set; }   // PlayingSurfaceType enum value
    public int      RoofType       { get; set; }   // RoofType enum value
    public int?     Capacity       { get; set; }

    // FieldDimensions (stored as flat nullable columns; all null = not recorded)
    public int?     DimensionsLeftField   { get; set; }
    public int?     DimensionsLeftCenter  { get; set; }
    public int?     DimensionsCenter      { get; set; }
    public int?     DimensionsRightCenter { get; set; }
    public int?     DimensionsRightField  { get; set; }

    public DateOnly  EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo   { get; set; }
}
