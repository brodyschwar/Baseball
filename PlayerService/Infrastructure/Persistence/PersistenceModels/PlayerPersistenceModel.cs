namespace PlayerService.Infrastructure.Persistence.PersistenceModels;

public class PlayerPersistenceModel
{
    public Guid Id { get; set; }

    // FullName components
    public string  FirstName  { get; set; } = string.Empty;
    public string? MiddleName { get; set; }
    public string  LastName   { get; set; } = string.Empty;
    public string? Suffix     { get; set; }

    public DateOnly DateOfBirth { get; set; }

    // BirthCity components
    public string  BirthCity     { get; set; } = string.Empty;
    public string? BirthRegion   { get; set; }
    public string  BirthCountry  { get; set; } = string.Empty;

    public int?    HeightInches      { get; set; }
    public int     BattingHandedness { get; set; }
    public int     ThrowingHandedness { get; set; }
    public DateOnly? DebutDate       { get; set; }

    public List<PlayerAliasPersistenceModel>        Aliases       { get; set; } = [];
    public List<PlayerStatusPeriodPersistenceModel> StatusPeriods { get; set; } = [];
    public List<PlayerExternalIdPersistenceModel>   ExternalIds   { get; set; } = [];
}
