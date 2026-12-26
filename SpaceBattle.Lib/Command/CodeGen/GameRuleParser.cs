using System.Text.RegularExpressions;

internal sealed record GameRule(string Action, bool Deny, string Condition);

internal static class GameRuleParser
{
    private const string When = @"(?:если|когда|if|when)";
    private const string Order = @"(?<order>[а-яa-z]+(?: [а-яa-z]+)?)";
    private static readonly Regex Sentence = new(
        $@"^(?:{When} (?<test>.+?)(?:, ?| )(?:то |then )?{Order}|{Order},? (?:только |only )?{When} (?<test>.+))$",
        RegexOptions.NonBacktracking);
    private static readonly Regex Comparison = new(
        @"^(?<field>.+?) *(?<op>>=|<=|!=|==|=|<|>|не меньше|не менее|не больше|не более|больше|выше|меньше|ниже|не равно|равно|равен|равна) *(?<value>-?[0-9]+(?:[.,][0-9]+)?|ноль|нуля|один|одного|два|двух|три|трех)$",
        RegexOptions.NonBacktracking);

    public static GameRule Parse(string line)
    {
        var text = Regex.Replace(line.Trim().TrimEnd('.', '!').ToLowerInvariant().Replace('ё', 'е'), @"\s+", " ");
        text = Regex.Replace(text, @"\b(?:(?:он|корабль|игрок) )?не может\b", "нельзя");
        text = Regex.Replace(text, @"\b(?:он|корабль|игрок) может\b", "можно");
        text = Regex.Replace(text, @"\bу (корабля|противника|врага) (?:осталось )?([^,]+?) (?:единиц[аы]? )?здоровья\b", "здоровье $1 $2");
        var match = Sentence.Match(text);
        if (!match.Success)
            throw new FormatException("Ожидается правило, например «Если здоровье меньше 2, запретить стрельбу».");

        var words = match.Groups["order"].Value.Split(' ');
        var (action, deny) = words switch
        {
            [var verb] => (ActionName(verb), false),
            [var mode, var verb] when IsMode(mode) => (ActionName(verb), IsDenial(mode)),
            [var verb, var mode] when IsMode(mode) => (ActionName(verb), IsDenial(mode)),
            _ => throw new FormatException($"Неизвестное действие «{string.Join(" ", words)}».")
        };
        var alternatives = Regex.Split(match.Groups["test"].Value, " (?:или|or) ");
        var condition = string.Join(" || ", alternatives.Select(group =>
            string.Join(" && ", Regex.Split(group, " (?:и|and) ").Select(ParseComparison))));
        return new GameRule(action, deny, condition);
    }

    private static string ActionName(string word) => word switch
    {
        "двигаться" or "движение" or "move" => "Move",
        "поворачивать" or "поворот" or "rotate" => "Rotate",
        "стрелять" or "стрельбу" or "стрельба" or "выстрел" or "fire" => "Fire",
        _ => throw new FormatException($"Неизвестное действие «{word}».")
    };

    private static bool IsDenial(string word) =>
        word is "запретить" or "запрещено" or "запрещена" or "запрещен" or "нельзя" or "deny";

    private static bool IsMode(string word) =>
        IsDenial(word) || word is "разрешить" or "разрешено" or "разрешена" or "разрешен" or "можно" or "allow";

    private static string ParseComparison(string text)
    {
        var match = Comparison.Match(text);
        if (!match.Success)
            throw new FormatException($"Неверное сравнение «{text}». Пример: здоровье >= 2.");

        var field = match.Groups["field"].Value.Trim() switch
        {
            "здоровье" or "здоровье корабля" or "прочность" or "health" or "hp" => "ship.Health",
            "здоровье противника" or "здоровье врага" or "enemyhealth" => "enemy.Health",
            "курс" or "направление" or "heading" => "ship.Heading",
            "величина поворота" or "модуль угла" => "Math.Abs(angle)",
            "угол" or "угол поворота" or "angle" => "angle",
            "x" or "координата x" => "ship.X",
            "y" or "координата y" => "ship.Y",
            "номер команды" or "sequence" => "world.Sequence",
            var name => throw new FormatException($"Неизвестное поле «{name}».")
        };
        var op = match.Groups["op"].Value switch
        {
            "не меньше" or "не менее" or ">=" => ">=",
            "не больше" or "не более" or "<=" => "<=",
            "больше" or "выше" or ">" => ">",
            "меньше" or "ниже" or "<" => "<",
            "не равно" or "!=" => "!=",
            _ => "=="
        };
        var number = match.Groups["value"].Value switch
        {
            "ноль" or "нуля" => "0",
            "один" or "одного" => "1",
            "два" or "двух" => "2",
            "три" or "трех" => "3",
            var literal => literal.Replace(',', '.')
        };
        if (number.Length > 15)
            throw new FormatException("Слишком длинное число.");
        return $"{field} {op} {number}";
    }
}
