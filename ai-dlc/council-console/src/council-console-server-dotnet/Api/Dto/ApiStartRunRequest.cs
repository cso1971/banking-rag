namespace CouncilConsoleServer.Api.Dto;

public sealed record ApiStartRunRequest(
    string Topic,
    string ModelId,
    ApiClaudeModel ClaudeModel,
    int MaxRounds);
