namespace CouncilConsoleServer.Api.Dto;

public sealed record ApiAgentStats(
    int Runs,
    double AvgRounds,
    double DecisionRate);

public sealed record ApiAgentInstance(
    string CouncilModelId,
    string QualifiedId,
    string Prompt,
    ApiAgentStats Stats);

public sealed record ApiAgent(
    string Id,
    string Name,
    string Short,
    string Role,
    string Color,
    string Shape,
    IReadOnlyList<string> Skills,
    string Prompt,
    ApiAgentStats Stats,
    IReadOnlyList<ApiAgentInstance> Instances);
