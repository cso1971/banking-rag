using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class OutcomeDetectorTests : IDisposable
{
    private readonly string _tempDir;

    public OutcomeDetectorTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void DetectOutcome_DirectoryNotExists_ReturnsUnknownError()
    {
        var (outcome, status) = OutcomeDetector.DetectOutcome("/nonexistent", "topic");

        outcome.Should().Be(CouncilOutcome.Unknown);
        status.Should().Be(RunStatus.Error);
    }

    [Fact]
    public void DetectOutcome_DecisionMd_ReturnsDecision()
    {
        var topicDir = Path.Combine(_tempDir, "topic");
        Directory.CreateDirectory(topicDir);
        File.WriteAllText(Path.Combine(topicDir, "decision.md"), "content");

        var (outcome, status) = OutcomeDetector.DetectOutcome(_tempDir, "topic");

        outcome.Should().Be(CouncilOutcome.Decision);
        status.Should().Be(RunStatus.Decision);
    }

    [Fact]
    public void DetectOutcome_RejectionMd_ReturnsRejection()
    {
        var topicDir = Path.Combine(_tempDir, "topic");
        Directory.CreateDirectory(topicDir);
        File.WriteAllText(Path.Combine(topicDir, "rejection.md"), "content");

        var (outcome, status) = OutcomeDetector.DetectOutcome(_tempDir, "topic");

        outcome.Should().Be(CouncilOutcome.Rejection);
        status.Should().Be(RunStatus.Rejection);
    }

    [Fact]
    public void DetectOutcome_EscalationMd_ReturnsEscalation()
    {
        var topicDir = Path.Combine(_tempDir, "topic");
        Directory.CreateDirectory(topicDir);
        File.WriteAllText(Path.Combine(topicDir, "escalation.md"), "content");

        var (outcome, status) = OutcomeDetector.DetectOutcome(_tempDir, "topic");

        outcome.Should().Be(CouncilOutcome.Escalation);
        status.Should().Be(RunStatus.Escalation);
    }

    [Fact]
    public void DetectOutcome_RecommendationMd_ReturnsRecommendationDecision()
    {
        var topicDir = Path.Combine(_tempDir, "topic");
        Directory.CreateDirectory(topicDir);
        File.WriteAllText(Path.Combine(topicDir, "recommendation.md"), "content");

        var (outcome, status) = OutcomeDetector.DetectOutcome(_tempDir, "topic");

        outcome.Should().Be(CouncilOutcome.Recommendation);
        status.Should().Be(RunStatus.Decision);
    }

    [Fact]
    public void DetectOutcome_FindingsMd_ReturnsFindingsDecision()
    {
        var topicDir = Path.Combine(_tempDir, "topic");
        Directory.CreateDirectory(topicDir);
        File.WriteAllText(Path.Combine(topicDir, "findings.md"), "content");

        var (outcome, status) = OutcomeDetector.DetectOutcome(_tempDir, "topic");

        outcome.Should().Be(CouncilOutcome.Findings);
        status.Should().Be(RunStatus.Decision);
    }

    [Fact]
    public void DetectOutcome_PriorityOrder_DecisionOverridesOthers()
    {
        var topicDir = Path.Combine(_tempDir, "topic");
        Directory.CreateDirectory(topicDir);
        File.WriteAllText(Path.Combine(topicDir, "decision.md"), "content");
        File.WriteAllText(Path.Combine(topicDir, "rejection.md"), "content");
        File.WriteAllText(Path.Combine(topicDir, "findings.md"), "content");

        var (outcome, status) = OutcomeDetector.DetectOutcome(_tempDir, "topic");

        outcome.Should().Be(CouncilOutcome.Decision);
        status.Should().Be(RunStatus.Decision);
    }

    [Fact]
    public void DetectOutcome_NoOutcomeFiles_ReturnsUnknownError()
    {
        var topicDir = Path.Combine(_tempDir, "topic");
        Directory.CreateDirectory(topicDir);
        File.WriteAllText(Path.Combine(topicDir, "other.md"), "content");

        var (outcome, status) = OutcomeDetector.DetectOutcome(_tempDir, "topic");

        outcome.Should().Be(CouncilOutcome.Unknown);
        status.Should().Be(RunStatus.Error);
    }

    [Fact]
    public void WriteFallbackFindings_CreatesFindingsAndFallbackFiles()
    {
        var run = new Run(Guid.NewGuid().ToString(), "Test Topic");
        run.AppendLine("Coordinator", "First coordinator line");
        run.AppendLine("Coordinator", "Second coordinator line");
        run.AppendLine("Coordinator", "Third coordinator line");
        run.AppendLine("Coordinator", "Fourth coordinator line");
        run.AppendLine("Coordinator", "Fifth coordinator line");
        run.AppendLine("Coordinator", "Sixth coordinator line");
        run.AppendLine("Coordinator", "Seventh coordinator line");
        run.AppendLine("Product Analyst", "Analyst output");
        run.AppendLine("Architect", "Architect output");

        var topicDir = Path.Combine(_tempDir, "topic");
        Directory.CreateDirectory(topicDir);

        var findingsPath = OutcomeDetector.WriteFallbackFindings(
            run,
            "Test Topic",
            run.RunId,
            _tempDir,
            "topic",
            ["Product Analyst", "Architect"]);

        findingsPath.Should().Be(Path.Combine(topicDir, "findings.md"));
        File.Exists(findingsPath).Should().BeTrue();
        File.Exists(Path.Combine(topicDir, "fallback.md")).Should().BeTrue();

        var findingsContent = File.ReadAllText(findingsPath);
        findingsContent.Should().Contain("# Findings (Fallback) — Test Topic");
        findingsContent.Should().Contain($"**Run ID**: {run.RunId}");
        findingsContent.Should().Contain("## Executive Summary");
        findingsContent.Should().Contain("## Peer-to-Peer Communications");
        findingsContent.Should().Contain("## Hypotheses Explored (Captured Output)");
        findingsContent.Should().Contain("### Product Analyst");
        findingsContent.Should().Contain("### Architect");
        findingsContent.Should().Contain("Sixth coordinator line");
        findingsContent.Should().Contain("Seventh coordinator line");
        findingsContent.Should().NotContain("First coordinator line");

        var fallbackContent = File.ReadAllText(Path.Combine(topicDir, "fallback.md"));
        fallbackContent.Should().Contain("# Technical Fallback — Test Topic");
        fallbackContent.Should().Contain("## Lines");
        fallbackContent.Should().Contain("Coordinator");
        fallbackContent.Should().Contain("Product Analyst");
    }

    [Fact]
    public void WriteFallbackFindings_FiltersIntermediateLines()
    {
        var run = new Run(Guid.NewGuid().ToString(), "Test");
        run.AppendLine("Coordinator", "Final output", intermediate: false);
        run.AppendLine("Coordinator", "Intermediate step", intermediate: true);
        run.AppendLine("Product Analyst", "Analyst final", intermediate: false);

        var topicDir = Path.Combine(_tempDir, "topic");
        Directory.CreateDirectory(topicDir);

        OutcomeDetector.WriteFallbackFindings(
            run,
            "Test",
            run.RunId,
            _tempDir,
            "topic",
            ["Product Analyst"]);

        var findingsContent = File.ReadAllText(Path.Combine(topicDir, "findings.md"));
        findingsContent.Should().Contain("Final output");
        findingsContent.Should().Contain("Analyst final");
        findingsContent.Should().NotContain("Intermediate step");

        var fallbackContent = File.ReadAllText(Path.Combine(topicDir, "fallback.md"));
        fallbackContent.Should().Contain("Intermediate step");
        fallbackContent.Should().Contain("Final output");
        fallbackContent.Should().Contain("Analyst final");
    }

    [Fact]
    public void WriteFallbackFindings_ExtractsP2PCommunications()
    {
        var run = new Run(Guid.NewGuid().ToString(), "Test");
        run.AppendLine("Product Analyst", "To Investigator Architect: Please review the design");
        run.AppendLine("Architect", "To Investigator QA Strategist: Test coverage looks good");

        var topicDir = Path.Combine(_tempDir, "topic");
        Directory.CreateDirectory(topicDir);

        OutcomeDetector.WriteFallbackFindings(
            run,
            "Test",
            run.RunId,
            _tempDir,
            "topic",
            ["Product Analyst", "Architect"]);

        var findingsContent = File.ReadAllText(Path.Combine(topicDir, "findings.md"));
        findingsContent.Should().Contain("Peer-to-Peer Communications");
        findingsContent.Should().Contain("Product Analyst -> Investigator Architect");
        findingsContent.Should().Contain("Architect -> Investigator QA Strategist");
    }
}
