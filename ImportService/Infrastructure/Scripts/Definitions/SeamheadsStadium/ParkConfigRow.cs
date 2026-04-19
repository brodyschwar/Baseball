using CsvHelper.Configuration;

namespace ImportService.Infrastructure.Scripts.Definitions.SeamheadsStadium;

public sealed class ParkConfigRow
{
    public string ParkId   { get; set; } = "";
    public int    Year     { get; set; }
    public string Surface  { get; set; } = "";
    public string Cover    { get; set; } = "";
    public string Capacity { get; set; } = "";
    public string LfDim    { get; set; } = "";
    public string LcDim    { get; set; } = "";
    public string CfDim    { get; set; } = "";
    public string RcDim    { get; set; } = "";
    public string RfDim    { get; set; } = "";

    public sealed class Map : ClassMap<ParkConfigRow>
    {
        public Map()
        {
            // Names are lowercase to pair with PrepareHeaderForMatch lowercasing in BuildCsvConfig.
            Map(m => m.ParkId).Name("parkid");
            Map(m => m.Year).Name("year");
            Map(m => m.Surface).Name("surface");
            Map(m => m.Cover).Name("cover");
            Map(m => m.Capacity).Name("capacity");
            Map(m => m.LfDim).Name("lf_dim");
            Map(m => m.LcDim).Name("lc_dim");
            Map(m => m.CfDim).Name("cf_dim");
            Map(m => m.RcDim).Name("rc_dim");
            Map(m => m.RfDim).Name("rf_dim");
        }
    }
}
