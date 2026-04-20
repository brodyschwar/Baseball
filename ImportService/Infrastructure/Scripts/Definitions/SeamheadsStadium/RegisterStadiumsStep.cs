using System.Globalization;
using Baseball.Contracts.Stadium.V1;
using CsvHelper;
using CsvHelper.Configuration;
using Grpc.Core;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.Enums;
// Aliases resolve name collisions with identically-named ImportService.Domain.Enums types.
using PlayingSurfaceType = Baseball.Contracts.Stadium.V1.PlayingSurfaceType;
using StadiumOrientation = Baseball.Contracts.Stadium.V1.StadiumOrientation;
using StadiumType = Baseball.Contracts.Stadium.V1.StadiumType;

namespace ImportService.Infrastructure.Scripts.Definitions.SeamheadsStadium;

public sealed class RegisterStadiumsStep : IScriptStep<SeamheadsStadiumParams>
{
    private readonly StadiumCommandService.StadiumCommandServiceClient _commandClient;
    private readonly StadiumQueryService.StadiumQueryServiceClient     _queryClient;

    public RegisterStadiumsStep(
        StadiumCommandService.StadiumCommandServiceClient commandClient,
        StadiumQueryService.StadiumQueryServiceClient     queryClient)
    {
        _commandClient = commandClient;
        _queryClient   = queryClient;
    }

    public string Name => "RegisterStadiums";

