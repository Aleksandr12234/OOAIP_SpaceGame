namespace Battle.Server;

internal static class StorageLease
{
    internal static FileStream Open(string directory)
    {
        Directory.CreateDirectory(directory);
        return File.Open(Path.Combine(directory, "writer.lock"),
            FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None);
    }

    internal static async Task<FileStream> AcquireAsync(string directory, int retryMs, CancellationToken token)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(retryMs);
        var announced = false;
        while (true)
        {
            token.ThrowIfCancellationRequested();
            try
            {
                return Open(directory);
            }
            catch (IOException error) when (retryMs > 0 && IsBusy(error))
            {
                if (!announced)
                    Console.WriteLine($"Standby waiting for active server in {directory}");
                announced = true;
                await Task.Delay(retryMs, token);
            }
        }
    }

    // FileShare.None reports a sharing violation on Windows and EWOULDBLOCK on Unix.
    private static bool IsBusy(IOException error) => OperatingSystem.IsWindows()
        ? (error.HResult & 0xffff) is 32 or 33
        : error.HResult == (OperatingSystem.IsMacOS() ? 35 : 11);
}
