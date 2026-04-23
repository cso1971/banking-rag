using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Models;

public record SessionLineMessage(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("ts")] string Ts,
    [property: JsonPropertyName("text")] string Text);

public record SessionDoneMessage(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("status")] RunStatus Status,
    [property: JsonPropertyName("finishedAt")] string? FinishedAt);

public record SessionErrorMessage(
    [property: JsonPropertyName("type")] string Type,
    [property: JsonPropertyName("message")] string Message);
