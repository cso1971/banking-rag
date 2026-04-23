using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Api.Dto;

public enum ApiToolKind { Read, Write, Exec }

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(StatusEvent),    typeDiscriminator: "status")]
[JsonDerivedType(typeof(ThoughtEvent),   typeDiscriminator: "thought")]
[JsonDerivedType(typeof(MessageEvent),   typeDiscriminator: "message")]
[JsonDerivedType(typeof(ToolEvent),      typeDiscriminator: "tool")]
[JsonDerivedType(typeof(RoundEvent),     typeDiscriminator: "round")]
[JsonDerivedType(typeof(SpeakerEvent),   typeDiscriminator: "speaker")]
[JsonDerivedType(typeof(OutcomeEvent),   typeDiscriminator: "outcome")]
[JsonDerivedType(typeof(HeartbeatEvent), typeDiscriminator: "heartbeat")]
[JsonDerivedType(typeof(DoneEvent),      typeDiscriminator: "done")]
public abstract record ApiLiveEvent(string T, string Id);

public sealed record StatusEvent  (string T, string Id, string AgentId, string Text) : ApiLiveEvent(T, Id);
public sealed record ThoughtEvent (string T, string Id, string AgentId, string Text) : ApiLiveEvent(T, Id);
public sealed record MessageEvent (string T, string Id, string AgentId, string Text) : ApiLiveEvent(T, Id);
public sealed record ToolEvent    (string T, string Id, string AgentId, ApiToolKind ToolKind, string Target) : ApiLiveEvent(T, Id);
public sealed record RoundEvent   (string T, string Id, int N, ApiRoundState State, string Label, string? Outcome = null) : ApiLiveEvent(T, Id);
public sealed record SpeakerEvent (string T, string Id, string AgentId) : ApiLiveEvent(T, Id);
public sealed record OutcomeEvent (string T, string Id, ApiOutcome Outcome, string Summary, string? ArtifactId = null) : ApiLiveEvent(T, Id);
public sealed record HeartbeatEvent(string T, string Id) : ApiLiveEvent(T, Id);
public sealed record DoneEvent    (string T, string Id) : ApiLiveEvent(T, Id);
