using System.Globalization;
using System.Text.RegularExpressions;

internal static class MovementRuleGenerator
{
    public static string Generate(string schema)
    {
        var names = new HashSet<string>();
        var rules = new List<string>();
        foreach (var line in File.ReadLines(schema))
        {
            var parts = line.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            if (parts.Length == 0)
                continue;
            if (parts.Length != 2 || !Regex.IsMatch(parts[0], "^[A-Z][A-Za-z0-9]*$") ||
                !names.Add(parts[0]) || !double.TryParse(parts[1], NumberStyles.Float,
                    CultureInfo.InvariantCulture, out var distance) || !double.IsFinite(distance) || distance < 0)
                throw new FormatException($"Invalid movement rule: {line}");
            var literal = distance.ToString("R", CultureInfo.InvariantCulture);
            rules.Add($"    public static IMovement {parts[0]} {{ get; }} = new StepMovement({literal}d);");
        }
        return Template.Render("movement-rules", ("Rules", string.Join(Environment.NewLine, rules)));
    }
}
