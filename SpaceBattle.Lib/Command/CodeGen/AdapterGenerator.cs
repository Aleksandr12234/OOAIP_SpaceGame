internal static class AdapterGenerator
{
    public static string Generate(IEnumerable<Type> contracts)
    {
        var classes = new List<string>();
        var methods = new List<string>();
        foreach (var contract in contracts)
        {
            var name = contract.Name;
            var builder = new AdapterBuilder(contract);
            classes.Add(builder.Build());
            methods.Add($"    public static {name} As{name[1..]}(ShipObject ship) => new {builder.Name}(ship);");
        }
        classes.Add(Template.Render("adapter-factory", ("Methods", string.Join(Environment.NewLine, methods))));
        return string.Join(Environment.NewLine + Environment.NewLine, classes);
    }

}
