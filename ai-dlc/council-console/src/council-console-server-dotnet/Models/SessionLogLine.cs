using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Models;

public record SessionLogLine(
    [property: JsonPropertyName("ts")] string Ts,
    [property: JsonPropertyName("text")] string Text);
