using Baseball.Contracts.Stadium.V1;
using FluentValidation;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Queries.Stadium.FindStadiumByExternalId;
using StadiumService.Application.Queries.Stadium.GetStadiumAttributePeriods;
using StadiumService.Application.Queries.Stadium.GetStadiumAttributesOn;
using StadiumService.Application.Queries.Stadium.WasStadiumActiveOn;
using StadiumService.Domain.ValueObjects;
using StadiumService.Presentation.Extensions;
using StadiumService.Presentation.GRPC.Stadium.GetAllStadiums;
using StadiumService.Presentation.GRPC.Stadium.GetStadiumById;
using StadiumService.Presentation.GRPC.Stadium.GetStadiumsByIds;

namespace StadiumService.Presentation.GRPC.Stadium;

public class StadiumQueryGrpcService(
    IServiceProvider _serviceProvider,
    IValidator<GetStadiumByIdRequest>               _getByIdValidator,
    IValidator<GetStadiumsByIdsRequest>             _getByIdsValidator,
    IValidator<GetStadiumByExternalIdRequest>       _getByExternalIdValidator,
    IValidator<WasStadiumActiveOnRequest>           _wasActiveValidator,
    IValidator<GetAllStadiumsRequest>               _getAllValidator,
    IValidator<GetStadiumAttributesOnRequest>       _getAttributesValidator,
    IValidator<GetStadiumAttributePeriodsRequest>   _getPeriodsValidator)
    : StadiumQueryService.StadiumQueryServiceBase
{
    public override async Task<GetStadiumByIdResponse> GetStadiumById(
        GetStadiumByIdRequest request, ServerCallContext context)
    {
        _getByIdValidator.EnsureValid(request);
        var query = new GetStadiumByIdQuery(Guid.Parse(request.StadiumId));
        var result = await Handler<GetStadiumByIdQuery, GetStadiumByIdResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetStadiumsByIdsResponse> GetStadiumsByIds(
        GetStadiumsByIdsRequest request, ServerCallContext context)
    {
        _getByIdsValidator.EnsureValid(request);
        var query = new GetStadiumsByIdsQuery(request.StadiumIds.Select(Guid.Parse).ToList());
        var result = await Handler<GetStadiumsByIdsQuery, GetStadiumsByIdsResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetStadiumByExternalIdResponse> GetStadiumByExternalId(
        GetStadiumByExternalIdRequest request, ServerCallContext context)
    {
        _getByExternalIdValidator.EnsureValid(request);
        var query = new FindStadiumByExternalIdQuery(request.Source.ToDomain(), request.Value);
        var result = await Handler<FindStadiumByExternalIdQuery, FindStadiumByExternalIdResult>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        if (result.Value.StadiumId is not { } stadiumId)
            throw new RpcException(new Status(StatusCode.NotFound,
                $"No stadium found with external id ({request.Source}, '{request.Value}')."));

        return new GetStadiumByExternalIdResponse { StadiumId = stadiumId.Value.ToString() };
    }

    public override async Task<WasStadiumActiveOnResponse> WasStadiumActiveOn(
        WasStadiumActiveOnRequest request, ServerCallContext context)
    {
        _wasActiveValidator.EnsureValid(request);
        var query = new WasStadiumActiveOnQuery(
            StadiumId.FromGuid(Guid.Parse(request.StadiumId)),
            request.Date.ToDateOnly());
        var result = await Handler<WasStadiumActiveOnQuery, bool>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new WasStadiumActiveOnResponse { WasActive = result.Value };
    }

    public override async Task<GetAllStadiumsResponse> GetAllStadiums(
        GetAllStadiumsRequest request, ServerCallContext context)
    {
        _getAllValidator.EnsureValid(request);
        var query = new GetAllStadiumsQuery(request.IncludeClosedStadiums);
        var result = await Handler<GetAllStadiumsQuery, GetAllStadiumsResponse>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return result.Value;
    }

    public override async Task<GetStadiumAttributesOnResponse> GetStadiumAttributesOn(
        GetStadiumAttributesOnRequest request, ServerCallContext context)
    {
        _getAttributesValidator.EnsureValid(request);
        var query = new GetStadiumAttributesOnQuery(
            StadiumId.FromGuid(Guid.Parse(request.StadiumId)),
            request.Date.ToDateOnly());
        var result = await Handler<GetStadiumAttributesOnQuery, StadiumAttributesResult>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();

        var attrs = result.Value;
        return new GetStadiumAttributesOnResponse
        {
            Attributes = new StadiumAttributes
            {
                Name           = attrs.Name,
                Location       = attrs.Location.ToProto(),
                Type           = attrs.Type.ToProto(),
                Orientation    = attrs.Orientation.ToProto(),
                PlayingSurface = attrs.PlayingSurface.ToProto(),
                Elevation      = attrs.Elevation,
                Capacity       = attrs.Capacity,
                Dimensions     = attrs.Dimensions?.ToProto(),
            }
        };
    }

    public override async Task<GetStadiumAttributePeriodsResponse> GetStadiumAttributePeriods(
        GetStadiumAttributePeriodsRequest request, ServerCallContext context)
    {
        _getPeriodsValidator.EnsureValid(request);
        var query = new GetStadiumAttributePeriodsQuery(
            StadiumId.FromGuid(Guid.Parse(request.StadiumId)));
        var result = await Handler<GetStadiumAttributePeriodsQuery, IReadOnlyList<StadiumAttributePeriodResult>>()
            .HandleAsync(query, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();

        var response = new GetStadiumAttributePeriodsResponse();
        response.Periods.AddRange(result.Value.Select(p => new StadiumAttributePeriod
        {
            PeriodId       = p.PeriodId.ToString(),
            EffectiveFrom  = p.EffectiveFrom.ToProtoDate(),
            EffectiveTo    = p.EffectiveTo?.ToProtoDate(),
            PlayingSurface = p.PlayingSurface.ToProto(),
            Type           = p.RoofType.ToProto(),
            Capacity       = p.Capacity,
            Dimensions     = p.Dimensions?.ToProto(),
        }));
        return response;
    }

    private IQueryHandler<TQuery, TResponse> Handler<TQuery, TResponse>()
        where TQuery : IQuery<TResponse>
        where TResponse : notnull =>
        _serviceProvider.GetRequiredService<IQueryHandler<TQuery, TResponse>>();
}
