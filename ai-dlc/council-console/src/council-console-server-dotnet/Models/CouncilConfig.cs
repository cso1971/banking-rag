namespace CouncilConsoleServer.Models;

public record TeammateConfig(string Name, string PromptFile);

public record CoordinatorConfig(string PromptFile);

public record AgentsConfig(CoordinatorConfig Coordinator, List<TeammateConfig> Teammates);

public record CouncilConfig(
    int MaxRounds,
    string TeammateMode,
    string Model,
    bool RequirePlanApproval,
    AgentsConfig Agents,
    string LogDir,
    List<string>? AdditionalDirs = null);

public sealed class ConfigException : Exception
{
    public ConfigException(string message) : base(message) { }

    public ConfigException(string message, Exception innerException) : base(message, innerException) { }
}
