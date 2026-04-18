using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Commands.Stadium.AssignStadiumExternalId;
using StadiumService.Application.Commands.Stadium.CloseStadium;
using StadiumService.Application.Commands.Stadium.RegisterStadium;
using StadiumService.Application.Commands.Stadium.RemoveStadiumExternalId;
using StadiumService.Application.Commands.Stadium.RecordStadiumAttributeChange;
using StadiumService.Application.Commands.Stadium.UpdateStadiumAttributes;
using StadiumService.Domain.ValueObjects;

namespace StadiumService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Single shared system clock — handlers that need a clock take TimeProvider
        // and tests substitute a FakeTimeProvider.
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<ICommandHandler<RegisterStadiumCommand, StadiumId>,        RegisterStadiumCommandHandler>();
        services.AddScoped<ICommandHandler<UpdateStadiumAttributesCommand>,            UpdateStadiumAttributesCommandHandler>();
        services.AddScoped<ICommandHandler<RecordStadiumAttributeChangeCommand>,      RecordStadiumAttributeChangeCommandHandler>();
        services.AddScoped<ICommandHandler<CloseStadiumCommand>,                       CloseStadiumCommandHandler>();
        services.AddScoped<ICommandHandler<AssignStadiumExternalIdCommand>,            AssignStadiumExternalIdCommandHandler>();
        services.AddScoped<ICommandHandler<RemoveStadiumExternalIdCommand>,            RemoveStadiumExternalIdCommandHandler>();

        return services;
    }
}
