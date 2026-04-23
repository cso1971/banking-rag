using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Models;

public record LogLine(
    [property: JsonPropertyName("ts")] string Ts,
    [property: JsonPropertyName("speaker")] string Speaker,
    [property: JsonPropertyName("text")] string Text,
    [property: JsonPropertyName("intermediate")] [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? Intermediate = null);
