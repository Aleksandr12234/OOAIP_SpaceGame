using System.Text.RegularExpressions;

internal static class AdapterSchemaReader
{
    public static IEnumerable<AdapterContract> Read(string schema)
    {
        var contracts = File.ReadAllText(schema).ReplaceLineEndings("\n").Trim().Split("\n\n");
        var names = new HashSet<string>();
        foreach (var contract in contracts)
        {
            var lines = contract.Split('\n', StringSplitOptions.TrimEntries);
            var name = lines[0];
            if (!Regex.IsMatch(name, "^I[A-Z][A-Za-z0-9]*$") || lines.Length < 2 || !names.Add(name))
                throw new FormatException($"Invalid adapter contract: {name}");

            var propertyNames = new HashSet<string>();
            var properties = new List<AdapterProperty>();
            foreach (var line in lines.Skip(1))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2 || parts[0] is not ("int" or "double") ||
                    !Regex.IsMatch(parts[1], "^[A-Z][A-Za-z0-9]*$") || !propertyNames.Add(parts[1]))
                    throw new FormatException($"Invalid property: {line}");
                properties.Add(new AdapterProperty(parts[0], parts[1]));
            }
            yield return new AdapterContract(name, properties);
        }
    }
}
