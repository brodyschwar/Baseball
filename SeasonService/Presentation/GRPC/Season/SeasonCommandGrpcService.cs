using Baseball.Contracts.Season.V1;
using FluentValidation;
using Grpc.Core;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Application.ScheduledGame.CancelGame;
using SeasonService.Application.ScheduledGame.PostponeGame;
using SeasonService.Application.ScheduledGame.RescheduleGame;
using SeasonService.Application.ScheduledGame.ScheduleGame;
using SeasonService.Application.Season.AddTeamToSeason;
using SeasonService.Application.Season.CreateSeason;
using SeasonService.Application.Season.RemoveTeamFromSeason;
using SeasonService.Domain.ValueObjects;
using SeasonService.Presentation.Extensions;

namespace SeasonService.Presentation.GRPC.Season;

public class SeasonCommandGrpcService(
    IServiceProvider _serviceProvider,
    IValidator<CreateSeasonRequest>         _createSeasonValidator,
    IValidator<AddTeamToSeasonRequest>      _addTeamValidator,
    IValidator<RemoveTeamFromSeasonRequest> _removeTeamValidator,
    IValidator<ScheduleGameRequest>         _scheduleGameValidator,
    IValidator<RescheduleGameRequest>       _rescheduleGameValidator,
    IValidator<CancelGameRequest>           _cancelGameValidator,
    IValidator<PostponeGameRequest>         _postponeGameValidator)
    : SeasonCommandService.SeasonCommandServiceBase
{
    public override async Task<CreateSeasonResponse> CreateSeason(
        CreateSeasonRequest request, ServerCallContext context)
    {
        _createSeasonValidator.EnsureValid(request);

        var command = new CreateSeasonCommand(
            LeagueId: LeagueId.From(Guid.Parse(request.LeagueId)),
            Year:     request.Year);

        var result = await Handler<CreateSeasonCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new CreateSeasonResponse();
    }

    public override async Task<AddTeamToSeasonResponse> AddTeamToSeason(
        AddTeamToSeasonRequest request, ServerCallContext context)
    {
        _addTeamValidator.EnsureValid(request);

        var command = new AddTeamToSeasonCommand(
            LeagueId:   LeagueId.From(Guid.Parse(request.LeagueId)),
            Year:       request.Year,
            TeamId:     TeamId.From(Guid.Parse(request.TeamId)),
            DivisionId: DivisionId.From(Guid.Parse(request.DivisionId)));

        var result = await Handler<AddTeamToSeasonCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new AddTeamToSeasonResponse();
    }

    public override async Task<RemoveTeamFromSeasonResponse> RemoveTeamFromSeason(
        RemoveTeamFromSeasonRequest request, ServerCallContext context)
    {
        _removeTeamValidator.EnsureValid(request);

        var command = new RemoveTeamFromSeasonCommand(
            LeagueId: LeagueId.From(Guid.Parse(request.LeagueId)),
            Year:     request.Year,
            TeamId:   TeamId.From(Guid.Parse(request.TeamId)));

        var result = await Handler<RemoveTeamFromSeasonCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RemoveTeamFromSeasonResponse();
    }

    public override async Task<ScheduleGameResponse> ScheduleGame(
        ScheduleGameRequest request, ServerCallContext context)
    {
        _scheduleGameValidator.EnsureValid(request);

        var command = new ScheduleGameCommand(
            LeagueId:   LeagueId.From(Guid.Parse(request.LeagueId)),
            Year:       request.Year,
            HomeTeamId: TeamId.From(Guid.Parse(request.HomeTeamId)),
            AwayTeamId: TeamId.From(Guid.Parse(request.AwayTeamId)),
            StadiumId:  StadiumId.From(Guid.Parse(request.StadiumId)),
            ScheduledAt: request.ScheduledAt.ToDateTimeOffset(),
            GameType:   request.GameType.ToDomain());

        var result = await Handler<ScheduleGameCommand, ScheduledGameId>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new ScheduleGameResponse { ScheduledGameId = result.Value.Value.ToString() };
    }

    public override async Task<RescheduleGameResponse> RescheduleGame(
        RescheduleGameRequest request, ServerCallContext context)
    {
        _rescheduleGameValidator.EnsureValid(request);

        var command = new RescheduleGameCommand(
            GameId:        ScheduledGameId.From(Guid.Parse(request.ScheduledGameId)),
            NewScheduledAt: request.NewScheduledAt.ToDateTimeOffset());

        var result = await Handler<RescheduleGameCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RescheduleGameResponse();
    }

    public override async Task<CancelGameResponse> CancelGame(
        CancelGameRequest request, ServerCallContext context)
    {
        _cancelGameValidator.EnsureValid(request);

        var command = new CancelGameCommand(
            GameId: ScheduledGameId.From(Guid.Parse(request.ScheduledGameId)));

        var result = await Handler<CancelGameCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new CancelGameResponse();
    }

    public override async Task<PostponeGameResponse> PostponeGame(
        PostponeGameRequest request, ServerCallContext context)
    {
        _postponeGameValidator.EnsureValid(request);

        var command = new PostponeGameCommand(
            GameId: ScheduledGameId.From(Guid.Parse(request.ScheduledGameId)));

        var result = await Handler<PostponeGameCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new PostponeGameResponse();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private ICommandHandler<TCommand> Handler<TCommand>() where TCommand : ICommand =>
        _serviceProvider.GetRequiredService<ICommandHandler<TCommand>>();

    private ICommandHandler<TCommand, TResponse> Handler<TCommand, TResponse>()
        where TCommand : ICommand<TResponse> =>
        _serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>();
}
