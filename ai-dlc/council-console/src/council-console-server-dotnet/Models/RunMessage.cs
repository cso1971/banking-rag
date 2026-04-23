using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Models;

[JsonConverter(typeof(JsonStringEnumConverter<RunMessageType>))]
public enum RunMessageType
{
    [JsonStringEnumMemberName("line")]
    Line,
    [JsonStringEnumMemberName("done")]
    Done
}

public record RunMessage(
    [property: JsonPropertyName("type")] RunMessageType Type,
    [property: JsonPropertyName("ts")] [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Ts = null,
    [property: JsonPropertyName("speaker")] [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Speaker = null,
    [property: JsonPropertyName("text")] [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? Text = null,
    [property: JsonPropertyName("intermediate")] [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    bool? Intermediate = null,
    [property: JsonPropertyName("status")] [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    RunStatus? Status = null,
    [property: JsonPropertyName("finishedAt")] [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    string? FinishedAt = null);
