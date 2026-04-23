namespace CouncilConsoleServer.Api.Dto;

public enum ApiModelGroup
{
    Foundational,
    Exploratory,
    Voting,
    Specialist
}

public sealed record ApiModel(
    string Id,
    string Name,
    string Pattern,
    string Desc,
    string Detail,
    IReadOnlyList<string> Agents,
    IReadOnlyList<ApiOutcome> Outcomes,
    string ConfigPath,
    int Runs,
    ApiModelGroup Group);

public sealed record ApiModelMeta(
    string? Pattern,
    string? Desc,
    string? Detail,
    ApiModelGroup? Group,
    IReadOnlyList<ApiOutcome>? Outcomes);
