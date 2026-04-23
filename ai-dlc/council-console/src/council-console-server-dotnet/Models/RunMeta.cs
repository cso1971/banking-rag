using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Models;

public record RunMeta(
    [property: JsonPropertyName("runId")] string RunId,
    [property: JsonPropertyName("topic")] string Topic,
    [property: JsonPropertyName("status")] RunStatus Status,
    [property: JsonPropertyName("startedAt")] string StartedAt,
    [property: JsonPropertyName("finishedAt")] string? FinishedAt);
