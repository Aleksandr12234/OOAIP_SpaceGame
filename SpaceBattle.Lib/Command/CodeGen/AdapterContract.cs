internal sealed record AdapterProperty(string Type, string Name);

internal sealed record AdapterContract(string Name, IReadOnlyList<AdapterProperty> Properties);
