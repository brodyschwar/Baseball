using Baseball.Contracts.League.V1;
using FluentValidation;
using LeagueService.Application.Abstractions.Messaging;
using LeagueService.Infrastructure.Persistence.PersistenceModels;
using LeagueService.Presentation.Abstractions;
using LeagueService.Presentation.GRPC;
using LeagueService.Presentation.GRPC.League;
using LeagueService.Presentation.GRPC.League.GetAllLeagues;
using LeagueService.Presentation.GRPC.League.GetDivisionById;
using LeagueService.Presentation.GRPC.League.GetLeagueByExternalId;
using LeagueService.Presentation.GRPC.League.GetLeagueById;
using LeagueService.Presentation.GRPC.League.GetLeagueStructureOn;
using LeagueService.Presentation.GRPC.League.Translators;
using LeagueService.Presentation.GRPC.League.Validators;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using ProtoLeague = Baseball.Contracts.League.V1.League;

namespace LeagueService.Presentation;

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
        app.MapGrpcService<LeagueCommandGrpcService>();
        app.MapGrpcService<LeagueQueryGrpcService>();
        app.MapGrpcReflectionService();
        return app;
    }

    private static void RegisterTranslators(IServiceCollection services)
    {
        services.AddSingleton<ITranslator<DivisionPersistenceModel, Division>,
            DivisionTranslator>();
        services.AddSingleton<ITranslator<ConferencePersistenceModel, Conference>,
            ConferenceTranslator>();
        services.AddSingleton<ITranslator<LeagueStructurePersistenceModel, LeagueStructure>,
            LeagueStructureTranslator>();
        services.AddSingleton<ITranslator<LeaguePersistenceModel, ProtoLeague>,
            LeagueTranslator>();
    }

    private static void RegisterValidators(IServiceCollection services)
    {
        // Command validators
        services.AddSingleton<IValidator<RegisterLeagueRequest>,              RegisterLeagueRequestValidator>();
        services.AddSingleton<IValidator<AddLeagueStructureRequest>,          AddLeagueStructureRequestValidator>();
        services.AddSingleton<IValidator<DeactivateLeagueStructureRequest>,   DeactivateLeagueStructureRequestValidator>();
        services.AddSingleton<IValidator<AddConferenceRequest>,               AddConferenceRequestValidator>();
        services.AddSingleton<IValidator<AddDivisionRequest>,                 AddDivisionRequestValidator>();
        services.AddSingleton<IValidator<RenameLeagueRequest>,                RenameLeagueRequestValidator>();
        services.AddSingleton<IValidator<RenameConferenceRequest>,            RenameConferenceRequestValidator>();
        services.AddSingleton<IValidator<RenameDivisionRequest>,              RenameDivisionRequestValidator>();
        services.AddSingleton<IValidator<AssignLeagueExternalIdRequest>,      AssignLeagueExternalIdRequestValidator>();
        services.AddSingleton<IValidator<RemoveLeagueExternalIdRequest>,      RemoveLeagueExternalIdRequestValidator>();

        // Query validators
        services.AddSingleton<IValidator<GetLeagueByIdRequest>,               GetLeagueByIdRequestValidator>();
        services.AddSingleton<IValidator<GetLeagueByExternalIdRequest>,       GetLeagueByExternalIdRequestValidator>();
        services.AddSingleton<IValidator<GetLeagueStructureOnRequest>,        GetLeagueStructureOnRequestValidator>();
        services.AddSingleton<IValidator<GetDivisionByIdRequest>,             GetDivisionByIdRequestValidator>();
    }

    private static void RegisterQueryHandlers(IServiceCollection services)
    {
        services.AddScoped<
            IQueryHandler<GetLeagueByIdQuery,          GetLeagueByIdResponse>,
            GetLeagueByIdQueryHandler>();
        services.AddScoped<
            IQueryHandler<GetLeagueByExternalIdQuery,  GetLeagueByExternalIdResponse>,
            GetLeagueByExternalIdQueryHandler>();
        services.AddScoped<
            IQueryHandler<GetLeagueStructureOnQuery,   GetLeagueStructureOnResponse>,
            GetLeagueStructureOnQueryHandler>();
        services.AddScoped<
            IQueryHandler<GetAllLeaguesQuery,          GetAllLeaguesResponse>,
            GetAllLeaguesQueryHandler>();
        services.AddScoped<
            IQueryHandler<GetDivisionByIdQuery,        GetDivisionByIdResponse>,
            GetDivisionByIdQueryHandler>();
    }
}