    public async Task ExecuteAsync(
        ScriptExecutionContext<SeamheadsStadiumParams> context,
        CancellationToken ct)
    {
        var p = context.Parameters;

        // ── Parse both files ──────────────────────────────────────────────────
        var parkRows = ReadParks(p.ParksFilePath);
        var configsByParkId = ReadParkConfigs(p.ParkConfigFilePath);

        await context.Progress.SetTotalAsync(parkRows.Count, ct);
        await context.Progress.PostMessageAsync(
            $"Loaded {parkRows.Count} park rows and " +
            $"{configsByParkId.Values.Sum(l => l.Count)} park-config rows.", ct);

        var defaultSurface  = ParseDefaultSurface(p.DefaultSurface);
        var defaultRoofType = ParseDefaultRoofType(p.DefaultRoofType);

        // ── Process each park ─────────────────────────────────────────────────
        foreach (var park in parkRows)
        {
            ct.ThrowIfCancellationRequested();

            var openedOn = ParseDate(park.Start);
            if (openedOn is null)
            {
                await context.Progress.RecordItemAsync(false,
                    park.ParkId,
                    $"PARKID={park.ParkId}: cannot parse START date '{park.Start}'.", ct);
                if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
                continue;
            }

            if (!int.TryParse(park.Altitude, out var elevation))
            {
                await context.Progress.RecordItemAsync(false,
                    park.ParkId,
                    $"PARKID={park.ParkId}: cannot parse Altitude '{park.Altitude}'.", ct);
                if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
                continue;
            }

            // ── Conflict check ─────────────────────────────────────────────────
            if (context.Configuration.ConflictMode != ConflictMode.Blind)
            {
                bool exists;
                try
                {
                    await _queryClient.GetStadiumByExternalIdAsync(
                        new GetStadiumByExternalIdRequest
                        {
                            Source = StadiumExternalIdSource.Retrosheet,
                            Value  = park.ParkId,
                        }, cancellationToken: ct);
                    exists = true;
                }
                catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
                {
                    exists = false;
                }

                if (exists)
                {
                    switch (context.Configuration.ConflictMode)
                    {
                        case ConflictMode.SkipExisting:
                            await context.Progress.RecordItemAsync(true, park.ParkId, null, ct);
                            continue;

                        case ConflictMode.UpdateExisting:
                            await context.Progress.PostMessageAsync(
                                $"PARKID={park.ParkId}: UpdateExisting not supported; skipping.", ct);
                            await context.Progress.RecordItemAsync(true, park.ParkId, null, ct);
                            continue;

                        case ConflictMode.FailOnConflict:
                            await context.Progress.RecordItemAsync(false,
                                park.ParkId,
                                $"PARKID={park.ParkId}: conflict — stadium already registered.", ct);
                            if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
                            continue;
                    }
                }
            }

            // ── Build attribute periods ────────────────────────────────────────
            var configRows = configsByParkId.GetValueOrDefault(park.ParkId) ?? [];
            var periods    = BuildAttributePeriods(openedOn.Value, configRows, defaultSurface, defaultRoofType);

            // ── RegisterStadium ───────────────────────────────────────────────
            var request = new RegisterStadiumRequest
            {
                Name        = park.Name,
                Location    = new Location
                {
                    City    = park.City,
                    State   = park.State,
                    Country = p.DefaultCountry,
                },
                OpenedOn    = ToProtoDate(openedOn.Value),
                Orientation = StadiumOrientation.Unspecified,
                Elevation   = elevation,
            };
            request.AttributePeriods.AddRange(periods);
            request.InitialExternalIds.Add(new StadiumExternalId
            {
                Source = StadiumExternalIdSource.Retrosheet,
                Value  = park.ParkId,
            });

            string stadiumId;
            try
            {
                var resp = await _commandClient.RegisterStadiumAsync(request, cancellationToken: ct);
                stadiumId = resp.StadiumId;
            }
            catch (RpcException ex) when (
                ex.StatusCode == StatusCode.AlreadyExists &&
                context.Configuration.ConflictMode == ConflictMode.Blind)
            {
                await context.Progress.RecordItemAsync(false,
                    park.ParkId,
                    $"PARKID={park.ParkId}: ALREADY_EXISTS in Blind mode — use SkipExisting on re-runs.", ct);
                if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
                continue;
            }
            catch (RpcException ex)
            {
                await context.Progress.RecordItemAsync(false,
                    park.ParkId,
                    $"PARKID={park.ParkId}: RegisterStadium failed — {ex.Status.Detail}", ct);
                if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
                continue;
            }

            // ── CloseStadium if END date is present ────────────────────────────
            var closedOn = ParseDate(park.End);
            if (closedOn is not null)
            {
                try
                {
                    await _commandClient.CloseStadiumAsync(new CloseStadiumRequest
                    {
                        StadiumId = stadiumId,
                        ClosedOn  = ToProtoDate(closedOn.Value),
                    }, cancellationToken: ct);
                }
                catch (RpcException ex)
                {
                    await context.Progress.RecordItemAsync(false,
                        park.ParkId,
                        $"PARKID={park.ParkId}: CloseStadium failed — {ex.Status.Detail}", ct);
                    if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
                    continue;
                }
            }

            await context.Progress.RecordItemAsync(true, park.ParkId, null, ct);
        }

        // Warn about config rows with no matching park.
        var orphanedParkIds = configsByParkId.Keys
            .Except(parkRows.Select(r => r.ParkId), StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (orphanedParkIds.Count > 0)
            await context.Progress.PostMessageAsync(
                $"Warning: {orphanedParkIds.Count} ParkConfig PARKID(s) have no matching Parks.csv row " +
                $"and were skipped: {string.Join(", ", orphanedParkIds.Take(10))}" +
                (orphanedParkIds.Count > 10 ? " …" : ""), ct);
    }

    // ── CSV helpers ────────────────────────────────────────────────────────────

    private static List<ParkRow> ReadParks(string filePath)
    {
        using var reader = new StreamReader(filePath);
        using var csv    = new CsvReader(reader, BuildCsvConfig());
        csv.Context.RegisterClassMap<ParkRow.Map>();
        return csv.GetRecords<ParkRow>().ToList();
    }

    private static Dictionary<string, List<ParkConfigRow>> ReadParkConfigs(string filePath)
    {
        using var reader = new StreamReader(filePath);
        using var csv    = new CsvReader(reader, BuildCsvConfig());
        csv.Context.RegisterClassMap<ParkConfigRow.Map>();
        return csv.GetRecords<ParkConfigRow>()
            .GroupBy(r => r.ParkId, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => g.OrderBy(r => r.Year).ToList(),
                StringComparer.OrdinalIgnoreCase);
    }

    private static CsvConfiguration BuildCsvConfig() =>
        new(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord       = true,
            TrimOptions           = TrimOptions.Trim,
            MissingFieldFound     = null,
            HeaderValidated       = null,
            // Lowercase both sides so column-name casing in the CSV never matters.
            PrepareHeaderForMatch = args => args.Header.ToLowerInvariant(),
        };

    // ── Attribute-period builder ──────────────────────────────────────────────

    private static List<RegisterStadiumAttributePeriodInput> BuildAttributePeriods(
        DateOnly                openedOn,
        List<ParkConfigRow>     configRows,
        PlayingSurfaceType      defaultSurface,
        StadiumType             defaultRoofType)
    {
        if (configRows.Count == 0)
        {
            return
            [
                new RegisterStadiumAttributePeriodInput
                {
                    EffectiveFrom  = ToProtoDate(openedOn),
                    PlayingSurface = defaultSurface,
                    Type           = defaultRoofType,
                }
            ];
        }

        var result = new List<RegisterStadiumAttributePeriodInput>();

        // Project earliest known attributes back to the stadium's opening day.
        var prev = MapAttributes(configRows[0], null, defaultSurface, defaultRoofType);
        result.Add(ToInput(openedOn, prev));

        for (var i = 1; i < configRows.Count; i++)
        {
            var curr = MapAttributes(configRows[i], prev, defaultSurface, defaultRoofType);

            if (!AttrsEqual(prev, curr))
                result.Add(ToInput(new DateOnly(configRows[i].Year, 1, 1), curr));

            prev = curr;
        }

        return result;
    }

    private static RegisterStadiumAttributePeriodInput ToInput(
        DateOnly              effectiveFrom,
        SeamheadsAttributeSet attrs) =>
        new()
        {
            EffectiveFrom  = ToProtoDate(effectiveFrom),
            PlayingSurface = attrs.PlayingSurface,
            Type           = attrs.RoofType,
            Capacity       = attrs.Capacity,
            Dimensions     = attrs.Dimensions,
        };

    // ── Attribute mapping ──────────────────────────────────────────────────────

    private static SeamheadsAttributeSet MapAttributes(
        ParkConfigRow          row,
        SeamheadsAttributeSet? prev,
        PlayingSurfaceType     defaultSurface,
        StadiumType            defaultRoofType)
    {
        // Carry forward empty cells; fall back to defaults for the first row (prev == null).
        var surface = row.Surface switch
        {
            "N" => PlayingSurfaceType.NaturalGrass,
            "A" => PlayingSurfaceType.ArtificialTurf,
            "H" => PlayingSurfaceType.Hybrid,
            _   => prev?.PlayingSurface ?? defaultSurface,
        };

        var roofType = row.Cover switch
        {
            "O" => StadiumType.OpenAir,
            "F" => StadiumType.FixedRoof,
            "R" => StadiumType.RetractableRoof,
            _   => prev?.RoofType ?? defaultRoofType,
        };

        var capacity = TryParseInt(row.Capacity, out var cap) ? (int?)cap : null;
        var dims     = BuildDimensions(row);

        return new SeamheadsAttributeSet(surface, roofType, capacity, dims);
    }

    private static FieldDimensions? BuildDimensions(ParkConfigRow row)
    {
        // LF, CF, and RF must all be present; otherwise record no dimensions for this period.
        if (!int.TryParse(row.LfDim, out var lf) ||
            !int.TryParse(row.CfDim, out var cf) ||
            !int.TryParse(row.RfDim, out var rf))
            return null;

        var dims = new FieldDimensions { LeftField = lf, Center = cf, RightField = rf };
        if (int.TryParse(row.LcDim, out var lc)) dims.LeftCenter  = lc;
        if (int.TryParse(row.RcDim, out var rc)) dims.RightCenter = rc;
        return dims;
    }

    private static bool AttrsEqual(SeamheadsAttributeSet a, SeamheadsAttributeSet b) =>
        a.PlayingSurface == b.PlayingSurface &&
        a.RoofType       == b.RoofType       &&
        a.Capacity       == b.Capacity       &&
        DimensionsEqual(a.Dimensions, b.Dimensions);

    private static bool DimensionsEqual(FieldDimensions? a, FieldDimensions? b)
    {
        if (a is null && b is null) return true;
        if (a is null || b is null) return false;
        return a.LeftField   == b.LeftField   &&
               a.LeftCenter  == b.LeftCenter  &&
               a.Center      == b.Center      &&
               a.RightCenter == b.RightCenter &&
               a.RightField  == b.RightField;
    }

    // ── Date helpers ────────────────────────────────────────────────────────────

    /// <summary>
    /// Parses a Seamheads <c>YYYYMMDD</c> date string.
    /// Month or day of <c>0</c> is treated as January / 1st respectively.
    /// Returns <c>null</c> for empty or unparseable values.
    /// </summary>
    private static DateOnly? ParseDate(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return null;
        if (!int.TryParse(raw, out var val) || val == 0) return null;

        var year  = val / 10000;
        var month = (val / 100) % 100;
        var day   = val % 100;

        if (month == 0) month = 1;
        if (day   == 0) day   = 1;

        try { return new DateOnly(year, month, day); }
        catch { return null; }
    }

    private static Date ToProtoDate(DateOnly d) =>
        new() { Year = d.Year, Month = d.Month, Day = d.Day };

    // ── Default-value parsers ──────────────────────────────────────────────────

    private static PlayingSurfaceType ParseDefaultSurface(string raw) => raw switch
    {
        "ArtificialTurf" => PlayingSurfaceType.ArtificialTurf,
        "Hybrid"         => PlayingSurfaceType.Hybrid,
        _                => PlayingSurfaceType.NaturalGrass,
    };

    /// <summary>
    /// Parses an integer that may be comma-formatted (e.g. "48,000" or "48000").
    /// </summary>
    private static bool TryParseInt(string raw, out int value) =>
        int.TryParse(raw, NumberStyles.Integer | NumberStyles.AllowThousands,
            CultureInfo.InvariantCulture, out value);

    private static StadiumType ParseDefaultRoofType(string raw) => raw switch
    {
        "FixedRoof"       => StadiumType.FixedRoof,
        "RetractableRoof" => StadiumType.RetractableRoof,
        _                 => StadiumType.OpenAir,
    };
}
