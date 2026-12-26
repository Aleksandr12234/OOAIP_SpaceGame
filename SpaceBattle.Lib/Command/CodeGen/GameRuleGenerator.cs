internal static class GameRuleGenerator
{
    public static string Generate(IEnumerable<string> lines, string source)
    {
        var rules = new List<GameRule>();
        var index = 0;
        foreach (var line in lines)
        {
            index++;
            var input = line.Split('#')[0].Trim();
            if (input.Length == 0)
                continue;
            try { rules.Add(GameRuleParser.Parse(input)); }
            catch (FormatException error)
            {
                throw new FormatException($"{source}({index}): {error.Message}", error);
            }
        }

        var cases = rules.GroupBy(rule => rule.Action).Select(group =>
            $"            GameAction.{group.Key} => " + string.Join(" && ", group.Select(Guard)) + ",");
        return Template.Render("game-rules", ("Cases", string.Join(Environment.NewLine, cases)));
    }

    private static string Guard(GameRule rule) =>
        rule.Deny ? $"!({rule.Condition})" : $"({rule.Condition})";
}
