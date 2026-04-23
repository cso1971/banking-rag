using System.Text.Json;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class CouncilRunTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string _mockShimDir;

    public CouncilRunTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDir);
        _mockShimDir = Path.Combine(_tempDir, "mock-shim");
        Directory.CreateDirectory(_mockShimDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    private string CreateMockShim(string scriptName, string scriptContent)
    {
        var shimPath = Path.Combine(_mockShimDir, scriptName);
        File.WriteAllText(shimPath, scriptContent);
        return shimPath;
    }

    private string CreateHappyPathMockShim()
    {
        // Mock shim that emits known JSON lines and exits 0
        var script = @"#!/usr/bin/env node
const readline = require('readline');
const rl = readline.createInterface({ input: process.stdin });

let input = '';
rl.on('line', (line) => { input += line; });
rl.on('close', () => {
  // Validate input is JSON
  try { JSON.parse(input); } catch { process.exit(1); }
  
  // Emit events
  console.log(JSON.stringify({ type: 'line', speaker: 'Coordinator', text: 'Starting council run...' }));
  console.log(JSON.stringify({ type: 'line', speaker: 'Product Analyst', text: 'Analyzing requirements...' }));
  console.log(JSON.stringify({ type: 'tool_result', text: 'Tool executed successfully' }));
  console.log(JSON.stringify({ type: 'result', text: 'Analysis complete' }));
  console.log(JSON.stringify({ type: 'done', exitCode: 0, stderr: '' }));
  process.exit(0);
});
";
        return CreateMockShim("mock-shim-happy.js", script);
    }

    private string CreateErrorMockShim()
    {
        // Mock shim that emits error and exits 1
        var script = @"#!/usr/bin/env node
const readline = require('readline');
const rl = readline.createInterface({ input: process.stdin });

let input = '';
rl.on('line', (line) => { input += line; });
rl.on('close', () => {
  console.log(JSON.stringify({ type: 'error', message: 'Simulated error' }));
  console.log(JSON.stringify({ type: 'done', exitCode: 1, stderr: 'Error occurred' }));
  process.exit(1);
});
";
        return CreateMockShim("mock-shim-error.js", script);
    }

    private string CreateNoOutcomeMockShim()
    {
        // Mock shim that exits 0 but doesn't create outcome files
        var script = @"#!/usr/bin/env node
const readline = require('readline');
const rl = readline.createInterface({ input: process.stdin });

let input = '';
rl.on('line', (line) => { input += line; });
rl.on('close', () => {
  console.log(JSON.stringify({ type: 'line', speaker: 'Coordinator', text: 'Run completed but no outcome file' }));
  console.log(JSON.stringify({ type: 'done', exitCode: 0, stderr: '' }));
  process.exit(0);
});
";
        return CreateMockShim("mock-shim-no-outcome.js", script);
    }

    private CouncilConfig CreateTestConfig(string basePath)
    {
        var coordinatorDir = Path.Combine(basePath, "agents");
        Directory.CreateDirectory(coordinatorDir);
        File.WriteAllText(Path.Combine(coordinatorDir, "coordinator.md"), "Coordinator prompt\n{{TOPIC}}\n{{TOPIC_SLUG}}\n{{TEAMMATES_TABLE}}");

        var teammateDir = Path.Combine(basePath, "agents", "teammates");
        Directory.CreateDirectory(teammateDir);
        File.WriteAllText(Path.Combine(teammateDir, "analyst.md"), "Product Analyst prompt");

        return new CouncilConfig(
            MaxRounds: 2,
            TeammateMode: "parallel",
            Model: "claude-opus-4-20250514",
            RequirePlanApproval: false,
            Agents: new AgentsConfig(
                Coordinator: new CoordinatorConfig("agents/coordinator.md"),
                Teammates: [new TeammateConfig("Product Analyst", "agents/teammates/analyst.md")]
            ),
            LogDir: "council-log",
            AdditionalDirs: null);
    }

    [Fact]
    public async Task StartCouncilRunAsync_HappyPath_CompletesSuccessfully()
    {
        // Arrange
        var basePath = Path.Combine(_tempDir, "test-project");
        Directory.CreateDirectory(basePath);
        var config = CreateTestConfig(basePath);
        var logDir = Path.Combine(basePath, config.LogDir);
        Directory.CreateDirectory(logDir);
        var topicSlug = "test-topic";
        var topicDir = Path.Combine(logDir, topicSlug);
        Directory.CreateDirectory(topicDir);
        File.WriteAllText(Path.Combine(topicDir, "decision.md"), "Decision content");

        var run = new Run(Guid.NewGuid().ToString(), "Test topic");
        var mockShimPath = CreateHappyPathMockShim();

        // Override FindShimPath by creating a symlink or copying to expected location
        // For this test, we'll modify the shim path resolution to use our mock
        // Actually, we need to patch the shim path - let's create it in the expected location
        var expectedShimDir = Path.Combine(basePath, "src", "shared");
        Directory.CreateDirectory(expectedShimDir);
        File.Copy(mockShimPath, Path.Combine(expectedShimDir, "claude-shim.js"), overwrite: true);

        // Act
        await CouncilRun.StartCouncilRunAsync(run, "Test topic", config, basePath);

        // Assert
        run.Status.Should().Be(RunStatus.Decision);
        run.FinishedAt.Should().NotBeNull();
        run.Lines.Should().Contain(l => l.Speaker == "Coordinator" && l.Text.Contains("Starting council run"));
        run.Lines.Should().Contain(l => l.Speaker == "Product Analyst" && l.Text.Contains("Analyzing requirements"));
    }

    [Fact]
    public async Task StartCouncilRunAsync_ProcessError_FinishesWithError()
    {
        // Arrange
        var basePath = Path.Combine(_tempDir, "test-project-error");
        Directory.CreateDirectory(basePath);
        var config = CreateTestConfig(basePath);

        var run = new Run(Guid.NewGuid().ToString(), "Test topic");
        var mockShimPath = CreateErrorMockShim();

        var expectedShimDir = Path.Combine(basePath, "src", "shared");
        Directory.CreateDirectory(expectedShimDir);
        File.Copy(mockShimPath, Path.Combine(expectedShimDir, "claude-shim.js"), overwrite: true);

        // Act
        await CouncilRun.StartCouncilRunAsync(run, "Test topic", config, basePath);

        // Assert
        run.Status.Should().Be(RunStatus.Error);
        run.FinishedAt.Should().NotBeNull();
        run.Lines.Should().Contain(l => l.Text.Contains("error", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task StartCouncilRunAsync_NoOutcome_RetriesWithSonnet()
    {
        // Arrange
        var basePath = Path.Combine(_tempDir, "test-project-retry");
        Directory.CreateDirectory(basePath);
        var config = CreateTestConfig(basePath);
        var logDir = Path.Combine(basePath, config.LogDir);
        Directory.CreateDirectory(logDir);

        var run = new Run(Guid.NewGuid().ToString(), "Test topic");
        
        // Create a mock shim that exits 0 but doesn't create outcome files
        var noOutcomeShim = @"#!/usr/bin/env node
const readline = require('readline');
const rl = readline.createInterface({ input: process.stdin });
let input = '';
rl.on('line', (line) => { input += line; });
rl.on('close', () => {
  const parsed = JSON.parse(input);
  // On retry (sonnet model), create a decision file
  if (parsed.model === 'claude-sonnet-4-20250514') {
    const fs = require('fs');
    const path = require('path');
    const logDir = path.join(parsed.cwd, 'council-log', 'test-topic');
    fs.mkdirSync(logDir, { recursive: true });
    fs.writeFileSync(path.join(logDir, 'decision.md'), 'Decision from retry');
  }
  console.log(JSON.stringify({ type: 'line', speaker: 'Coordinator', text: 'Run completed' }));
  console.log(JSON.stringify({ type: 'done', exitCode: 0, stderr: '' }));
  process.exit(0);
});
";
        var expectedShimDir = Path.Combine(basePath, "src", "shared");
        Directory.CreateDirectory(expectedShimDir);
        File.WriteAllText(Path.Combine(expectedShimDir, "claude-shim.js"), noOutcomeShim);

        // Act
        await CouncilRun.StartCouncilRunAsync(run, "Test topic", config, basePath);

        // Assert
        // Should have retried and eventually found decision.md
        run.Status.Should().Be(RunStatus.Decision);
        run.Lines.Should().Contain(l => l.Text.Contains("Retrying once with claude-sonnet-4-20250514"));
    }

    [Fact]
    public async Task StartCouncilRunAsync_NoOutcomeAfterRetry_WritesFallbackFindings()
    {
        // Arrange
        var basePath = Path.Combine(_tempDir, "test-project-fallback");
        Directory.CreateDirectory(basePath);
        var config = CreateTestConfig(basePath);
        var logDir = Path.Combine(basePath, config.LogDir);
        Directory.CreateDirectory(logDir);

        var run = new Run(Guid.NewGuid().ToString(), "Test topic");
        run.AppendLine("Coordinator", "Some coordinator output");
        run.AppendLine("Product Analyst", "Some analyst output");

        // Create a mock shim that never creates outcome files
        var noOutcomeShim = @"#!/usr/bin/env node
const readline = require('readline');
const rl = readline.createInterface({ input: process.stdin });
let input = '';
rl.on('line', (line) => { input += line; });
rl.on('close', () => {
  console.log(JSON.stringify({ type: 'line', speaker: 'Coordinator', text: 'Run completed but no outcome' }));
  console.log(JSON.stringify({ type: 'done', exitCode: 0, stderr: '' }));
  process.exit(0);
});
";
        var expectedShimDir = Path.Combine(basePath, "src", "shared");
        Directory.CreateDirectory(expectedShimDir);
        File.WriteAllText(Path.Combine(expectedShimDir, "claude-shim.js"), noOutcomeShim);

        // Act
        await CouncilRun.StartCouncilRunAsync(run, "Test topic", config, basePath);

        // Assert
        run.Status.Should().Be(RunStatus.Completed);
        var topicSlug = PromptComposer.ToSlug("Test topic");
        var findingsPath = Path.Combine(logDir, topicSlug, "findings.md");
        File.Exists(findingsPath).Should().BeTrue();
        var findingsContent = File.ReadAllText(findingsPath);
        findingsContent.Should().Contain("Findings (Fallback)");
        findingsContent.Should().Contain("Executive Summary");
    }

    [Fact]
    public async Task StartCouncilRunAsync_EventMapping_MapsAllEventTypes()
    {
        // Arrange
        var basePath = Path.Combine(_tempDir, "test-project-events");
        Directory.CreateDirectory(basePath);
        var config = CreateTestConfig(basePath);
        var logDir = Path.Combine(basePath, config.LogDir);
        Directory.CreateDirectory(logDir);
        var topicSlug = "test-topic";
        var topicDir = Path.Combine(logDir, topicSlug);
        Directory.CreateDirectory(topicDir);
        File.WriteAllText(Path.Combine(topicDir, "decision.md"), "Decision");

        var run = new Run(Guid.NewGuid().ToString(), "Test topic");
        
        // Create a mock shim that emits all event types
        var allEventsShim = @"#!/usr/bin/env node
const readline = require('readline');
const rl = readline.createInterface({ input: process.stdin });
let input = '';
rl.on('line', (line) => { input += line; });
rl.on('close', () => {
  console.log(JSON.stringify({ type: 'line', speaker: 'Coordinator', text: 'Regular line' }));
  console.log(JSON.stringify({ type: 'tool_result', text: 'Tool result text' }));
  console.log(JSON.stringify({ type: 'result', text: 'Result text' }));
  console.log(JSON.stringify({ type: 'done', exitCode: 0, stderr: '' }));
  process.exit(0);
});
";
        var expectedShimDir = Path.Combine(basePath, "src", "shared");
        Directory.CreateDirectory(expectedShimDir);
        File.WriteAllText(Path.Combine(expectedShimDir, "claude-shim.js"), allEventsShim);

        // Act
        await CouncilRun.StartCouncilRunAsync(run, "Test topic", config, basePath);

        // Assert
        run.Lines.Should().Contain(l => l.Speaker == "Coordinator" && l.Text == "Regular line");
        run.Lines.Should().Contain(l => l.Text == "[tool_result] Tool result text");
        run.Lines.Should().Contain(l => l.Text == "[result] Result text");
    }

    [Fact]
    public async Task StartCouncilRunAsync_InvalidJsonLines_ContinuesProcessing()
    {
        // Arrange
        var basePath = Path.Combine(_tempDir, "test-project-invalid-json");
        Directory.CreateDirectory(basePath);
        var config = CreateTestConfig(basePath);
        var logDir = Path.Combine(basePath, config.LogDir);
        Directory.CreateDirectory(logDir);
        var topicSlug = "test-topic";
        var topicDir = Path.Combine(logDir, topicSlug);
        Directory.CreateDirectory(topicDir);
        File.WriteAllText(Path.Combine(topicDir, "decision.md"), "Decision");

        var run = new Run(Guid.NewGuid().ToString(), "Test topic");
        
        // Create a mock shim that emits invalid JSON followed by valid JSON
        var invalidJsonShim = @"#!/usr/bin/env node
const readline = require('readline');
const rl = readline.createInterface({ input: process.stdin });
let input = '';
rl.on('line', (line) => { input += line; });
rl.on('close', () => {
  console.log('not valid json');
  console.log(JSON.stringify({ type: 'line', speaker: 'Coordinator', text: 'Valid line after invalid' }));
  console.log(JSON.stringify({ type: 'done', exitCode: 0, stderr: '' }));
  process.exit(0);
});
";
        var expectedShimDir = Path.Combine(basePath, "src", "shared");
        Directory.CreateDirectory(expectedShimDir);
        File.WriteAllText(Path.Combine(expectedShimDir, "claude-shim.js"), invalidJsonShim);

        // Act
        await CouncilRun.StartCouncilRunAsync(run, "Test topic", config, basePath);

        // Assert
        run.Lines.Should().Contain(l => l.Text == "Valid line after invalid");
        run.Status.Should().Be(RunStatus.Decision);
    }
}
