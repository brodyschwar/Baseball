using CsvHelper.Configuration;

namespace ImportService.Infrastructure.Scripts.Definitions.SeamheadsStadium;

public sealed class ParkRow
{
    public string ParkId   { get; set; } = "";
    public string Name     { get; set; } = "";
    public string City     { get; set; } = "";
    public string State    { get; set; } = "";
    public string Start    { get; set; } = "";
    public string End      { get; set; } = "";
    public string Altitude { get; set; } = "";

    public sealed class Map : ClassMap<ParkRow>
    {
        public Map()
        {
            // Names are lowercase to pair with PrepareHeaderForMatch lowercasing in BuildCsvConfig.
            Map(m => m.ParkId).Name("parkid");
            Map(m => m.Name).Name("name");
            Map(m => m.City).Name("city");
            Map(m => m.State).Name("state");
            Map(m => m.Start).Name("start");
            Map(m => m.End).Name("end");
            Map(m => m.Altitude).Name("altitude");
        }
    }
}
