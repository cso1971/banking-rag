using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Models;

[JsonConverter(typeof(JsonStringEnumConverter<RunStatus>))]
public enum RunStatus
{
    [JsonStringEnumMemberName("running")]
    Running,
    [JsonStringEnumMemberName("decision")]
    Decision,
    [JsonStringEnumMemberName("rejection")]
    Rejection,
    [JsonStringEnumMemberName("escalation")]
    Escalation,
    [JsonStringEnumMemberName("completed")]
    Completed,
    [JsonStringEnumMemberName("error")]
    Error
}
