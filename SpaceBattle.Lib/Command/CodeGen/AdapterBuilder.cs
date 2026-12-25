using System.Reflection;

internal sealed class AdapterBuilder(Type contract)
{
    public string Name => contract.Name[1..] + "Adapter";

    public string Build()
    {
        var properties = contract.GetProperties().Select(RenderProperty);
        return Template.Render("adapter", ("Adapter", Name), ("Contract", contract.Name),
            ("Properties", string.Join(Environment.NewLine, properties)));
    }

    private static string RenderProperty(PropertyInfo property)
    {
        var dataType = property.PropertyType;
        if (property.GetIndexParameters().Length != 0 || !dataType.IsPrimitive ||
            dataType == typeof(IntPtr) || dataType == typeof(UIntPtr))
            throw new NotSupportedException($"Unsupported adapter property {property.DeclaringType}.{property.Name}: {dataType}");
        var type = "global::" + dataType.FullName;
        var name = property.Name;
        var accessors = new List<string>();
        if (property.CanRead)
            accessors.Add($"get => App.Ioc.Resolve<{type}>(\"Ship.Get\", ship, nameof({name}));");
        if (property.CanWrite)
            accessors.Add($"set => App.Ioc.Resolve<App.ICommand>(\"Ship.Set\", ship, nameof({name}), value).Execute();");
        return Template.Render("property", ("Type", type), ("Name", name),
            ("Accessors", string.Join(Environment.NewLine + "        ", accessors)));
    }
}
