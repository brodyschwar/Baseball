using FluentValidation;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Commands.CancelImportScriptRun;
using ImportService.Application.Commands.ClearScriptRunItems;
using ImportService.Application.Commands.InvokeImportScript;
using ImportService.Application.Commands.RetryFailedRows;
using ImportService.Application.Commands.UploadImportFile;
using ImportService.Application.Dispatchers;
using ImportService.Application.Models;
using ImportService.Application.Queries.GetImportJob;
using ImportService.Application.Queries.GetImportJobRows;
using ImportService.Application.Queries.GetImportScript;
using ImportService.Application.Queries.GetImportScriptRun;
using ImportService.Application.Queries.GetImportScriptRunItems;
using ImportService.Application.Queries.GetPendingRowsBatch;
using ImportService.Application.Queries.ListImportScriptRuns;
using ImportService.Application.Queries.ListImportScripts;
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
        services.AddScoped<ICommandHandler<InvokeImportScriptCommand, ImportScriptRunId>, InvokeImportScriptCommandHandler>();
        services.AddScoped<ICommandHandler<CancelImportScriptRunCommand>, CancelImportScriptRunCommandHandler>();
        services.AddScoped<ICommandHandler<ClearScriptRunItemsCommand>, ClearScriptRunItemsCommandHandler>();

        // Query handlers
        services.AddScoped<IQueryHandler<GetImportJobQuery, ImportJobDto>, GetImportJobQueryHandler>();
        services.AddScoped<IQueryHandler<GetImportJobRowsQuery, PagedResult<ImportRowDto>>, GetImportJobRowsQueryHandler>();
        services.AddScoped<IQueryHandler<GetPendingRowsBatchQuery, IReadOnlyList<ImportRow>>, GetPendingRowsBatchQueryHandler>();
        services.AddScoped<IQueryHandler<GetImportScriptQuery, ImportScriptDto>, GetImportScriptQueryHandler>();
        services.AddScoped<IQueryHandler<ListImportScriptsQuery, IReadOnlyList<ImportScriptDto>>, ListImportScriptsQueryHandler>();
        services.AddScoped<IQueryHandler<GetImportScriptRunQuery, ImportScriptRunDto>, GetImportScriptRunQueryHandler>();
        services.AddScoped<IQueryHandler<ListImportScriptRunsQuery, PagedResult<ImportScriptRunDto>>, ListImportScriptRunsQueryHandler>();
        services.AddScoped<IQueryHandler<GetImportScriptRunItemsQuery, PagedResult<ImportScriptRunItemDto>>, GetImportScriptRunItemsQueryHandler>();

        // FluentValidation
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly, lifetime: ServiceLifetime.Scoped);

        return services;
    }
}
