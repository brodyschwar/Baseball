using Baseball.Contracts.Player.V1;
using FluentValidation;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Presentation.Extensions;
using PlayerService.Presentation.GRPC.Player.GetPlayerByExternalId;
using PlayerService.Presentation.GRPC.Player.GetPlayerById;
using PlayerService.Presentation.GRPC.Player.GetPlayerStatusHistory;
using PlayerService.Presentation.GRPC.Player.GetPlayersByIds;
using PlayerService.Presentation.GRPC.Player.ResolvePlayerByName;
using PlayerService.Presentation.GRPC.Player.WasPlayerActiveOn;

namespace PlayerService.Presentation.GRPC.Player;

public class PlayerQueryGrpcService(
    IServiceProvider _serviceProvider,
    IValidator<ResolvePlayerByNameRequest> _resolveValidator)
    : PlayerQueryService.PlayerQueryServiceBase
{
    public override async Task<GetPlayerByIdResponse> GetPlayerById(
        GetPlayerByIdRequest request, ServerCallContext context)
    {
        var query = new GetPlayerByIdQuery(Guid.Parse(request.PlayerId));
        var result = await Handler<GetPlayerByIdQuery, GetPlayerByIdResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetPlayersByIdsResponse> GetPlayersByIds(
        GetPlayersByIdsRequest request, ServerCallContext context)
    {
        var query = new GetPlayersByIdsQuery(request.PlayerIds.Select(Guid.Parse).ToList());
        var result = await Handler<GetPlayersByIdsQuery, GetPlayersByIdsResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetPlayerByExternalIdResponse> GetPlayerByExternalId(
        GetPlayerByExternalIdRequest request, ServerCallContext context)
    {
        var query = new GetPlayerByExternalIdQuery(request.Source.ToDomain(), request.Value);
        var result = await Handler<GetPlayerByExternalIdQuery, GetPlayerByExternalIdResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<ResolvePlayerByNameResponse> ResolvePlayerByName(
        ResolvePlayerByNameRequest request, ServerCallContext context)
    {
        _resolveValidator.EnsureValid(request);

        DateOnly? hint = null;
        if (request.DateOfBirthHint is { } d && d.Year != 0)
            hint = new DateOnly(d.Year, d.Month == 0 ? 1 : d.Month, d.Day == 0 ? 1 : d.Day);

        var query = new ResolvePlayerByNameQuery(request.Name, hint, request.Limit);
        var result = await Handler<ResolvePlayerByNameQuery, ResolvePlayerByNameResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<WasPlayerActiveOnResponse> WasPlayerActiveOn(
        WasPlayerActiveOnRequest request, ServerCallContext context)
    {
        var query = new WasPlayerActiveOnQuery(Guid.Parse(request.PlayerId), request.Date.ToDateOnly());
        var result = await Handler<WasPlayerActiveOnQuery, WasPlayerActiveOnResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetPlayerStatusHistoryResponse> GetPlayerStatusHistory(
        GetPlayerStatusHistoryRequest request, ServerCallContext context)
    {
        var query = new GetPlayerStatusHistoryQuery(Guid.Parse(request.PlayerId));
        var result = await Handler<GetPlayerStatusHistoryQuery, GetPlayerStatusHistoryResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    private IQueryHandler<TQuery, TResponse> Handler<TQuery, TResponse>()
        where TQuery : IQuery<TResponse>
        where TResponse : notnull =>
        _serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
}
