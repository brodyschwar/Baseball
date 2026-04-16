using Baseball.Contracts.Team.V1;
using FluentValidation;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Presentation.Extensions;
using TeamService.Presentation.GRPC.Team.GetAllTeams;
using TeamService.Presentation.GRPC.Team.GetTeamByExternalId;
using TeamService.Presentation.GRPC.Team.GetTeamById;
using TeamService.Presentation.GRPC.Team.GetTeamIdentityOn;
using TeamService.Presentation.GRPC.Team.GetTeamsByIds;
using TeamService.Presentation.GRPC.Team.GetTeamSummariesByIds;
using TeamService.Presentation.GRPC.Team.ResolveTeamByName;

namespace TeamService.Presentation.GRPC.Team;

public class TeamQueryGrpcService(
    IServiceProvider _serviceProvider,
    IValidator<GetTeamByIdRequest>          _getByIdValidator,
    IValidator<GetTeamsByIdsRequest>        _getByIdsValidator,
    IValidator<GetTeamByExternalIdRequest>  _getByExternalIdValidator,
    IValidator<GetTeamIdentityOnRequest>    _getIdentityOnValidator,
    IValidator<ResolveTeamByNameRequest>            _resolveValidator,
    IValidator<GetTeamSummariesByIdsRequest>        _getTeamSummariesByIdsValidator)
    : TeamQueryService.TeamQueryServiceBase
{
    public override async Task<GetTeamByIdResponse> GetTeamById(
        GetTeamByIdRequest request, ServerCallContext context)
    {
        var validation = _getByIdValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();
        var query = new GetTeamByIdQuery(Guid.Parse(request.TeamId));
        var result = await Handler<GetTeamByIdQuery, GetTeamByIdResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetTeamsByIdsResponse> GetTeamsByIds(
        GetTeamsByIdsRequest request, ServerCallContext context)
    {
        var validation = _getByIdsValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();
        var query = new GetTeamsByIdsQuery(request.TeamIds.Select(Guid.Parse).ToList());
        var result = await Handler<GetTeamsByIdsQuery, GetTeamsByIdsResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetTeamByExternalIdResponse> GetTeamByExternalId(
        GetTeamByExternalIdRequest request, ServerCallContext context)
    {
        var validation = _getByExternalIdValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();
        var query = new GetTeamByExternalIdQuery(request.Source.ToDomain(), request.Value);
        var result = await Handler<GetTeamByExternalIdQuery, GetTeamByExternalIdResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetTeamIdentityOnResponse> GetTeamIdentityOn(
        GetTeamIdentityOnRequest request, ServerCallContext context)
    {
        var validation = _getIdentityOnValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();
        var query = new GetTeamIdentityOnQuery(Guid.Parse(request.TeamId), request.Date.ToDateOnly());
        var result = await Handler<GetTeamIdentityOnQuery, GetTeamIdentityOnResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<ResolveTeamByNameResponse> ResolveTeamByName(
        ResolveTeamByNameRequest request, ServerCallContext context)
    {
        var validation = _resolveValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();

        DateOnly? asOfDate = null;
        if (request.AsOfDate is { } d && !d.IsUnset())
            asOfDate = d.ToDateOnly();

        var query = new ResolveTeamByNameQuery(request.Name, asOfDate, request.Limit);
        var result = await Handler<ResolveTeamByNameQuery, ResolveTeamByNameResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetAllTeamsResponse> GetAllTeams(
        GetAllTeamsRequest request, ServerCallContext context)
    {
        DateOnly? asOfDate = null;
        if (request.AsOfDate is { } d && !d.IsUnset())
            asOfDate = d.ToDateOnly();

        var query = new GetAllTeamsQuery(asOfDate);
        var result = await Handler<GetAllTeamsQuery, GetAllTeamsResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetTeamSummariesByIdsResponse> GetTeamSummariesByIds(
        GetTeamSummariesByIdsRequest request, ServerCallContext context)
    {
        var validation = _getTeamSummariesByIdsValidator.ValidateRequest(request);
        if (validation.IsError) throw validation.Errors.ToRpcException();
        var query = new GetTeamSummariesByIdsQuery(request.TeamIds.Select(Guid.Parse).ToList());
        var result = await Handler<GetTeamSummariesByIdsQuery, GetTeamSummariesByIdsResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    private IQueryHandler<TQuery, TResponse> Handler<TQuery, TResponse>()
        where TQuery : IQuery<TResponse>
        where TResponse : notnull =>
        _serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
}
