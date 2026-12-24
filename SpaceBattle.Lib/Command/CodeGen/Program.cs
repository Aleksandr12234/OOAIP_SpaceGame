if (args.Length is < 3 or > 4 || (args.Length == 4 && args[0] != "commands"))
    throw new ArgumentException("Usage: Battle.CodeGen <adapters|commands> <schema> <output> [movement-rules]");

var body = args[0] switch
{
    "adapters" => AdapterGenerator.Generate(AdapterSchemaReader.Read(args[1])),
    "commands" => CommandRegistryGenerator.Generate(args[1]),
    _ => throw new ArgumentException($"Unknown generation mode: {args[0]}")
};
if (args.Length == 4)
    body += Environment.NewLine + Environment.NewLine + MovementRuleGenerator.Generate(args[3]);
GeneratedFileWriter.Write(args[2], body);
