using System.Text.RegularExpressions;

internal static class CodeGenerator
{
    public static string Adapters(string schema)
    {
        var contracts = File.ReadAllText(schema).ReplaceLineEndings("\n").Trim().Split("\n\n");
        var names = new HashSet<string>();
        var classes = new List<string>();
        var methods = new List<string>();
        foreach (var contract in contracts)
        {
            var lines = contract.Split('\n', StringSplitOptions.TrimEntries);
            var name = lines[0];
            if (!Regex.IsMatch(name, "^I[A-Z][A-Za-z0-9]*$") || lines.Length < 2 || !names.Add(name))
                throw new FormatException($"Invalid adapter contract: {name}");

            var adapter = name[1..] + "Adapter";
            var propertyNames = new HashSet<string>();
            var properties = new List<string>();
            foreach (var line in lines.Skip(1))
            {
                var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length != 2 || parts[0] is not ("int" or "double") ||
                    !Regex.IsMatch(parts[1], "^[A-Z][A-Za-z0-9]*$") || !propertyNames.Add(parts[1]))
                    throw new FormatException($"Invalid property: {line}");
                properties.Add(Template.Render("property", ("Type", parts[0]), ("Name", parts[1])));
            }
            classes.Add(Template.Render("adapter", ("Adapter", adapter), ("Contract", name),
                ("Properties", string.Join(Environment.NewLine, properties))));
            methods.Add($"    public static {name} As{name[1..]}(ShipObject ship) => new {adapter}(ship);");
        }
        classes.Add(Template.Render("adapter-factory", ("Methods", string.Join(Environment.NewLine, methods))));
        return string.Join(Environment.NewLine + Environment.NewLine, classes);
    }

    public static string Commands(string schema)
    {
        var entries = new List<string>();
        var commands = new HashSet<string>();
        foreach (var line in File.ReadLines(schema))
        {
            var fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (fields.Length == 0)
                continue;
            if (fields.Length != 2 || fields.Any(field => !Regex.IsMatch(field, "^[A-Z][A-Za-z0-9]*$")) ||
                !commands.Add(fields[0]))
                throw new FormatException($"Invalid command declaration: {line}");
            entries.Add($"        [nameof(GameAction.{fields[0]})] = (CommandFactory)GameCommands.{fields[1]},");
        }
        return Template.Render("command-registry", ("Entries", string.Join(Environment.NewLine, entries)));
    }
}
