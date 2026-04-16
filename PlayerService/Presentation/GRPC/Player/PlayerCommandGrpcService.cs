using Baseball.Contracts.Player.V1;
using FluentValidation;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Application.Commands.Player.AddPlayerAlias;
using PlayerService.Application.Commands.Player.AssignPlayerExternalId;
using PlayerService.Application.Commands.Player.ChangePlayerStatus;
using PlayerService.Application.Commands.Player.InsertPlayerStatusPeriod;
using PlayerService.Application.Commands.Player.PromotePlayerAliasToPrimary;
using PlayerService.Application.Commands.Player.RegisterPlayer;
using PlayerService.Application.Commands.Player.RemovePlayerAlias;
using PlayerService.Application.Commands.Player.RemovePlayerExternalId;
using PlayerService.Application.Commands.Player.RemovePlayerStatusPeriod;
using PlayerService.Application.Commands.Player.UpdatePlayerCoreAttributes;
using PlayerService.Domain.ValueObjects;
using PlayerService.Presentation.Extensions;
using DomainPlayerExternalId = PlayerService.Domain.ValueObjects.PlayerExternalId;

namespace PlayerService.Presentation.GRPC.Player;

public class PlayerCommandGrpcService(
    IServiceProvider _serviceProvider,
    IValidator<RegisterPlayerRequest>                _registerValidator,
    IValidator<UpdatePlayerCoreAttributesRequest>    _updateValidator,
    IValidator<AssignPlayerExternalIdRequest>        _assignExternalIdValidator,
    IValidator<RemovePlayerExternalIdRequest>        _removeExternalIdValidator,
    IValidator<AddPlayerAliasRequest>                _addAliasValidator,
    IValidator<RemovePlayerAliasRequest>             _removeAliasValidator,
    IValidator<PromotePlayerAliasToPrimaryRequest>   _promoteAliasValidator,
    IValidator<ChangePlayerStatusRequest>            _changeStatusValidator,
    IValidator<InsertPlayerStatusPeriodRequest>      _insertStatusPeriodValidator,
    IValidator<RemovePlayerStatusPeriodRequest>      _removeStatusPeriodValidator)
    : PlayerCommandService.PlayerCommandServiceBase
{
    public override async Task<RegisterPlayerResponse> RegisterPlayer(
        RegisterPlayerRequest request, ServerCallContext context)
    {
        _registerValidator.EnsureValid(request);

        var command = new RegisterPlayerCommand(
            Name:               request.FullName.ToDomain(),
            DateOfBirth:        request.DateOfBirth.ToDateOnly(),
            BirthCity:          request.BirthCity.ToDomain(),
            BattingHandedness:  request.BattingHandedness.ToDomain(),
            ThrowingHandedness: request.ThrowingHandedness.ToDomain(),
            HeightInches:       request.HeightInches == 0 ? null : request.HeightInches,
            DebutDate:          request.DebutDate.ToDateOnlyOrNull(),
            InitialExternalIds: request.InitialExternalIds
                .Select(e => new DomainPlayerExternalId(e.Source.ToDomain(), e.Value))
                .ToList());

        var result = await Handler<RegisterPlayerCommand, PlayerId>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RegisterPlayerResponse { PlayerId = result.Value.Value.ToString() };
    }

    public override async Task<UpdatePlayerCoreAttributesResponse> UpdatePlayerCoreAttributes(
        UpdatePlayerCoreAttributesRequest request, ServerCallContext context)
    {
        _updateValidator.EnsureValid(request);

        var command = new UpdatePlayerCoreAttributesCommand(
            PlayerId:     ParsePlayerId(request.PlayerId),
            Name:         request.FullName is null ? null : request.FullName.ToDomain(),
            BirthCity:    request.BirthCity is null ? null : request.BirthCity.ToDomain(),
            HeightInches: request.HeightInches == 0 ? null : request.HeightInches,
            DebutDate:    request.DebutDate.ToDateOnlyOrNull());

        var result = await Handler<UpdatePlayerCoreAttributesCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new UpdatePlayerCoreAttributesResponse();
    }

    public override async Task<AssignPlayerExternalIdResponse> AssignPlayerExternalId(
        AssignPlayerExternalIdRequest request, ServerCallContext context)
    {
        _assignExternalIdValidator.EnsureValid(request);

        var command = new AssignPlayerExternalIdCommand(
            PlayerId:   ParsePlayerId(request.PlayerId),
            ExternalId: new DomainPlayerExternalId(request.ExternalId.Source.ToDomain(), request.ExternalId.Value));

        var result = await Handler<AssignPlayerExternalIdCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new AssignPlayerExternalIdResponse();
    }

    public override async Task<RemovePlayerExternalIdResponse> RemovePlayerExternalId(
        RemovePlayerExternalIdRequest request, ServerCallContext context)
    {
        _removeExternalIdValidator.EnsureValid(request);

        var command = new RemovePlayerExternalIdCommand(
            PlayerId: ParsePlayerId(request.PlayerId),
            Source:   request.Source.ToDomain());

        var result = await Handler<RemovePlayerExternalIdCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RemovePlayerExternalIdResponse();
    }

    public override async Task<AddPlayerAliasResponse> AddPlayerAlias(
        AddPlayerAliasRequest request, ServerCallContext context)
    {
        _addAliasValidator.EnsureValid(request);

        var command = new AddPlayerAliasCommand(
            PlayerId: ParsePlayerId(request.PlayerId),
            Value:    request.Value,
            Source:   string.IsNullOrEmpty(request.Source) ? null : request.Source);

        var result = await Handler<AddPlayerAliasCommand, PlayerAliasId>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new AddPlayerAliasResponse { AliasId = result.Value.Value.ToString() };
    }

    public override async Task<RemovePlayerAliasResponse> RemovePlayerAlias(
        RemovePlayerAliasRequest request, ServerCallContext context)
    {
        _removeAliasValidator.EnsureValid(request);

        var command = new RemovePlayerAliasCommand(
            PlayerId: ParsePlayerId(request.PlayerId),
            AliasId:  PlayerAliasId.FromGuid(Guid.Parse(request.AliasId)));

        var result = await Handler<RemovePlayerAliasCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RemovePlayerAliasResponse();
    }

    public override async Task<PromotePlayerAliasToPrimaryResponse> PromotePlayerAliasToPrimary(
        PromotePlayerAliasToPrimaryRequest request, ServerCallContext context)
    {
        _promoteAliasValidator.EnsureValid(request);

        var command = new PromotePlayerAliasToPrimaryCommand(
            PlayerId: ParsePlayerId(request.PlayerId),
            AliasId:  PlayerAliasId.FromGuid(Guid.Parse(request.AliasId)));

        var result = await Handler<PromotePlayerAliasToPrimaryCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new PromotePlayerAliasToPrimaryResponse();
    }

    public override async Task<ChangePlayerStatusResponse> ChangePlayerStatus(
        ChangePlayerStatusRequest request, ServerCallContext context)
    {
        _changeStatusValidator.EnsureValid(request);

        var command = new ChangePlayerStatusCommand(
            PlayerId:      ParsePlayerId(request.PlayerId),
            NewStatus:     request.NewStatus.ToDomain(),
            EffectiveFrom: request.EffectiveFrom.ToDateOnly());

        var result = await Handler<ChangePlayerStatusCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new ChangePlayerStatusResponse();
    }

    public override async Task<InsertPlayerStatusPeriodResponse> InsertPlayerStatusPeriod(
        InsertPlayerStatusPeriodRequest request, ServerCallContext context)
    {
        _insertStatusPeriodValidator.EnsureValid(request);

        var command = new InsertPlayerStatusPeriodCommand(
            PlayerId:      ParsePlayerId(request.PlayerId),
            Status:        request.Status.ToDomain(),
            EffectiveFrom: request.EffectiveFrom.ToDateOnly(),
            EffectiveTo:   request.EffectiveTo.ToDateOnlyOrNull());

        var result = await Handler<InsertPlayerStatusPeriodCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new InsertPlayerStatusPeriodResponse();
    }

    public override async Task<RemovePlayerStatusPeriodResponse> RemovePlayerStatusPeriod(
        RemovePlayerStatusPeriodRequest request, ServerCallContext context)
    {
        _removeStatusPeriodValidator.EnsureValid(request);

        var command = new RemovePlayerStatusPeriodCommand(
            PlayerId: ParsePlayerId(request.PlayerId),
            PeriodId: PlayerStatusPeriodId.FromGuid(Guid.Parse(request.PeriodId)));

        var result = await Handler<RemovePlayerStatusPeriodCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RemovePlayerStatusPeriodResponse();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static PlayerId ParsePlayerId(string raw) => PlayerId.FromGuid(Guid.Parse(raw));

    private ICommandHandler<TCommand> Handler<TCommand>() where TCommand : ICommand =>
        _serviceProvider.GetRequiredService<ICommandHandler<TCommand>>();

    private ICommandHandler<TCommand, TResponse> Handler<TCommand, TResponse>()
        where TCommand : ICommand<TResponse> =>
        _serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>();
}
