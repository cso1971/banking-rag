namespace CouncilConsoleServer.Api.Dto;

public sealed record ApiError(
    string Code,
    string Message,
    string? Field = null,
    string? CorrelationId = null);

public static class ApiErrorCodes
{
    public const string NotFound = "not_found";
    public const string Conflict = "conflict";
    public const string Validation = "validation";
    public const string Internal  = "internal";
}
