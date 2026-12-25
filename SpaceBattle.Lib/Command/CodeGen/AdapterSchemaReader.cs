using Battle.Core;

internal static class AdapterSchemaReader
{
    public static IEnumerable<Type> Read(string schema)
    {
        var seen = new HashSet<Type>();
        var lines = File.ReadAllLines(schema);
        for (var i = 0; i < lines.Length; i++)
        {
            var name = lines[i].Trim();
            if (name.Length == 0)
                continue;
            var type = typeof(IMovable).Assembly.GetType($"Battle.Core.{name}");
            if (type is not { IsInterface: true } || !name.StartsWith('I'))
                throw new FormatException($"{schema}:{i + 1}: unknown adapter interface '{name}'.");
            if (!seen.Add(type))
                throw new FormatException($"{schema}:{i + 1}: duplicate interface '{name}'.");
            yield return type;
        }
        if (seen.Count == 0)
            throw new FormatException($"{schema}: expected at least one adapter interface.");
    }
}
