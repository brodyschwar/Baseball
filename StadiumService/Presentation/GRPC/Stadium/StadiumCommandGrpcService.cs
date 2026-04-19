using Baseball.Contracts.Stadium.V1;
using FluentValidation;
using Grpc.Core;
using Microsoft.Extensions.DependencyInjection;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Commands.Stadium.AssignStadiumExternalId;
using StadiumService.Application.Commands.Stadium.CloseStadium;
using StadiumService.Application.Commands.Stadium.RecordStadiumAttributeChange;
using StadiumService.Application.Commands.Stadium.RegisterStadium;
using StadiumService.Application.Commands.Stadium.RemoveStadiumExternalId;
using StadiumService.Application.Commands.Stadium.UpdateStadiumAttributes;
using StadiumService.Domain.ValueObjects;
using StadiumService.Presentation.Extensions;
using DomainExternalId = StadiumService.Domain.ValueObjects.StadiumExternalId;
using DomainPeriodInput = StadiumService.Domain.ValueObjects.AttributePeriodInput;

namespace StadiumService.Presentation.GRPC.Stadium;

public class StadiumCommandGrpcService(
    IServiceProvider _serviceProvider,
    IValidator<RegisterStadiumRequest>               _registerValidator,
    IValidator<UpdateStadiumAttributesRequest>       _updateValidator,
    IValidator<CloseStadiumRequest>                  _closeValidator,
    IValidator<AssignStadiumExternalIdRequest>           _assignExternalIdValidator,
    IValidator<RemoveStadiumExternalIdRequest>           _removeExternalIdValidator,
    IValidator<RecordStadiumAttributeChangeRequest>      _recordAttributeChangeValidator)
    : StadiumCommandService.StadiumCommandServiceBase
{
    public override async Task<RegisterStadiumResponse> RegisterStadium(
        RegisterStadiumRequest request, ServerCallContext context)
    {
        _registerValidator.EnsureValid(request);

        var command = new RegisterStadiumCommand(
            Name:             request.Name,
            Location:         request.Location.ToDomain(),
            OpenedOn:         request.OpenedOn.ToDateOnly(),
            Orientation:      request.Orientation.ToDomain(),
            Elevation:        request.Elevation,
            AttributePeriods: request.AttributePeriods
                .Select(p => new DomainPeriodInput(
                    p.EffectiveFrom.ToDateOnly(),
                    p.PlayingSurface.ToDomain(),
                    p.Type.ToDomain(),
                    p.Capacity,
                    p.Dimensions?.ToDomain()))
                .ToList(),
            InitialExternalIds: request.InitialExternalIds
                .Select(e => new DomainExternalId(e.Source.ToDomain(), e.Value))
                .ToList());

        var result = await Handler<RegisterStadiumCommand, StadiumId>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RegisterStadiumResponse { StadiumId = result.Value.Value.ToString() };
    }

    public override async Task<UpdateStadiumAttributesResponse> UpdateStadiumAttributes(
        UpdateStadiumAttributesRequest request, ServerCallContext context)
    {
        _updateValidator.EnsureValid(request);

        var command = new UpdateStadiumAttributesCommand(
            StadiumId: ParseStadiumId(request.StadiumId),
            Name:      request.Name);

        var result = await Handler<UpdateStadiumAttributesCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new UpdateStadiumAttributesResponse();
    }

    public override async Task<CloseStadiumResponse> CloseStadium(
        CloseStadiumRequest request, ServerCallContext context)
    {
        _closeValidator.EnsureValid(request);

        var command = new CloseStadiumCommand(
            StadiumId: ParseStadiumId(request.StadiumId),
            ClosedOn:  request.ClosedOn.ToDateOnly());

        var result = await Handler<CloseStadiumCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new CloseStadiumResponse();
    }

    public override async Task<AssignStadiumExternalIdResponse> AssignStadiumExternalId(
        AssignStadiumExternalIdRequest request, ServerCallContext context)
    {
        _assignExternalIdValidator.EnsureValid(request);

        var command = new AssignStadiumExternalIdCommand(
            StadiumId:  ParseStadiumId(request.StadiumId),
            ExternalId: new DomainExternalId(request.Source.ToDomain(), request.Value));

        var result = await Handler<AssignStadiumExternalIdCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new AssignStadiumExternalIdResponse();
    }

    public override async Task<RemoveStadiumExternalIdResponse> RemoveStadiumExternalId(
        RemoveStadiumExternalIdRequest request, ServerCallContext context)
    {
        _removeExternalIdValidator.EnsureValid(request);

        var command = new RemoveStadiumExternalIdCommand(
            StadiumId: ParseStadiumId(request.StadiumId),
            Source:    request.Source.ToDomain());

        var result = await Handler<RemoveStadiumExternalIdCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RemoveStadiumExternalIdResponse();
    }

    public override async Task<RecordStadiumAttributeChangeResponse> RecordStadiumAttributeChange(
        RecordStadiumAttributeChangeRequest request, ServerCallContext context)
    {
        _recordAttributeChangeValidator.EnsureValid(request);

        var command = new RecordStadiumAttributeChangeCommand(
            StadiumId:     ParseStadiumId(request.StadiumId),
            EffectiveFrom: request.EffectiveFrom.ToDateOnly(),
            PlayingSurface: request.PlayingSurface.ToDomain(),
            RoofType:      request.Type.ToDomain(),
            Capacity:      request.Capacity,
            Dimensions:    request.Dimensions?.ToDomain());

        var result = await Handler<RecordStadiumAttributeChangeCommand>()
            .HandleAsync(command, context.CancellationToken);

        if (result.IsError) throw result.Errors.ToRpcException();
        return new RecordStadiumAttributeChangeResponse();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────
    private static StadiumId ParseStadiumId(string raw) => StadiumId.FromGuid(Guid.Parse(raw));

    private ICommandHandler<TCommand> Handler<TCommand>() where TCommand : ICommand =>
        _serviceProvider.GetRequiredService<ICommandHandler<TCommand>>();

    private ICommandHandler<TCommand, TResponse> Handler<TCommand, TResponse>()
        where TCommand : ICommand<TResponse> =>
        _serviceProvider.GetRequiredService<ICommandHandler<TCommand, TResponse>>();
}
