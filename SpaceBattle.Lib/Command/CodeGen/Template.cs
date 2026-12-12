using System.Text.RegularExpressions;

internal static class Template
{
    public static string Render(string name, params (string Key, string Value)[] fields)
    {
        using var stream = typeof(Template).Assembly.GetManifestResourceStream($"Templates.{name}.txt")
            ?? throw new InvalidOperationException($"Missing template: {name}");
        using var reader = new StreamReader(stream);
        var text = reader.ReadToEnd().TrimEnd('\r', '\n');
        var values = fields.ToDictionary(field => field.Key, field => field.Value);
        return Regex.Replace(text, @"\{\{(\w+)\}\}", match =>
        {
            var key = match.Groups[1].Value;
            return values.TryGetValue(key, out var value) ? value :
                throw new FormatException($"Unknown field {key} in template {name}");
        });
    }
}
