using Baseball.Contracts.League.V1;
using FluentValidation;
using Grpc.Core;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Presentation.Extensions;
using LeagueService.Presentation.GRPC.League.GetAllLeagues;
using LeagueService.Presentation.GRPC.League.GetDivisionById;
using LeagueService.Presentation.GRPC.League.GetLeagueByExternalId;
using LeagueService.Presentation.GRPC.League.GetLeagueById;
using LeagueService.Presentation.GRPC.League.GetLeagueStructureOn;
using Microsoft.Extensions.DependencyInjection;

namespace LeagueService.Presentation.GRPC.League;

public class LeagueQueryGrpcService(
    IServiceProvider _serviceProvider,
    IValidator<GetLeagueByIdRequest>         _getByIdValidator,
    IValidator<GetLeagueByExternalIdRequest> _getByExternalIdValidator,
    IValidator<GetLeagueStructureOnRequest>  _getStructureOnValidator,
    IValidator<GetDivisionByIdRequest>       _getDivisionValidator)
    : LeagueQueryService.LeagueQueryServiceBase
{
    public override async Task<GetLeagueByIdResponse> GetLeagueById(
        GetLeagueByIdRequest request, ServerCallContext context)
    {
        _getByIdValidator.EnsureValid(request);

        var query = new GetLeagueByIdQuery(Guid.Parse(request.LeagueId));
        var result = await Handler<GetLeagueByIdQuery, GetLeagueByIdResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetLeagueByExternalIdResponse> GetLeagueByExternalId(
        GetLeagueByExternalIdRequest request, ServerCallContext context)
    {
        _getByExternalIdValidator.EnsureValid(request);

        var query = new GetLeagueByExternalIdQuery(request.Source.ToDomain(), request.Value);
        var result = await Handler<GetLeagueByExternalIdQuery, GetLeagueByExternalIdResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetLeagueStructureOnResponse> GetLeagueStructureOn(
        GetLeagueStructureOnRequest request, ServerCallContext context)
    {
        _getStructureOnValidator.EnsureValid(request);

        var query = new GetLeagueStructureOnQuery(
            Guid.Parse(request.LeagueId),
            request.Date.ToDateOnly());

        var result = await Handler<GetLeagueStructureOnQuery, GetLeagueStructureOnResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetAllLeaguesResponse> GetAllLeagues(
        GetAllLeaguesRequest request, ServerCallContext context)
    {
        var query = new GetAllLeaguesQuery();
        var result = await Handler<GetAllLeaguesQuery, GetAllLeaguesResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetDivisionByIdResponse> GetDivisionById(
        GetDivisionByIdRequest request, ServerCallContext context)
    {
        _getDivisionValidator.EnsureValid(request);

        var query = new GetDivisionByIdQuery(Guid.Parse(request.DivisionId));
        var result = await Handler<GetDivisionByIdQuery, GetDivisionByIdResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    private IQueryHandler<TQuery, TResponse> Handler<TQuery, TResponse>()
        where TQuery : IQuery<TResponse>
        where TResponse : notnull =>
        _serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
}
