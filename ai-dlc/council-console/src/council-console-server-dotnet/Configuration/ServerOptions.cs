namespace CouncilConsoleServer.Configuration;

public sealed class ServerOptions
{
    public int Port { get; init; }
    public string ConsoleServerUrl { get; init; } = string.Empty;
    public string CouncilConsoleRoot { get; init; } = string.Empty;
    public string SessionsDir { get; init; } = "./sessions";

    public static ServerOptions FromEnvironment()
    {
        // Parse PORT
        var portEnv = Environment.GetEnvironmentVariable("PORT");
        var port = 8002; // default
        if (!string.IsNullOrEmpty(portEnv))
        {
            if (!int.TryParse(portEnv, out port) || port < 1)
            {
                throw new InvalidOperationException($"PORT must be a positive integer, got: {portEnv}");
            }
        }

        // Parse CONSOLE_SERVER_URL
        var consoleServerUrl = Environment.GetEnvironmentVariable("CONSOLE_SERVER_URL") ?? "http://localhost:8002";
        // Strip trailing slash
        consoleServerUrl = consoleServerUrl.TrimEnd('/');

        // Resolve council-console root (.env, configs): env override, else discover from cwd / assembly path
        var councilConsoleRoot = CouncilConsolePaths.ResolveCouncilConsoleRoot();

        // Parse SESSIONS_DIR
        var sessionsDir = Environment.GetEnvironmentVariable("SESSIONS_DIR") ?? "./sessions";

        return new ServerOptions
        {
            Port = port,
            ConsoleServerUrl = consoleServerUrl,
            CouncilConsoleRoot = councilConsoleRoot,
            SessionsDir = sessionsDir
        };
    }
}
