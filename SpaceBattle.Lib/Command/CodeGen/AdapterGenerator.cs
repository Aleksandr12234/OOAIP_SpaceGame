internal static class AdapterGenerator
{
    public static string Generate(IEnumerable<AdapterContract> contracts)
    {
        var classes = new List<string>();
        var methods = new List<string>();
        foreach (var contract in contracts)
        {
            var name = contract.Name;
            var adapter = name[1..] + "Adapter";
            var properties = contract.Properties.Select(property =>
                Template.Render("property", ("Type", property.Type), ("Name", property.Name)));
            classes.Add(Template.Render("adapter", ("Adapter", adapter), ("Contract", name),
                ("Properties", string.Join(Environment.NewLine, properties))));
            methods.Add($"    public static {name} As{name[1..]}(ShipObject ship) => new {adapter}(ship);");
        }
        classes.Add(Template.Render("adapter-factory", ("Methods", string.Join(Environment.NewLine, methods))));
        return string.Join(Environment.NewLine + Environment.NewLine, classes);
    }

}
