internal static class GeneratedFileWriter
{
    public static void Write(string path, string body)
    {
        var source = Template.Render("file", ("Body", body));
        var output = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, source + Environment.NewLine);
    }
}
