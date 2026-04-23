using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Models;

public record SessionFull(
    [property: JsonPropertyName("sessionId")] string SessionId,
    [property: JsonPropertyName("topic")] string Topic,
    [property: JsonPropertyName("status")] RunStatus Status,
    [property: JsonPropertyName("startedAt")] string StartedAt,
    [property: JsonPropertyName("finishedAt")] string? FinishedAt,
    [property: JsonPropertyName("lines")] IReadOnlyList<LogLine> Lines);
