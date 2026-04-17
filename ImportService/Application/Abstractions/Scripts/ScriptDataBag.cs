namespace ImportService.Application.Abstractions.Scripts;

/// <summary>
/// Typed inter-step data store. Step 1 writes; step 2 reads.
/// </summary>
public sealed class ScriptDataBag
{
    private readonly Dictionary<string, object> _data = new();

    public void Set<T>(string key, T value) where T : notnull =>
        _data[key] = value;

    public T Get<T>(string key) =>
        (T)_data[key];

    public bool TryGet<T>(string key, out T? value)
    {
        if (_data.TryGetValue(key, out var raw) && raw is T typed)
        {
            value = typed;
            return true;
        }

        value = default;
        return false;
    }
}
