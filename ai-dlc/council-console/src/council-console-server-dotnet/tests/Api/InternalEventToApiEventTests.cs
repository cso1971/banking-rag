using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Api.Mapping;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests.Api;

public class InternalEventToApiEventTests
{
    private readonly InternalEventToApiEvent _mapper = new();

    [Fact]
    public void Round_ActiveIsDetected()
    {
        var events = _mapper.Map("t", "Coordinator", "Round 2 — Refining proposal", nextId: () => "1").ToList();
        events.Should().ContainSingle();
        events[0].Should().BeOfType<RoundEvent>();
        ((RoundEvent)events[0]).N.Should().Be(2);
        ((RoundEvent)events[0]).State.Should().Be(ApiRoundState.Active);
        ((RoundEvent)events[0]).Label.Should().Be("Refining proposal");
    }

    [Fact]
    public void CouncilStep_IsMessage()
    {
        var events = _mapper.Map("t", "Architect", "[step][council] I propose ...", () => "1").ToList();
        events.Should().ContainSingle().Which.Should().BeOfType<MessageEvent>();
        var m = (MessageEvent)events[0];
        m.AgentId.Should().Be("architect");
        m.Text.Should().Be("I propose ...");
    }

    [Theory]
    [InlineData("[tool_call] Read /tmp/foo.md", ApiToolKind.Read, "/tmp/foo.md")]
    [InlineData("[tool_call] Write /a/b.md",    ApiToolKind.Write, "/a/b.md")]
    [InlineData("[tool_call] Bash ls -la",      ApiToolKind.Exec,  "ls -la")]
    [InlineData("[tool_call] Glob **/*.cs",     ApiToolKind.Read,  "**/*.cs")]
    public void ToolCall_IsMappedByTool(string line, ApiToolKind kind, string target)
    {
        var events = _mapper.Map("t", "Architect", line, () => "1").ToList();
        events.Should().ContainSingle().Which.Should().BeOfType<ToolEvent>();
        var ev = (ToolEvent)events[0];
        ev.ToolKind.Should().Be(kind);
        ev.Target.Should().Be(target);
    }

    [Fact]
    public void Result_IsIgnored()
    {
        _mapper.Map("t", "Architect", "[result] ok", () => "1").Should().BeEmpty();
    }

    [Fact]
    public void Step_IsStatus()
    {
        var events = _mapper.Map("t", "Architect", "[step] scoping the topic...", () => "1").ToList();
        events.Should().ContainSingle().Which.Should().BeOfType<StatusEvent>();
        ((StatusEvent)events[0]).Text.Should().Be("scoping the topic...");
    }

    [Fact]
    public void OtherLine_IsThought()
    {
        var events = _mapper.Map("t", "Architect", "thinking deeply", () => "1").ToList();
        events.Should().ContainSingle().Which.Should().BeOfType<ThoughtEvent>();
        ((ThoughtEvent)events[0]).Text.Should().Be("thinking deeply");
    }

    [Fact]
    public void SpeakerChange_EmitsSpeakerBeforeEvent()
    {
        int id = 0;
        string NextId() => (++id).ToString();

        var first  = _mapper.Map("t", "Architect", "[step][council] first", NextId).ToList();
        var second = _mapper.Map("t", "Judge",     "[step][council] second", NextId).ToList();

        second.Should().HaveCount(2);
        second[0].Should().BeOfType<SpeakerEvent>();
        ((SpeakerEvent)second[0]).AgentId.Should().Be("judge");
        second[1].Should().BeOfType<MessageEvent>();
    }

    [Fact]
    public void SecondRound_EmitsDoneForPrevious()
    {
        int id = 0;
        string NextId() => (++id).ToString();

        _mapper.Map("t", "Coordinator", "Round 1 — open", NextId).ToList();
        var events = _mapper.Map("t", "Coordinator", "Round 2 — revised", NextId).ToList();

        events.Should().HaveCount(2);
        events[0].Should().BeOfType<RoundEvent>();
        ((RoundEvent)events[0]).N.Should().Be(1);
        ((RoundEvent)events[0]).State.Should().Be(ApiRoundState.Done);
        events[1].Should().BeOfType<RoundEvent>();
        ((RoundEvent)events[1]).N.Should().Be(2);
        ((RoundEvent)events[1]).State.Should().Be(ApiRoundState.Active);
    }
}
