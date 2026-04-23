using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Models;

public record SessionData(
    [property: JsonPropertyName("sessionId")] string SessionId,
    [property: JsonPropertyName("topic")] string Topic,
    [property: JsonPropertyName("status")] RunStatus Status,
    [property: JsonPropertyName("startedAt")] string StartedAt,
    [property: JsonPropertyName("finishedAt")] string? FinishedAt,
    [property: JsonPropertyName("resultSummary")] string? ResultSummary,
    [property: JsonPropertyName("lines")]
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        SessionLogLine[]? Lines,
    [property: JsonPropertyName("lineCount")]
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        int? LineCount);
