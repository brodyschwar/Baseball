using Baseball.Contracts.Stadium.V1;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using StadiumService.Application.Abstractions.Messaging;
using StadiumService.Application.Queries.Stadium.FindStadiumByExternalId;
using StadiumService.Application.Queries.Stadium.GetStadiumAttributesOn;
using StadiumService.Application.Queries.Stadium.WasStadiumActiveOn;
using StadiumService.Infrastructure.Persistence.PersistenceModels;
using StadiumService.Presentation.Abstractions;
using StadiumService.Presentation.GRPC;
using StadiumService.Presentation.GRPC.Stadium;
using StadiumService.Presentation.GRPC.Stadium.GetAllStadiums;
using StadiumService.Presentation.GRPC.Stadium.GetStadiumById;
using StadiumService.Presentation.GRPC.Stadium.GetStadiumsByIds;
using StadiumService.Presentation.GRPC.Stadium.Translators;
using StadiumService.Presentation.GRPC.Stadium.Validators;
using ProtoStadium = Baseball.Contracts.Stadium.V1.Stadium;

namespace StadiumService.Presentation;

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
        app.MapGrpcService<StadiumCommandGrpcService>();
        app.MapGrpcService<StadiumQueryGrpcService>();
        app.MapGrpcReflectionService();
        return app;
    }

    private static void RegisterTranslators(IServiceCollection services)
    {
        services.AddSingleton<ITranslator<StadiumPersistenceModel, ProtoStadium>,      StadiumTranslator>();
        services.AddSingleton<ITranslator<StadiumPersistenceModel, StadiumSummary>,    StadiumSummaryTranslator>();
    }

    private static void RegisterValidators(IServiceCollection services)
    {
        services.AddSingleton<IValidator<RegisterStadiumRequest>,                    RegisterStadiumRequestValidator>();
        services.AddSingleton<IValidator<RecordStadiumAttributeChangeRequest>,       RecordStadiumAttributeChangeRequestValidator>();
        services.AddSingleton<IValidator<UpdateStadiumAttributesRequest>,       UpdateStadiumAttributesRequestValidator>();
        services.AddSingleton<IValidator<CloseStadiumRequest>,                  CloseStadiumRequestValidator>();
        services.AddSingleton<IValidator<AssignStadiumExternalIdRequest>,       AssignStadiumExternalIdRequestValidator>();
        services.AddSingleton<IValidator<RemoveStadiumExternalIdRequest>,       RemoveStadiumExternalIdRequestValidator>();
        services.AddSingleton<IValidator<GetStadiumByIdRequest>,                GetStadiumByIdRequestValidator>();
        services.AddSingleton<IValidator<GetStadiumsByIdsRequest>,              GetStadiumsByIdsRequestValidator>();
        services.AddSingleton<IValidator<GetStadiumByExternalIdRequest>,        GetStadiumByExternalIdRequestValidator>();
        services.AddSingleton<IValidator<WasStadiumActiveOnRequest>,            WasStadiumActiveOnRequestValidator>();
        services.AddSingleton<IValidator<GetAllStadiumsRequest>,                GetAllStadiumsRequestValidator>();
        services.AddSingleton<IValidator<GetStadiumAttributesOnRequest>,        GetStadiumAttributesOnRequestValidator>();
        services.AddSingleton<IValidator<GetStadiumAttributePeriodsRequest>,   GetStadiumAttributePeriodsRequestValidator>();
    }

    private static void RegisterQueryHandlers(IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetStadiumByIdQuery,    GetStadiumByIdResponse>,    GetStadiumByIdQueryHandler>();
        services.AddScoped<IQueryHandler<GetStadiumsByIdsQuery,  GetStadiumsByIdsResponse>,  GetStadiumsByIdsQueryHandler>();
        services.AddScoped<IQueryHandler<GetAllStadiumsQuery,    GetAllStadiumsResponse>,    GetAllStadiumsQueryHandler>();
    }
}
