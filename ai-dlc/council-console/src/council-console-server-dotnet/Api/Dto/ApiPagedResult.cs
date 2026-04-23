namespace CouncilConsoleServer.Api.Dto;

public sealed record ApiPagedResult<T>(
    IReadOnlyList<T> Items,
    string? NextCursor = null);
