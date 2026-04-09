namespace StadiumService.Infrastructure.Persistence.PersistenceModels;

public class StadiumExternalIdPersistenceModel
{
    public Guid   StadiumId { get; set; }
    public int    Source    { get; set; }  // StadiumExternalIdSource enum value
    public string Value     { get; set; } = string.Empty;
}
