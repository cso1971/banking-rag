using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Api.Mapping;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests.Api;

public class RunToApiRunTests
{
    [Theory]
    [InlineData("claude-sonnet-4-6", ApiClaudeModel.SonnetFour5)]
    [InlineData("claude-opus-4-6",   ApiClaudeModel.OpusFour1)]
    [InlineData("claude-haiku-4-5-20251001", ApiClaudeModel.HaikuFour5)]
    [InlineData("sonnet",            ApiClaudeModel.SonnetFour5)]
    [InlineData("unknown-model",     ApiClaudeModel.SonnetFour5)] // fallback
    public void ClaudeModelBridge_MapsKnownAndFallback(string internalId, ApiClaudeModel expected)
    {
        RunToApiRun.BridgeClaudeModel(internalId).Should().Be(expected);
    }

    [Theory]
    [InlineData(RunStatus.Running,    ApiOutcome.Running)]
    [InlineData(RunStatus.Decision,   ApiOutcome.Decision)]
    [InlineData(RunStatus.Rejection,  ApiOutcome.Rejection)]
    [InlineData(RunStatus.Escalation, ApiOutcome.Escalation)]
    [InlineData(RunStatus.Completed,  ApiOutcome.Completed)]
    [InlineData(RunStatus.Error,      ApiOutcome.Cancelled)]
    // Note: RunStatus.Killed is not present in Models/RunStatus.cs — no row.
    public void OutcomeMapping_CoversAllStatuses(RunStatus s, ApiOutcome expected)
    {
        RunToApiRun.BridgeOutcome(s).Should().Be(expected);
    }

    [Fact]
    public void ToSummary_BuildsExpectedShape()
    {
        var run = new Run("r1", "topic X", new[] { "Coordinator", "Architect" });
        var summary = RunToApiRun.ToSummary(
            run,
            modelId: "hub-and-spoke-rag",
            modelName: "Hub and Spoke RAG",
            claudeModelInternal: "claude-sonnet-4-6",
            rounds: 0,
            artifacts: 0);

        summary.Id.Should().Be("r1");
        summary.Topic.Should().Be("topic X");
        summary.ModelId.Should().Be("hub-and-spoke-rag");
        summary.Outcome.Should().Be(ApiOutcome.Running);
        summary.DurationMs.Should().BeNull();
        summary.ClaudeModel.Should().Be(ApiClaudeModel.SonnetFour5);
        summary.Agents.Should().BeEquivalentTo(new[] { "Coordinator", "Architect" });
        summary.Author.Should().Be("local");
    }
}
