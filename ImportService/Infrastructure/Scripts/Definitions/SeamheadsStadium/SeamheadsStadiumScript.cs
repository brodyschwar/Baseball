using Baseball.Contracts.Stadium.V1;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.Enums;
using Microsoft.Extensions.DependencyInjection;

namespace ImportService.Infrastructure.Scripts.Definitions.SeamheadsStadium;

/// <summary>
/// Imports MLB ballparks from the Seamheads Ballpark Register.
/// Reads <c>Parks.csv</c> (identity/lifecycle) and <c>ParkConfig.csv</c> (year-by-year
/// physical attributes), diffs consecutive config years to produce minimal attribute
/// periods, and issues a single <c>RegisterStadium</c> RPC per stadium.
/// </summary>
public sealed class SeamheadsStadiumScript : IImportScript<SeamheadsStadiumParams>
{
    public string Id          => "seamheads-stadiums";
    public string Name        => "Seamheads Ballpark Register (Parks.csv + ParkConfig.csv)";
    public string Description =>
        "Imports MLB ballparks from the Seamheads Ballpark Register CSV export. " +
        "Accepts Parks.csv (identity) and ParkConfig.csv (year-by-year attributes). " +
        "Diffs consecutive config years to build compact attribute-period histories and " +
        "issues one RegisterStadium RPC per park. Closed parks are closed via CloseStadium.";

    public IReadOnlyList<EntityType>   EntityTypes      => [EntityType.Stadium];
    public IReadOnlyList<ImportSource> SupportedSources => [ImportSource.Retrosheet];

    public IReadOnlyList<ParameterDescriptor> Parameters =>
    [
        new ParameterDescriptor(
            "parksFilePath",
            ParameterType.String,
            Required:     true,
            Description:  "Absolute path to Parks.csv on the server.",
            DefaultValue: null),

        new ParameterDescriptor(
            "parkConfigFilePath",
            ParameterType.String,
            Required:     true,
            Description:  "Absolute path to ParkConfig.csv on the server.",
            DefaultValue: null),

        new ParameterDescriptor(
            "defaultCountry",
            ParameterType.String,
            Required:     false,
            Description:  "Country to assign to all parks. Defaults to 'USA'.",
            DefaultValue: "USA"),

        new ParameterDescriptor(
            "defaultSurface",
            ParameterType.String,
            Required:     false,
            Description:  "Playing surface for parks absent from ParkConfig. One of: NaturalGrass, ArtificialTurf, Hybrid. Defaults to 'NaturalGrass'.",
            DefaultValue: "NaturalGrass"),

        new ParameterDescriptor(
            "defaultRoofType",
            ParameterType.String,
            Required:     false,
            Description:  "Roof type for parks absent from ParkConfig. One of: OpenAir, FixedRoof, RetractableRoof. Defaults to 'OpenAir'.",
            DefaultValue: "OpenAir"),
    ];

    public SeamheadsStadiumParams ParseParameters(IReadOnlyDictionary<string, string> raw) =>
        new(
            ParksFilePath:      raw.GetValueOrDefault("parksFilePath", ""),
            ParkConfigFilePath: raw.GetValueOrDefault("parkConfigFilePath", ""),
            DefaultCountry:     raw.GetValueOrDefault("defaultCountry",  "USA"),
            DefaultSurface:     raw.GetValueOrDefault("defaultSurface",  "NaturalGrass"),
            DefaultRoofType:    raw.GetValueOrDefault("defaultRoofType", "OpenAir"));

    public IReadOnlyList<IScriptStep<SeamheadsStadiumParams>> BuildTypedSteps(
        IServiceProvider scope) =>
    [
        new RegisterStadiumsStep(
            scope.GetRequiredService<StadiumCommandService.StadiumCommandServiceClient>(),
            scope.GetRequiredService<StadiumQueryService.StadiumQueryServiceClient>()),
    ];
}
