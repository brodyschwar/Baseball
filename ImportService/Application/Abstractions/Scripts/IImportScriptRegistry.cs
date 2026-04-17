namespace ImportService.Application.Abstractions.Scripts;

/// <summary>
/// Resolves registered <see cref="IImportScript"/> implementations by their slug ID.
/// </summary>
public interface IImportScriptRegistry
{
    IReadOnlyList<IImportScript> GetAll();

    bool TryGet(string scriptId, out IImportScript? script);
}
