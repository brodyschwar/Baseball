using ErrorOr;
using ImportService.Application.Abstractions.Messaging;
using ImportService.Application.Abstractions.Scripts;
using ImportService.Application.Models;
using ImportService.Application.Queries.ListImportScripts;

namespace ImportService.Application.Queries.GetImportScript;

public class GetImportScriptQueryHandler(IImportScriptRegistry registry)
    : IQueryHandler<GetImportScriptQuery, ImportScriptDto>
{
    public Task<ErrorOr<ImportScriptDto>> HandleAsync(
        GetImportScriptQuery query,
        CancellationToken cancellationToken = default)
    {
        if (!registry.TryGet(query.ScriptId, out var script) || script is null)
            return Task.FromResult<ErrorOr<ImportScriptDto>>(
                Error.NotFound("Script.NotFound", $"No script registered with id '{query.ScriptId}'."));

        var dto = new ImportScriptDto(
            script.Id,
            script.Name,
            script.Description,
            script.EntityTypes.Select(e => e.ToString()).ToList(),
            script.SupportedSources.Select(src => src.ToString()).ToList(),
            script.Parameters.Select(p => new ParameterDescriptorDto(
                p.Name,
                p.Type.ToString(),
                p.Required,
                p.Description,
                p.DefaultValue)).ToList());

        return Task.FromResult<ErrorOr<ImportScriptDto>>(dto);
    }
}
