namespace SavitzkyGolay.Cli.Reporting;

public static class ArtifactTransaction
{
    public static void WriteDirectory(string requestedPath, bool overwrite, Action<string> writer)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedPath);
        ArgumentNullException.ThrowIfNull(writer);
        var target = Path.GetFullPath(requestedPath);
        ValidateSafeDirectory(target);
        var parent = Path.GetDirectoryName(target)
            ?? throw new IOException("output directory must have a parent directory.");
        Directory.CreateDirectory(parent);
        var temporary = Path.Combine(parent, $"{Path.GetFileName(target)}.tmp-{Environment.ProcessId}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(temporary);
        try
        {
            writer(temporary);
            if (Directory.Exists(target))
            {
                if (Directory.EnumerateFileSystemEntries(target).Any() && !overwrite)
                {
                    throw new IOException($"output directory already exists and is not empty: {target}. Use --overwrite to replace it.");
                }

                Directory.Delete(target, recursive: true);
            }
            else if (File.Exists(target))
            {
                throw new IOException($"output path is an existing file: {target}.");
            }

            Directory.Move(temporary, target);
        }
        catch
        {
            if (Directory.Exists(temporary))
            {
                Directory.Delete(temporary, recursive: true);
            }

            throw;
        }
    }

    private static void ValidateSafeDirectory(string path)
    {
        var root = Path.GetPathRoot(path);
        if (string.Equals(path.TrimEnd(Path.DirectorySeparatorChar), root?.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("output directory cannot be a filesystem root.");
        }

        var current = Path.GetFullPath(Environment.CurrentDirectory).TrimEnd(Path.DirectorySeparatorChar);
        if (string.Equals(path.TrimEnd(Path.DirectorySeparatorChar), current, StringComparison.OrdinalIgnoreCase))
        {
            throw new IOException("output directory cannot be the current working directory.");
        }
    }
}
