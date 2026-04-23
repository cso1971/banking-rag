using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Models;

[JsonConverter(typeof(JsonStringEnumConverter<CouncilOutcome>))]
public enum CouncilOutcome
{
    [JsonStringEnumMemberName("decision")]
    Decision,
    [JsonStringEnumMemberName("rejection")]
    Rejection,
    [JsonStringEnumMemberName("escalation")]
    Escalation,
    [JsonStringEnumMemberName("recommendation")]
    Recommendation,
    [JsonStringEnumMemberName("findings")]
    Findings,
    [JsonStringEnumMemberName("unknown")]
    Unknown
}
