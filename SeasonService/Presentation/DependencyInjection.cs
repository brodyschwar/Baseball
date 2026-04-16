using Baseball.Contracts.Season.V1;
using FluentValidation;
using SeasonService.Application.Abstractions.Messaging;
using SeasonService.Presentation.GRPC.Season;
using SeasonService.Presentation.GRPC.Season.GetGamesOnDate;
using SeasonService.Presentation.GRPC.Season.GetMostRecentSeason;
using SeasonService.Presentation.GRPC.Season.GetScheduledGame;
using SeasonService.Presentation.GRPC.Season.GetSeason;
using SeasonService.Presentation.GRPC.Season.GetSeasonSchedule;
using SeasonService.Presentation.GRPC.Season.GetTeamSchedule;
using SeasonService.Presentation.GRPC.Season.GetTeamSeason;
using SeasonService.Presentation.GRPC.Season.ListSeasonsByLeague;
using SeasonService.Presentation.GRPC.Season.Validators;
using SeasonService.Presentation.Interceptors;

namespace SeasonService.Presentation;

public static class DependencyInjection
{
    public static IServiceCollection AddPresentation(this IServiceCollection services)
    {
        services.AddSingleton<ExceptionMappingInterceptor>();
        services.AddGrpc(options => options.Interceptors.Add<ExceptionMappingInterceptor>())
                .AddJsonTranscoding();
        services.AddGrpcReflection();

        RegisterValidators(services);
        RegisterQueryHandlers(services);

        return services;
    }

    public static WebApplication MapPresentation(this WebApplication app)
    {
        app.MapGrpcService<SeasonCommandGrpcService>();
        app.MapGrpcService<SeasonQueryGrpcService>();
        app.MapGrpcReflectionService();
        return app;
    }

    private static void RegisterValidators(IServiceCollection services)
    {
        // Command validators
        services.AddSingleton<IValidator<CreateSeasonRequest>,         CreateSeasonRequestValidator>();
        services.AddSingleton<IValidator<AddTeamToSeasonRequest>,      AddTeamToSeasonRequestValidator>();
        services.AddSingleton<IValidator<RemoveTeamFromSeasonRequest>,  RemoveTeamFromSeasonRequestValidator>();
        services.AddSingleton<IValidator<ScheduleGameRequest>,         ScheduleGameRequestValidator>();
        services.AddSingleton<IValidator<RescheduleGameRequest>,        RescheduleGameRequestValidator>();
        services.AddSingleton<IValidator<CancelGameRequest>,           CancelGameRequestValidator>();
        services.AddSingleton<IValidator<PostponeGameRequest>,         PostponeGameRequestValidator>();

        // Query validators
        services.AddSingleton<IValidator<GetSeasonRequest>,            GetSeasonRequestValidator>();
        services.AddSingleton<IValidator<GetSeasonScheduleRequest>,    GetSeasonScheduleRequestValidator>();
        services.AddSingleton<IValidator<GetTeamSeasonRequest>,        GetTeamSeasonRequestValidator>();
        services.AddSingleton<IValidator<GetTeamScheduleRequest>,      GetTeamScheduleRequestValidator>();
        services.AddSingleton<IValidator<GetScheduledGameRequest>,     GetScheduledGameRequestValidator>();
        services.AddSingleton<IValidator<GetGamesOnDateRequest>,       GetGamesOnDateRequestValidator>();
        services.AddSingleton<IValidator<GetMostRecentSeasonRequest>,  GetMostRecentSeasonRequestValidator>();
        services.AddSingleton<IValidator<ListSeasonsByLeagueRequest>,  ListSeasonsByLeagueRequestValidator>();
    }

    private static void RegisterQueryHandlers(IServiceCollection services)
    {
        services.AddScoped<IQueryHandler<GetSeasonQuery,           GetSeasonResponse>,           GetSeasonQueryHandler>();
        services.AddScoped<IQueryHandler<GetSeasonScheduleQuery,   GetSeasonScheduleResponse>,   GetSeasonScheduleQueryHandler>();
        services.AddScoped<IQueryHandler<GetTeamSeasonQuery,       GetTeamSeasonResponse>,       GetTeamSeasonQueryHandler>();
        services.AddScoped<IQueryHandler<GetTeamScheduleQuery,     GetTeamScheduleResponse>,     GetTeamScheduleQueryHandler>();
        services.AddScoped<IQueryHandler<GetScheduledGameQuery,    GetScheduledGameResponse>,    GetScheduledGameQueryHandler>();
        services.AddScoped<IQueryHandler<GetGamesOnDateQuery,      GetGamesOnDateResponse>,      GetGamesOnDateQueryHandler>();
        services.AddScoped<IQueryHandler<GetMostRecentSeasonQuery, GetMostRecentSeasonResponse>, GetMostRecentSeasonQueryHandler>();
        services.AddScoped<IQueryHandler<ListSeasonsByLeagueQuery, ListSeasonsByLeagueResponse>, ListSeasonsByLeagueQueryHandler>();
    }
}
