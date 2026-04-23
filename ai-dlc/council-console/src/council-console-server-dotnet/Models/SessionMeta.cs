using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Models;

public record SessionMeta(
    [property: JsonPropertyName("sessionId")] string SessionId,
    [property: JsonPropertyName("topic")] string Topic,
    [property: JsonPropertyName("status")] RunStatus Status,
    [property: JsonPropertyName("startedAt")] string StartedAt,
    [property: JsonPropertyName("finishedAt")] string? FinishedAt,
    [property: JsonPropertyName("lineCount")] int? LineCount);
