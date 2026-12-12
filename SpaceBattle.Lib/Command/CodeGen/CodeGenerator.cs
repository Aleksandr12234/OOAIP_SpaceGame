using System.Text;
using System.Text.RegularExpressions;

internal static class CodeGenerator
{
    public static void Adapters(string schema, StringBuilder source)
    {
        var contracts = File.ReadAllText(schema).ReplaceLineEndings("\n").Trim().Split("\n\n");
        var names = new HashSet<string>();
        foreach (var contract in contracts)
        {
            var lines = contract.Split('\n', StringSplitOptions.TrimEntries);
            var name = lines[0];
            if (!Regex.IsMatch(name, "^I[A-Z][A-Za-z0-9]*$") || lines.Length < 2 || !names.Add(name))
                throw new FormatException($"Invalid adapter contract: {name}");

            var adapter = name[1..] + "Adapter";
            source.AppendLine($"internal sealed class {adapter}(ShipObject ship) : {name}");
            source.AppendLine("{");
            var properties = new HashSet<string>();
            foreach (var line in lines.Skip(1))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2 || parts[0] is not ("int" or "double") ||
                    !Regex.IsMatch(parts[1], "^[A-Z][A-Za-z0-9]*$") || !properties.Add(parts[1]))
                    throw new FormatException($"Invalid property: {line}");
                var (type, property) = (parts[0], parts[1]);
                source.AppendLine($"    public {type} {property} {{ get => ship.Read<{type}>(nameof({property})); set => ship.Write(nameof({property}), value); }}");
            }
            source.AppendLine("}");
        }

        source.AppendLine("internal static class ShipAdapterFactory");
        source.AppendLine("{");
        foreach (var name in names)
            source.AppendLine($"    public static {name} As{name[1..]}(ShipObject ship) => new {name[1..]}Adapter(ship);");
        source.AppendLine("}");
    }

    public static void Commands(string schema, StringBuilder source)
    {
        source.AppendLine("internal static class GeneratedCommandFactories");
        source.AppendLine("{");
        source.AppendLine("    public static Dictionary<string, object> Create() => new()");
        source.AppendLine("    {");
        var commands = new HashSet<string>();
        foreach (var line in File.ReadLines(schema))
        {
            var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (fields.Length == 0)
                continue;
            if (fields.Length != 2 || fields.Any(field => !Regex.IsMatch(field, "^[A-Z][A-Za-z0-9]*$")) ||
                !commands.Add(fields[0]))
                throw new FormatException($"Invalid command declaration: {line}");
            source.AppendLine($"        [nameof(GameAction.{fields[0]})] = (CommandFactory)GameCommands.{fields[1]},");
        }
        source.AppendLine("    };");
        source.AppendLine("}");
    }
}
