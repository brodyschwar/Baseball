using FluentValidation;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Commands.RetryFailedRows;
using ImportService.Application.Commands.UploadImportFile;
using ImportService.Application.Dispatchers;
using ImportService.Application.Models;
using ImportService.Application.Queries.GetImportJob;
using ImportService.Application.Queries.GetImportJobRows;
using ImportService.Application.Queries.GetPendingRowsBatch;
using ImportService.Domain.ImportRow;
using ImportService.Domain.ValueObjects;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ImportService.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);

        // CQRS dispatchers
        services.AddScoped<ICommandDispatcher, CommandDispatcher>();
        services.AddScoped<IQueryDispatcher, QueryDispatcher>();

        // Command handlers
        services.AddScoped<ICommandHandler<UploadImportFileCommand, ImportJobId>, UploadImportFileCommandHandler>();
        services.AddScoped<ICommandHandler<RetryFailedRowsCommand>, RetryFailedRowsCommandHandler>();

        // Query handlers
        services.AddScoped<IQueryHandler<GetImportJobQuery, ImportJobDto>, GetImportJobQueryHandler>();
        services.AddScoped<IQueryHandler<GetImportJobRowsQuery, PagedResult<ImportRowDto>>, GetImportJobRowsQueryHandler>();
        services.AddScoped<IQueryHandler<GetPendingRowsBatchQuery, IReadOnlyList<ImportRow>>, GetPendingRowsBatchQueryHandler>();

        // FluentValidation
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, lifetime: ServiceLifetime.Scoped);

        return services;
    }
}
