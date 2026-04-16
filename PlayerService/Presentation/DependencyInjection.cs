using Baseball.Contracts.Player.V1;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using PlayerService.Application.Abstractions.Messaging;
using PlayerService.Infrastructure.Persistence.PersistenceModels;
using PlayerService.Presentation.Abstractions;
using PlayerService.Presentation.GRPC;
using PlayerService.Presentation.GRPC.Player;
using PlayerService.Presentation.GRPC.Player.GetPlayerByExternalId;
using PlayerService.Presentation.GRPC.Player.GetPlayerById;
using PlayerService.Presentation.GRPC.Player.GetPlayerStatusHistory;
using PlayerService.Presentation.GRPC.Player.GetPlayersByIds;
using PlayerService.Presentation.GRPC.Player.ResolvePlayerByName;
using PlayerService.Presentation.GRPC.Player.Translators;
using PlayerService.Presentation.GRPC.Player.Validators;
using PlayerService.Presentation.GRPC.Player.WasPlayerActiveOn;
using ProtoPlayer = Baseball.Contracts.Player.V1.Player;
using ProtoAlias = Baseball.Contracts.Player.V1.PlayerAlias;
using ProtoPeriod = Baseball.Contracts.Player.V1.PlayerStatusPeriod;

namespace PlayerService.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSingleton<ExceptionMappingInterceptor>();
        services.AddGrpc(options => options.Interceptors.Add<ExceptionMappingInterceptor>())
                .AddJsonTranscoding();
        services.AddGrpcReflection();

        RegisterTranslators(services);
        RegisterValidators(services);
        RegisterQueryHandlers(services);

        return services;
    }

    public static WebApplication MapPresentation(this WebApplication app)
    {
        app.MapGrpcService<PlayerCommandGrpcService>();
        app.MapGrpcService<PlayerQueryGrpcService>();
        app.MapGrpcReflectionService();
        return app;
    }

    private static void RegisterTranslators(IServiceCollection services)
    {
        services.AddSingleton<ITranslator<PlayerAliasPersistenceModel, ProtoAlias>, PlayerAliasTranslator>();
        services.AddSingleton<ITranslator<PlayerStatusPeriodPersistenceModel, ProtoPeriod>, PlayerStatusPeriodTranslator>();
        services.AddSingleton<ITranslator<PlayerPersistenceModel, ProtoPlayer>, PlayerTranslator>();
    }

    private static void RegisterValidators(IServiceCollection services)
    {
        services.AddSingleton<IValidator<RegisterPlayerRequest>,                RegisterPlayerRequestValidator>();
        services.AddSingleton<IValidator<UpdatePlayerCoreAttributesRequest>,    UpdatePlayerCoreAttributesRequestValidator>();
        services.AddSingleton<IValidator<AssignPlayerExternalIdRequest>,        AssignPlayerExternalIdRequestValidator>();
        services.AddSingleton<IValidator<RemovePlayerExternalIdRequest>,        RemovePlayerExternalIdRequestValidator>();
        services.AddSingleton<IValidator<AddPlayerAliasRequest>,                AddPlayerAliasRequestValidator>();
        services.AddSingleton<IValidator<RemovePlayerAliasRequest>,             RemovePlayerAliasRequestValidator>();
        services.AddSingleton<IValidator<PromotePlayerAliasToPrimaryRequest>,   PromotePlayerAliasToPrimaryRequestValidator>();
        services.AddSingleton<IValidator<ChangePlayerStatusRequest>,            ChangePlayerStatusRequestValidator>();
        services.AddSingleton<IValidator<InsertPlayerStatusPeriodRequest>,      InsertPlayerStatusPeriodRequestValidator>();
        services.AddSingleton<IValidator<RemovePlayerStatusPeriodRequest>,      RemovePlayerStatusPeriodRequestValidator>();
        services.AddSingleton<IValidator<ResolvePlayerByNameRequest>,           ResolvePlayerByNameRequestValidator>();
        services.AddSingleton<IValidator<GetPlayerByIdRequest>,                 GetPlayerByIdRequestValidator>();
        services.AddSingleton<IValidator<GetPlayersByIdsRequest>,               GetPlayersByIdsRequestValidator>();
        services.AddSingleton<IValidator<GetPlayerByExternalIdRequest>,         GetPlayerByExternalIdRequestValidator>();
        services.AddSingleton<IValidator<GetPlayerStatusHistoryRequest>,        GetPlayerStatusHistoryRequestValidator>();
        services.AddSingleton<IValidator<WasPlayerActiveOnRequest>,             WasPlayerActiveOnRequestValidator>();
    }

    private static void RegisterQueryHandlers(IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetPlayerByIdQuery,         GetPlayerByIdResponse>,         GetPlayerByIdQueryHandler>();
        services.AddScoped<IQueryHandler<GetPlayersByIdsQuery,       GetPlayersByIdsResponse>,       GetPlayersByIdsQueryHandler>();
        services.AddScoped<IQueryHandler<GetPlayerByExternalIdQuery, GetPlayerByExternalIdResponse>, GetPlayerByExternalIdQueryHandler>();
        services.AddScoped<IQueryHandler<ResolvePlayerByNameQuery,   ResolvePlayerByNameResponse>,   ResolvePlayerByNameQueryHandler>();
        services.AddScoped<IQueryHandler<WasPlayerActiveOnQuery,     WasPlayerActiveOnResponse>,     WasPlayerActiveOnQueryHandler>();
        services.AddScoped<IQueryHandler<GetPlayerStatusHistoryQuery, GetPlayerStatusHistoryResponse>, GetPlayerStatusHistoryQueryHandler>();
    }
}
