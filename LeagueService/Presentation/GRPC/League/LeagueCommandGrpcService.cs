using Baseball.Contracts.League.V1;
using FluentValidation;
using Grpc.Core;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Application.Commands.League.AddConference;
using LeagueService.Application.Commands.League.AddDivision;
using LeagueService.Application.Commands.League.AddLeagueStructure;
using LeagueService.Application.Commands.League.AssignLeagueExternalId;
using LeagueService.Application.Commands.League.DeactivateLeagueStructure;
using LeagueService.Application.Commands.League.RegisterLeague;
using LeagueService.Application.Commands.League.RemoveLeagueExternalId;
using LeagueService.Application.Commands.League.RenameConference;
using LeagueService.Application.Commands.League.RenameDivision;
using LeagueService.Application.Commands.League.RenameLeague;
using LeagueService.Domain.ValueObjects;
using LeagueService.Presentation.Extensions;
using Microsoft.Extensions.DependencyInjection;

namespace LeagueService.Presentation.GRPC.League;

public class LeagueCommandGrpcService(
    IServiceProvider _serviceProvider,
    IValidator<RegisterLeagueRequest>              _registerValidator,
    IValidator<AddLeagueStructureRequest>          _addStructureValidator,
    IValidator<DeactivateLeagueStructureRequest>   _deactivateStructureValidator,
    IValidator<AddConferenceRequest>               _addConferenceValidator,
    IValidator<AddDivisionRequest>                 _addDivisionValidator,
    IValidator<RenameLeagueRequest>                _renameLeagueValidator,
    IValidator<RenameConferenceRequest>            _renameConferenceValidator,
    IValidator<RenameDivisionRequest>              _renameDivisionValidator,
    IValidator<AssignLeagueExternalIdRequest>      _assignExternalIdValidator,
    IValidator<RemoveLeagueExternalIdRequest>      _removeExternalIdValidator)
    : LeagueCommandService.LeagueCommandServiceBase
{
    public override async Task<RegisterLeagueResponse> RegisterLeague(
        RegisterLeagueRequest request, ServerCallContext context)
    {
        _registerValidator.EnsureValid(request);

        var command = new RegisterLeagueCommand(request.Name, request.Abbreviation);
        var result = await Handler<RegisterLeagueCommand, LeagueId>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RegisterLeagueResponse { LeagueId = result.Value.Value.ToString() };
    }

    public override async Task<AddLeagueStructureResponse> AddLeagueStructure(
        AddLeagueStructureRequest request, ServerCallContext context)
    {
        _addStructureValidator.EnsureValid(request);

        var command = new AddLeagueStructureCommand(
            ParseLeagueId(request.LeagueId),
            request.EffectiveFrom.ToDateOnly());

        var result = await Handler<AddLeagueStructureCommand, LeagueStructureId>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new AddLeagueStructureResponse { StructureId = result.Value.Value.ToString() };
    }

    public override async Task<DeactivateLeagueStructureResponse> DeactivateLeagueStructure(
        DeactivateLeagueStructureRequest request, ServerCallContext context)
    {
        _deactivateStructureValidator.EnsureValid(request);

        var command = new DeactivateLeagueStructureCommand(
            ParseLeagueId(request.LeagueId),
            LeagueStructureId.FromGuid(Guid.Parse(request.StructureId)),
            request.EffectiveTo.ToDateOnly());

        var result = await Handler<DeactivateLeagueStructureCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new DeactivateLeagueStructureResponse();
    }

    public override async Task<AddConferenceResponse> AddConference(
        AddConferenceRequest request, ServerCallContext context)
    {
        _addConferenceValidator.EnsureValid(request);

        var command = new AddConferenceCommand(
            ParseLeagueId(request.LeagueId),
            LeagueStructureId.FromGuid(Guid.Parse(request.StructureId)),
            request.Name);

        var result = await Handler<AddConferenceCommand, ConferenceId>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new AddConferenceResponse { ConferenceId = result.Value.Value.ToString() };
    }

    public override async Task<AddDivisionResponse> AddDivision(
        AddDivisionRequest request, ServerCallContext context)
    {
        _addDivisionValidator.EnsureValid(request);

        var command = new AddDivisionCommand(
            ParseLeagueId(request.LeagueId),
            LeagueStructureId.FromGuid(Guid.Parse(request.StructureId)),
            ConferenceId.FromGuid(Guid.Parse(request.ConferenceId)),
            request.Name);

        var result = await Handler<AddDivisionCommand, DivisionId>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new AddDivisionResponse { DivisionId = result.Value.Value.ToString() };
    }

    public override async Task<RenameLeagueResponse> RenameLeague(
        RenameLeagueRequest request, ServerCallContext context)
    {
        _renameLeagueValidator.EnsureValid(request);

        var command = new RenameLeagueCommand(ParseLeagueId(request.LeagueId), request.NewName);
        var result = await Handler<RenameLeagueCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RenameLeagueResponse();
    }

    public override async Task<RenameConferenceResponse> RenameConference(
        RenameConferenceRequest request, ServerCallContext context)
    {
        _renameConferenceValidator.EnsureValid(request);

        var command = new RenameConferenceCommand(
            ParseLeagueId(request.LeagueId),
            ConferenceId.FromGuid(Guid.Parse(request.ConferenceId)),
            request.NewName);

        var result = await Handler<RenameConferenceCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RenameConferenceResponse();
    }

    public override async Task<RenameDivisionResponse> RenameDivision(
        RenameDivisionRequest request, ServerCallContext context)
    {
        _renameDivisionValidator.EnsureValid(request);

        var command = new RenameDivisionCommand(
            ParseLeagueId(request.LeagueId),
            DivisionId.FromGuid(Guid.Parse(request.DivisionId)),
            request.NewName);

        var result = await Handler<RenameDivisionCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RenameDivisionResponse();
    }

    public override async Task<AssignLeagueExternalIdResponse> AssignLeagueExternalId(
        AssignLeagueExternalIdRequest request, ServerCallContext context)
    {
        _assignExternalIdValidator.EnsureValid(request);

        var command = new AssignLeagueExternalIdCommand(
            ParseLeagueId(request.LeagueId),
            request.Source.ToDomain(),
            request.Value);

        var result = await Handler<AssignLeagueExternalIdCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new AssignLeagueExternalIdResponse();
    }

    public override async Task<RemoveLeagueExternalIdResponse> RemoveLeagueExternalId(
        RemoveLeagueExternalIdRequest request, ServerCallContext context)
    {
        _removeExternalIdValidator.EnsureValid(request);

        var command = new RemoveLeagueExternalIdCommand(
            ParseLeagueId(request.LeagueId),
            request.Source.ToDomain());

        var result = await Handler<RemoveLeagueExternalIdCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RemoveLeagueExternalIdResponse();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private static LeagueId ParseLeagueId(string raw) => LeagueId.FromGuid(Guid.Parse(raw));

    private ICommandHandler<TCommand> Handler<TCommand>() where TCommand : ICommand =>
        _serviceProvider.GetRequiredService<ICommandHandler<TCommand>>();

    private ICommandHandler<TCommand, TResponse> Handler<TCommand, TResponse>()
        where TCommand : ICommand<TResponse> =>
        _serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>();
}
