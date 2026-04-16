using Baseball.Contracts.Team.V1;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using TeamService.Application.Abstractions.Messaging;
using TeamService.Infrastructure.Persistence.PersistenceModels;
using TeamService.Presentation.Abstractions;
using TeamService.Presentation.GRPC;
using TeamService.Presentation.GRPC.Team;
using TeamService.Presentation.GRPC.Team.GetAllTeams;
using TeamService.Presentation.GRPC.Team.GetTeamByExternalId;
using TeamService.Presentation.GRPC.Team.GetTeamById;
using TeamService.Presentation.GRPC.Team.GetTeamIdentityOn;
using TeamService.Presentation.GRPC.Team.GetTeamsByIds;
using TeamService.Presentation.GRPC.Team.GetTeamSummariesByIds;
using TeamService.Presentation.GRPC.Team.ResolveTeamByName;
using TeamService.Presentation.GRPC.Team.Translators;
using TeamService.Presentation.GRPC.Team.Validators;
using ProtoTeam               = Baseball.Contracts.Team.V1.Team;
using ProtoTeamAlias          = Baseball.Contracts.Team.V1.TeamAlias;
using ProtoTeamIdentityPeriod = Baseball.Contracts.Team.V1.TeamIdentityPeriod;

namespace TeamService.Presentation;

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
        app.MapGrpcService<TeamCommandGrpcService>();
        app.MapGrpcService<TeamQueryGrpcService>();
        app.MapGrpcReflectionService();
        return app;
    }

    private static void RegisterTranslators(IServiceCollection services)
    {
        services.AddSingleton<ITranslator<TeamAliasPersistenceModel, ProtoTeamAlias>,                       TeamAliasTranslator>();
        services.AddSingleton<ITranslator<TeamIdentityPeriodPersistenceModel, ProtoTeamIdentityPeriod>,     TeamIdentityPeriodTranslator>();
        services.AddSingleton<ITranslator<TeamPersistenceModel, ProtoTeam>,                                 TeamTranslator>();
    }

    private static void RegisterValidators(IServiceCollection services)
    {
        services.AddSingleton<IValidator<RegisterTeamRequest>,                  RegisterTeamRequestValidator>();
        services.AddSingleton<IValidator<ChangeTeamIdentityRequest>,            ChangeTeamIdentityRequestValidator>();
        services.AddSingleton<IValidator<AssignTeamExternalIdRequest>,          AssignTeamExternalIdRequestValidator>();
        services.AddSingleton<IValidator<RemoveTeamExternalIdRequest>,          RemoveTeamExternalIdRequestValidator>();
        services.AddSingleton<IValidator<AddTeamAliasRequest>,                  AddTeamAliasRequestValidator>();
        services.AddSingleton<IValidator<RemoveTeamAliasRequest>,               RemoveTeamAliasRequestValidator>();
        services.AddSingleton<IValidator<PromoteTeamAliasToPrimaryRequest>,     PromoteTeamAliasToPrimaryRequestValidator>();
        services.AddSingleton<IValidator<GetTeamByIdRequest>,                   GetTeamByIdRequestValidator>();
        services.AddSingleton<IValidator<GetTeamsByIdsRequest>,                 GetTeamsByIdsRequestValidator>();
        services.AddSingleton<IValidator<GetTeamByExternalIdRequest>,           GetTeamByExternalIdRequestValidator>();
        services.AddSingleton<IValidator<GetTeamIdentityOnRequest>,             GetTeamIdentityOnRequestValidator>();
        services.AddSingleton<IValidator<ResolveTeamByNameRequest>,             ResolveTeamByNameRequestValidator>();
        services.AddSingleton<IValidator<GetTeamSummariesByIdsRequest>,         GetTeamSummariesByIdsRequestValidator>();
    }

    private static void RegisterQueryHandlers(IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetTeamByIdQuery,          GetTeamByIdResponse>,          GetTeamByIdQueryHandler>();
        services.AddScoped<IQueryHandler<GetTeamsByIdsQuery,        GetTeamsByIdsResponse>,        GetTeamsByIdsQueryHandler>();
        services.AddScoped<IQueryHandler<GetTeamByExternalIdQuery,  GetTeamByExternalIdResponse>,  GetTeamByExternalIdQueryHandler>();
        services.AddScoped<IQueryHandler<GetTeamIdentityOnQuery,    GetTeamIdentityOnResponse>,    GetTeamIdentityOnQueryHandler>();
        services.AddScoped<IQueryHandler<ResolveTeamByNameQuery,    ResolveTeamByNameResponse>,    ResolveTeamByNameQueryHandler>();
        services.AddScoped<IQueryHandler<GetAllTeamsQuery,                  GetAllTeamsResponse>,                  GetAllTeamsQueryHandler>();
        services.AddScoped<IQueryHandler<GetTeamSummariesByIdsQuery,    GetTeamSummariesByIdsResponse>,    GetTeamSummariesByIdsQueryHandler>();
    }
}
