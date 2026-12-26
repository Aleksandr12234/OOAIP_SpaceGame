internal static class RuleInput
{
    public static void Append(string path)
    {
        if (Console.IsInputRedirected)
            Console.InputEncoding = System.Text.Encoding.UTF8;
        Console.WriteLine("Введите правила по одному на строку. Пустая строка завершает ввод.");
        var input = new List<string>();
        while (Console.ReadLine() is { } line && !string.IsNullOrWhiteSpace(line))
            input.Add(line);

        var existing = File.Exists(path) ? File.ReadAllLines(path) : [];
        var lines = existing.Concat(input).ToArray();
        Console.WriteLine(GameRuleGenerator.Generate(lines, path));
        if (input.Count == 0)
            return;

        var temp = path + ".tmp";
        File.WriteAllLines(temp, lines);
        File.Move(temp, path, overwrite: true);
        Console.WriteLine("Правила добавлены. Пересоберите проект командой dotnet build Project.sln");
    }
}
