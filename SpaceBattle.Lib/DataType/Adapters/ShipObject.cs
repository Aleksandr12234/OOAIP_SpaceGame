namespace Battle.Core;

internal sealed class ShipObject
{
    static ShipObject() => _ = AdapterBindings.Root;

    private readonly Dictionary<string, object> _properties = new()
    {
        ["X"] = 0d,
        ["Y"] = 0d,
        ["Heading"] = 0,
        ["NextFireTick"] = 0L,
        ["IsHeavy"] = false
    };

    public T Read<T>(string key) => (T)_properties[key];
    public void Write<T>(string key, T value) where T : notnull => _properties[key] = value;
}
