using Baseball.Contracts.Team.V1;
using FluentValidation;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Application.Commands.Team.AddTeamAlias;
using TeamService.Application.Commands.Team.AssignTeamExternalId;
using TeamService.Application.Commands.Team.ChangeTeamIdentity;
using TeamService.Application.Commands.Team.PromoteTeamAliasToPrimary;
using TeamService.Application.Commands.Team.RegisterTeam;
using TeamService.Application.Commands.Team.RemoveTeamAlias;
using TeamService.Application.Commands.Team.RemoveTeamExternalId;
using TeamService.Domain.ValueObjects;
using TeamService.Presentation.Extensions;
using DomainTeamExternalId = TeamService.Domain.ValueObjects.TeamExternalId;

namespace TeamService.Presentation.GRPC.Team;

public class TeamCommandGrpcService(
    IServiceProvider _serviceProvider,
    IValidator<RegisterTeamRequest>                 _registerValidator,
    IValidator<ChangeTeamIdentityRequest>           _changeIdentityValidator,
    IValidator<AssignTeamExternalIdRequest>         _assignExternalIdValidator,
    IValidator<RemoveTeamExternalIdRequest>         _removeExternalIdValidator,
    IValidator<AddTeamAliasRequest>                 _addAliasValidator,
    IValidator<RemoveTeamAliasRequest>              _removeAliasValidator,
    IValidator<PromoteTeamAliasToPrimaryRequest>    _promoteAliasValidator)
    : TeamCommandService.TeamCommandServiceBase
{
    public override async Task<RegisterTeamResponse> RegisterTeam(
        RegisterTeamRequest request, ServerCallContext context)
    {
        var validation = _registerValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();

        var command = new RegisterTeamCommand(
            City:             string.IsNullOrEmpty(request.City) ? null : request.City,
            Nickname:         request.Nickname,
            Abbreviation:     request.Abbreviation,
            EffectiveFrom:    request.EffectiveFrom.ToDateOnly(),
            InitialExternalIds: request.InitialExternalIds
                .Select(e => new DomainTeamExternalId(e.Source.ToDomain(), e.Value))
                .ToList());

        var result = await Handler<RegisterTeamCommand, TeamId>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RegisterTeamResponse { TeamId = result.Value.Value.ToString() };
    }

    public override async Task<ChangeTeamIdentityResponse> ChangeTeamIdentity(
        ChangeTeamIdentityRequest request, ServerCallContext context)
    {
        var validation = _changeIdentityValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();

        var command = new ChangeTeamIdentityCommand(
            TeamId:        ParseTeamId(request.TeamId),
            City:          string.IsNullOrEmpty(request.City) ? null : request.City,
            Nickname:      request.Nickname,
            Abbreviation:  request.Abbreviation,
            EffectiveFrom: request.EffectiveFrom.ToDateOnly(),
            ChangeReason:  request.ChangeReason.ToDomain());

        var result = await Handler<ChangeTeamIdentityCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new ChangeTeamIdentityResponse();
    }

    public override async Task<AssignTeamExternalIdResponse> AssignTeamExternalId(
        AssignTeamExternalIdRequest request, ServerCallContext context)
    {
        var validation = _assignExternalIdValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();

        var command = new AssignTeamExternalIdCommand(
            TeamId:     ParseTeamId(request.TeamId),
            ExternalId: new DomainTeamExternalId(request.ExternalId.Source.ToDomain(), request.ExternalId.Value));

        var result = await Handler<AssignTeamExternalIdCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new AssignTeamExternalIdResponse();
    }

    public override async Task<RemoveTeamExternalIdResponse> RemoveTeamExternalId(
        RemoveTeamExternalIdRequest request, ServerCallContext context)
    {
        var validation = _removeExternalIdValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();

        var command = new RemoveTeamExternalIdCommand(
            TeamId: ParseTeamId(request.TeamId),
            Source: request.Source.ToDomain());

        var result = await Handler<RemoveTeamExternalIdCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RemoveTeamExternalIdResponse();
    }

    public override async Task<AddTeamAliasResponse> AddTeamAlias(
        AddTeamAliasRequest request, ServerCallContext context)
    {
        var validation = _addAliasValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();

        var command = new AddTeamAliasCommand(
            TeamId: ParseTeamId(request.TeamId),
            Value:  request.Value,
            Source: string.IsNullOrEmpty(request.Source) ? null : request.Source);

        var result = await Handler<AddTeamAliasCommand, TeamAliasId>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new AddTeamAliasResponse { AliasId = result.Value.Value.ToString() };
    }

    public override async Task<RemoveTeamAliasResponse> RemoveTeamAlias(
        RemoveTeamAliasRequest request, ServerCallContext context)
    {
        var validation = _removeAliasValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();

        var command = new RemoveTeamAliasCommand(
            TeamId:  ParseTeamId(request.TeamId),
            AliasId: TeamAliasId.FromGuid(Guid.Parse(request.AliasId)));

        var result = await Handler<RemoveTeamAliasCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RemoveTeamAliasResponse();
    }

    public override async Task<PromoteTeamAliasToPrimaryResponse> PromoteTeamAliasToPrimary(
        PromoteTeamAliasToPrimaryRequest request, ServerCallContext context)
    {
        var validation = _promoteAliasValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();

        var command = new PromoteTeamAliasToPrimaryCommand(
            TeamId:  ParseTeamId(request.TeamId),
            AliasId: TeamAliasId.FromGuid(Guid.Parse(request.AliasId)));

        var result = await Handler<PromoteTeamAliasToPrimaryCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new PromoteTeamAliasToPrimaryResponse();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static TeamId ParseTeamId(string raw) => TeamId.FromGuid(Guid.Parse(raw));

    private ICommandHandler<TCommand> Handler<TCommand>() where TCommand : ICommand =>
        _serviceProvider.GetRequiredService<ICommandHandler<TCommand>>();

    private ICommandHandler<TCommand, TResponse> Handler<TCommand, TResponse>()
        where TCommand : ICommand<TResponse> =>
        _serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>();
}
