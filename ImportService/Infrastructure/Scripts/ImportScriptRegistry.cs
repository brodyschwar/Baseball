using ImportService.Application.Abstractions.Scripts;

namespace ImportService.Infrastructure.Scripts;

/// <summary>
/// Singleton registry that indexes registered <see cref="IImportScript"/> implementations by their ID.
/// </summary>
public sealed class ImportScriptRegistry : IImportScriptRegistry
{
    private readonly IReadOnlyDictionary<string, IImportScript> _scripts;
    private readonly IReadOnlyList<IImportScript> _all;

    public ImportScriptRegistry(IEnumerable<IImportScript> scripts)
    {
        _all = scripts.ToList();
        _scripts = _all.ToDictionary(s => s.Id, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyList<IImportScript> GetAll() => _all;

    public bool TryGet(string scriptId, out IImportScript? script) =>
        _scripts.TryGetValue(scriptId, out script);
}
