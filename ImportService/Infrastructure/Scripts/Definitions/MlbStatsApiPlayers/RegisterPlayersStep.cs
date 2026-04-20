using Baseball.Contracts.Player.V1;
using Grpc.Core;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Domain.Enums;
using ImportService.Infrastructure.ExternalApis.MlbStatsApi;

namespace ImportService.Infrastructure.Scripts.Definitions.MlbStatsApiPlayers;

public sealed class RegisterPlayersStep(
    MlbStatsApiClient                              _mlbClient,
    PlayerCommandService.PlayerCommandServiceClient _commandClient,
    PlayerQueryService.PlayerQueryServiceClient     _queryClient) : IScriptStep<MlbStatsApiPlayersParams>
{
    public string Name => "RegisterPlayers";

    public async Task ExecuteAsync(
        ScriptExecutionContext<MlbStatsApiPlayersParams> context,
        CancellationToken ct)
    {
        var p = context.Parameters;

        if (p.SeasonFrom <= 0 || p.SeasonTo <= 0 || p.SeasonFrom > p.SeasonTo)
        {
            await context.Progress.PostMessageAsync(
                $"Invalid season range: seasonFrom={p.SeasonFrom}, seasonTo={p.SeasonTo}. " +
                "Both must be positive and seasonFrom must be <= seasonTo.", ct);
            return;
        }

        // ── Fetch and deduplicate players across all requested seasons ─────────
        var players = new Dictionary<int, MlbStatsApiPlayerDto>();
        for (var season = p.SeasonFrom; season <= p.SeasonTo; season++)
        {
            ct.ThrowIfCancellationRequested();
            await context.Progress.PostMessageAsync($"Fetching season {season}…", ct);

            var batch = await _mlbClient.GetPlayersForSeasonAsync(season, ct);
            foreach (var player in batch)
                players.TryAdd(player.Id, player);
        }

        await context.Progress.SetTotalAsync(players.Count, ct);
        await context.Progress.PostMessageAsync(
            $"Fetched {players.Count} unique players across seasons {p.SeasonFrom}–{p.SeasonTo}.", ct);

        // ── Register each player ──────────────────────────────────────────────
        foreach (var player in players.Values)
        {
            ct.ThrowIfCancellationRequested();

            // ── Validate required biographical fields ──────────────────────────
            if (string.IsNullOrWhiteSpace(player.BirthDate) ||
                !DateOnly.TryParse(player.BirthDate, out var dob))
            {
                await context.Progress.RecordItemAsync(false,
                    player.Id.ToString(),
                    $"ID={player.Id} ({player.FirstName} {player.LastName}): " +
                    $"missing or unparseable birthDate '{player.BirthDate}'.", ct);
                if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
                continue;
            }

            if (string.IsNullOrWhiteSpace(player.BirthCity) ||
                string.IsNullOrWhiteSpace(player.BirthCountry))
            {
                await context.Progress.RecordItemAsync(false,
                    player.Id.ToString(),
                    $"ID={player.Id} ({player.FirstName} {player.LastName}): " +
                    "missing birthCity or birthCountry.", ct);
                if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
                continue;
            }

            // ── Conflict check ─────────────────────────────────────────────────
            if (context.Configuration.ConflictMode != ConflictMode.Blind)
            {
                bool exists;
                try
                {
                    await _queryClient.GetPlayerByExternalIdAsync(
                        new GetPlayerByExternalIdRequest
                        {
                            Source = PlayerExternalIdSource.MlbStatsApi,
                            Value  = player.Id.ToString(),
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
                            await context.Progress.RecordItemAsync(true, player.Id.ToString(), null, ct);
                            continue;

                        case ConflictMode.UpdateExisting:
                            await context.Progress.PostMessageAsync(
                                $"ID={player.Id}: UpdateExisting not supported for players; skipping.", ct);
                            await context.Progress.RecordItemAsync(true, player.Id.ToString(), null, ct);
                            continue;

                        case ConflictMode.FailOnConflict:
                            await context.Progress.RecordItemAsync(false,
                                player.Id.ToString(),
                                $"ID={player.Id}: conflict — player already registered.", ct);
                            if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
                            continue;
                    }
                }
            }

            // ── Build and issue RegisterPlayer request ─────────────────────────
            var request = new RegisterPlayerRequest
            {
                FullName = new FullName
                {
                    First  = player.FirstName,
                    Middle = player.MiddleName ?? "",
                    Last   = player.LastName,
                },
                DateOfBirth = ToProtoDate(dob),
                BirthCity = new BirthCity
                {
                    City    = player.BirthCity,
                    Region  = player.BirthStateProvince ?? "",
                    Country = player.BirthCountry,
                },
                BattingHandedness = player.BatSide?.Code switch
                {
                    "L" => BattingHandedness.Left,
                    "R" => BattingHandedness.Right,
                    "S" => BattingHandedness.Switch,
                    _   => BattingHandedness.Unspecified,
                },
                ThrowingHandedness = player.PitchHand?.Code switch
                {
                    "L" => ThrowingHandedness.Left,
                    "R" => ThrowingHandedness.Right,
                    "S" => ThrowingHandedness.Switch,
                    "B" => ThrowingHandedness.Switch,
                    _   => ThrowingHandedness.Unspecified,
                },
                HeightInches = ParseHeight(player.Height),
            };

            if (!string.IsNullOrWhiteSpace(player.MlbDebutDate) &&
                DateOnly.TryParse(player.MlbDebutDate, out var debut))
                request.DebutDate = ToProtoDate(debut);

            request.InitialExternalIds.Add(new PlayerExternalId
            {
                Source = PlayerExternalIdSource.MlbStatsApi,
                Value  = player.Id.ToString(),
            });

            try
            {
                await _commandClient.RegisterPlayerAsync(request, cancellationToken: ct);
                await context.Progress.RecordItemAsync(true, player.Id.ToString(), null, ct);
            }
            catch (RpcException ex) when (
                ex.StatusCode == StatusCode.AlreadyExists &&
                context.Configuration.ConflictMode == ConflictMode.Blind)
            {
                await context.Progress.RecordItemAsync(false,
                    player.Id.ToString(),
                    $"ID={player.Id}: ALREADY_EXISTS in Blind mode — use SkipExisting on re-runs.", ct);
                if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
            }
            catch (RpcException ex)
            {
                await context.Progress.RecordItemAsync(false,
                    player.Id.ToString(),
                    $"ID={player.Id} ({player.FirstName} {player.LastName}): " +
                    $"RegisterPlayer failed — {ex.Status.Detail}", ct);
                if (context.Configuration.FailureMode == FailureMode.StopOnFirstFailure) return;
            }
        }
    }

    private static Date ToProtoDate(DateOnly d) =>
        new() { Year = d.Year, Month = d.Month, Day = d.Day };

    /// <summary>
    /// Parses an MLB Stats API height string such as <c>"6' 4\""</c> into total inches.
    /// Returns 0 (proto default for unset int32) if absent or unparseable.
    /// </summary>
    private static int ParseHeight(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return 0;
        // Format: "6' 4\"" — split on the foot marker
        var parts = raw.Split('\'');
        if (parts.Length != 2) return 0;
        if (!int.TryParse(parts[0].Trim(), out var feet)) return 0;
        var inchStr = parts[1].Replace("\"", "").Trim();
        if (!int.TryParse(inchStr, out var inches)) return 0;
        return feet * 12 + inches;
    }
}
