using System.Text.RegularExpressions;

internal static class CommandRegistryGenerator
{
    public static string Generate(string schema)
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
