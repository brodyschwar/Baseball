using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Application.Models;

namespace ImportService.Application.Queries.ListImportScripts;

public class ListImportScriptsQueryHandler(IImportScriptRegistry registry)
    : IQueryHandler<ListImportScriptsQuery, IReadOnlyList<ImportScriptDto>>
{
    public Task<ErrorOr<IReadOnlyList<ImportScriptDto>>> HandleAsync(
        ListImportScriptsQuery query,
        CancellationToken cancellationToken = default)
    {
        var scripts = registry.GetAll()
            .Select(s => new ImportScriptDto(
                s.Id,
                s.Name,
                s.Description,
                s.EntityTypes.Select(e => e.ToString()).ToList(),
                s.SupportedSources.Select(src => src.ToString()).ToList(),
                s.Parameters.Select(p => new ParameterDescriptorDto(
                    p.Name,
                    p.Type.ToString(),
                    p.Required,
                    p.Description,
                    p.DefaultValue)).ToList()))
            .ToList();

        return Task.FromResult<ErrorOr<IReadOnlyList<ImportScriptDto>>>(scripts);
    }
}
