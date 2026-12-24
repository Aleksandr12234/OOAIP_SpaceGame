using Battle.Core;

internal static class AdapterSchemaReader
{
    public static IEnumerable<Type> Read(string schema)
    {
        var seen = new HashSet<Type>();
        foreach (var name in File.ReadLines(schema).Select(line => line.Trim()).Where(line => line.Length > 0))
        {
            var type = typeof(IMovable).Assembly.GetType($"Battle.Core.{name}");
            if (type is not { IsInterface: true } || !name.StartsWith('I') || !seen.Add(type))
                throw new FormatException($"Invalid adapter contract: {name}");
            yield return type;
        }
    }
}
