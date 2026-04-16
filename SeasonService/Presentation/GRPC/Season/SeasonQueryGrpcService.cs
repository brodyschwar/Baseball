using Baseball.Contracts.Season.V1;
using FluentValidation;
using Grpc.Core;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Presentation.Extensions;
using SeasonService.Presentation.GRPC.Season.GetGamesOnDate;
using SeasonService.Presentation.GRPC.Season.GetMostRecentSeason;
using SeasonService.Presentation.GRPC.Season.GetScheduledGame;
using SeasonService.Presentation.GRPC.Season.GetSeason;
using SeasonService.Presentation.GRPC.Season.GetSeasonSchedule;
using SeasonService.Presentation.GRPC.Season.GetTeamSchedule;
using SeasonService.Presentation.GRPC.Season.GetTeamSeason;
using SeasonService.Presentation.GRPC.Season.ListSeasonsByLeague;
using ProtoGameType = Baseball.Contracts.Season.V1.GameType;

namespace SeasonService.Presentation.GRPC.Season;

public class SeasonQueryGrpcService(
    IServiceProvider _serviceProvider,
    IValidator<GetSeasonRequest>           _getSeasonValidator,
    IValidator<GetSeasonScheduleRequest>   _getSeasonScheduleValidator,
    IValidator<GetTeamSeasonRequest>       _getTeamSeasonValidator,
    IValidator<GetTeamScheduleRequest>     _getTeamScheduleValidator,
    IValidator<GetScheduledGameRequest>    _getScheduledGameValidator,
    IValidator<GetGamesOnDateRequest>      _getGamesOnDateValidator,
    IValidator<GetMostRecentSeasonRequest>     _getMostRecentSeasonValidator,
    IValidator<ListSeasonsByLeagueRequest>     _listSeasonsByLeagueValidator)
    : SeasonQueryService.SeasonQueryServiceBase
{
    public override async Task<GetSeasonResponse> GetSeason(
        GetSeasonRequest request, ServerCallContext context)
    {
        _getSeasonValidator.EnsureValid(request);

        var query = new GetSeasonQuery(Guid.Parse(request.LeagueId), request.Year);
        var result = await Handler<GetSeasonQuery, GetSeasonResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetSeasonScheduleResponse> GetSeasonSchedule(
        GetSeasonScheduleRequest request, ServerCallContext context)
    {
        _getSeasonScheduleValidator.EnsureValid(request);

        var filter = request.GameTypeFilter == ProtoGameType.Unspecified
            ? null
            : (SeasonService.Domain.Enums.GameType?)request.GameTypeFilter.ToDomain();

        var query = new GetSeasonScheduleQuery(Guid.Parse(request.LeagueId), request.Year, filter);
        var result = await Handler<GetSeasonScheduleQuery, GetSeasonScheduleResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetTeamSeasonResponse> GetTeamSeason(
        GetTeamSeasonRequest request, ServerCallContext context)
    {
        _getTeamSeasonValidator.EnsureValid(request);

        var query = new GetTeamSeasonQuery(
            Guid.Parse(request.TeamId),
            Guid.Parse(request.LeagueId),
            request.Year);

        var result = await Handler<GetTeamSeasonQuery, GetTeamSeasonResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetTeamScheduleResponse> GetTeamSchedule(
        GetTeamScheduleRequest request, ServerCallContext context)
    {
        _getTeamScheduleValidator.EnsureValid(request);

        var filter = request.GameTypeFilter == ProtoGameType.Unspecified
            ? null
            : (SeasonService.Domain.Enums.GameType?)request.GameTypeFilter.ToDomain();

        var query = new GetTeamScheduleQuery(
            Guid.Parse(request.LeagueId),
            request.Year,
            Guid.Parse(request.TeamId),
            filter);

        var result = await Handler<GetTeamScheduleQuery, GetTeamScheduleResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetScheduledGameResponse> GetScheduledGame(
        GetScheduledGameRequest request, ServerCallContext context)
    {
        _getScheduledGameValidator.EnsureValid(request);

        var query = new GetScheduledGameQuery(Guid.Parse(request.ScheduledGameId));
        var result = await Handler<GetScheduledGameQuery, GetScheduledGameResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetGamesOnDateResponse> GetGamesOnDate(
        GetGamesOnDateRequest request, ServerCallContext context)
    {
        _getGamesOnDateValidator.EnsureValid(request);

        var date = new DateOnly(request.Date.Year, request.Date.Month, request.Date.Day);
        var query = new GetGamesOnDateQuery(Guid.Parse(request.LeagueId), request.Year, date);
        var result = await Handler<GetGamesOnDateQuery, GetGamesOnDateResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetMostRecentSeasonResponse> GetMostRecentSeason(
        GetMostRecentSeasonRequest request, ServerCallContext context)
    {
        _getMostRecentSeasonValidator.EnsureValid(request);

        var query = new GetMostRecentSeasonQuery(Guid.Parse(request.LeagueId));
        var result = await Handler<GetMostRecentSeasonQuery, GetMostRecentSeasonResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<ListSeasonsByLeagueResponse> ListSeasonsByLeague(
        ListSeasonsByLeagueRequest request, ServerCallContext context)
    {
        _listSeasonsByLeagueValidator.EnsureValid(request);

        var query = new ListSeasonsByLeagueQuery(Guid.Parse(request.LeagueId));
        var result = await Handler<ListSeasonsByLeagueQuery, ListSeasonsByLeagueResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    private IQueryHandler<TQuery, TResponse> Handler<TQuery, TResponse>()
        where TQuery : IQuery<TResponse>
        where TResponse : notnull =>
        _serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
}
