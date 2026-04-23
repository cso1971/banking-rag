namespace CouncilConsoleServer.Configuration;

/// <summary>
/// Resolves the council-console repository root so <c>.env</c> and config paths load correctly
/// even when the process is started from <c>src/council-console-server-dotnet/</c> (e.g. <c>dotnet run</c>).
/// </summary>
public static class CouncilConsolePaths
{
    /// <summary>
    /// If <c>COUNCIL_CONSOLE_ROOT</c> is set, returns that path (must exist).
    /// Otherwise: if <c>.env</c> exists in the current working directory, uses cwd.
    /// Otherwise walks up from cwd, then from <see cref="AppContext.BaseDirectory"/>, looking for
    /// <c>src/shared/claude-shim.js</c>. Falls back to cwd.
    /// </summary>
    public static string ResolveCouncilConsoleRoot()
    {
        var explicitRoot = Environment.GetEnvironmentVariable("COUNCIL_CONSOLE_ROOT");
        if (!string.IsNullOrWhiteSpace(explicitRoot))
        {
            var full = Path.GetFullPath(explicitRoot);
            if (!Directory.Exists(full))
            {
                throw new InvalidOperationException($"COUNCIL_CONSOLE_ROOT directory does not exist: {full}");
            }

            return full;
        }

        var cwd = Path.GetFullPath(Directory.GetCurrentDirectory());
        if (File.Exists(Path.Combine(cwd, ".env")))
        {
            return cwd;
        }

        var fromCwd = FindRootContainingShim(cwd);
        if (fromCwd != null)
        {
            return fromCwd;
        }

        var baseDir = Path.GetFullPath(AppContext.BaseDirectory);
        var fromBase = FindRootContainingShim(baseDir);
        if (fromBase != null)
        {
            return fromBase;
        }

        return cwd;
    }

    private static string? FindRootContainingShim(string startPath)
    {
        try
        {
            var dir = new DirectoryInfo(Path.GetFullPath(startPath));
            while (dir != null)
            {
                var shim = Path.Combine(dir.FullName, "src", "shared", "claude-shim.js");
                if (File.Exists(shim))
                {
                    return dir.FullName;
                }

                dir = dir.Parent;
            }
        }
        catch
        {
            // Invalid path — treat as not found
        }

        return null;
    }
}
