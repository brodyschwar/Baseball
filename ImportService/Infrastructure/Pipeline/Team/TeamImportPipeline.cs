using Baseball.Contracts.Team.V1;
using Grpc.Core;
using ImportService.Application.Abstractions.Pipeline;
using ImportService.Application.RowDtos;
using ImportService.Domain.Enums;

namespace ImportService.Infrastructure.Pipeline.Team;

public sealed class TeamImportPipeline(
    TeamCommandService.TeamCommandServiceClient _commandClient,
    TeamQueryService.TeamQueryServiceClient     _queryClient,
    ILogger<TeamImportPipeline>                 _logger) : IImportPipeline<TeamRowDto>
{
    public EntityType EntityType => EntityType.Team;

    public async Task<ResolvedAction> ResolveAsync(TeamRowDto row, ConflictMode mode, CancellationToken ct)
    {
        if (mode != ConflictMode.Blind)
        {
            bool exists;
            try
            {
                await _queryClient.GetTeamByExternalIdAsync(
                    new GetTeamByExternalIdRequest
                    {
                        Source = TeamExternalIdSource.MlbStatsApi,
                        Value  = row.ExternalId,
                    }, cancellationToken: ct);
                exists = true;
            }
            catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
            {
                exists = false;
            }

            if (exists)
            {
                return mode switch
                {
                    ConflictMode.SkipExisting =>
                        new SkipAction(EntityType, $"Team with external ID '{row.ExternalId}' already exists."),

                    ConflictMode.UpdateExisting => LogAndSkip(row.ExternalId),

                    ConflictMode.FailOnConflict =>
                        new FailAction(EntityType, $"Conflict: team with external ID '{row.ExternalId}' already registered."),

                    _ => new SkipAction(EntityType, $"Team with external ID '{row.ExternalId}' already exists."),
                };
            }
        }

        return new CreateAction(EntityType, BuildRequest(row));
    }

    public Task<ImportResult> LoadAsync(ResolvedAction action, CancellationToken ct)
    {
        if (action is not CreateAction create)
            return Task.FromResult(ImportResult.Success());

        return ExecuteCreateAsync((RegisterTeamRequest)create.Command, ct);
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private SkipAction LogAndSkip(string externalId)
    {
        _logger.LogWarning(
            "UpdateExisting is not supported for teams (no ChangeTeamIdentity import path yet); " +
            "skipping external ID '{ExternalId}'.", externalId);
        return new SkipAction(EntityType, $"UpdateExisting not supported; skipped '{externalId}'.");
    }

    private static RegisterTeamRequest BuildRequest(TeamRowDto row)
    {
        var request = new RegisterTeamRequest
        {
            City         = row.City ?? "",
            Nickname     = row.Nickname,
            Abbreviation = row.Abbreviation,
            EffectiveFrom = new Date
            {
                Year  = row.EffectiveFromYear,
                Month = row.EffectiveFromMonth,
                Day   = row.EffectiveFromDay,
            },
        };

        // Primary idempotency key from the job source
        request.InitialExternalIds.Add(new TeamExternalId
        {
            Source = TeamExternalIdSource.MlbStatsApi,
            Value  = row.ExternalId,
        });

        // Cross-source aliases (only when they differ from ExternalId)
        if (!string.IsNullOrWhiteSpace(row.MlbStatsApiId) &&
            row.MlbStatsApiId != row.ExternalId)
        {
            request.InitialExternalIds.Add(new TeamExternalId
            {
                Source = TeamExternalIdSource.MlbStatsApi,
                Value  = row.MlbStatsApiId,
            });
        }

        if (!string.IsNullOrWhiteSpace(row.RetrosheetId))
        {
            request.InitialExternalIds.Add(new TeamExternalId
            {
                Source = TeamExternalIdSource.Retrosheet,
                Value  = row.RetrosheetId,
            });
        }

        return request;
    }

    private async Task<ImportResult> ExecuteCreateAsync(RegisterTeamRequest request, CancellationToken ct)
    {
        try
        {
            await _commandClient.RegisterTeamAsync(request, cancellationToken: ct);
            return ImportResult.Success();
        }
        catch (RpcException ex)
        {
            return ImportResult.Failure($"RegisterTeam failed: {ex.Status.Detail}");
        }
    }
}
