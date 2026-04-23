using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class HttpRouteTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _tempDir;
    private readonly string _configPath;

    public HttpRouteTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _tempDir = Path.Combine(Path.GetTempPath(), $"council-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _configPath = Path.Combine(_tempDir, "council.config.json");
        
        // Create a minimal valid config for testing
        var config = new
        {
            maxRounds = 2,
            teammateMode = "in-process",
            model = "test-model",
            requirePlanApproval = false,
            logDir = "council-log",
            agents = new
            {
                coordinator = new { promptFile = "coordinator.md" },
                teammates = new[]
                {
                    new { name = "TestAgent", promptFile = "test-agent.md" }
                }
            }
        };
        File.WriteAllText(_configPath, JsonSerializer.Serialize(config));
        
        // Create required prompt files
        Directory.CreateDirectory(Path.Combine(_tempDir, "agents"));
        File.WriteAllText(Path.Combine(_tempDir, "agents", "coordinator.md"), "# Coordinator");
        File.WriteAllText(Path.Combine(_tempDir, "agents", "test-agent.md"), "# Test Agent");
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
        _client?.Dispose();
    }

    [Fact]
    public async Task Health_ReturnsOkWithStatus()
    {
        var response = await _client.GetAsync("/health");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        body.Should().NotBeNull();
        body!.Status.Should().Be("ok");
    }

    [Fact]
    public async Task PostCouncilStart_WithValidTopic_Returns201WithRunId()
    {
        var request = new { topic = "Test topic", configPath = _configPath };
        var response = await _client.PostAsJsonAsync("/council/start", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<StartResponse>();
        body.Should().NotBeNull();
        body!.RunId.Should().NotBeNullOrEmpty();
        body.StreamUrl.Should().Be($"/council/stream/{body.RunId}");
        body.Speakers.Should().Contain("Coordinator");
        body.Speakers.Should().Contain("TestAgent");
    }

    [Fact]
    public async Task PostCouncilStart_WithEmptyTopic_Returns400()
    {
        var request = new { topic = "", configPath = _configPath };
        var response = await _client.PostAsJsonAsync("/council/start", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("topic is required and non-empty");
    }

    [Fact]
    public async Task PostCouncilStart_WithWhitespaceTopic_Returns400()
    {
        var request = new { topic = "   ", configPath = _configPath };
        var response = await _client.PostAsJsonAsync("/council/start", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("topic is required and non-empty");
    }

    [Fact]
    public async Task PostCouncilStart_WithInvalidConfig_Returns400()
    {
        var request = new { topic = "Test", configPath = "/nonexistent/config.json" };
        var response = await _client.PostAsJsonAsync("/council/start", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().StartWith("Config:");
    }

    [Fact]
    public async Task PostCouncilStart_WithInvalidModel_Returns400()
    {
        var request = new { topic = "Test topic", configPath = _configPath, model = "invalid-model" };
        var response = await _client.PostAsJsonAsync("/council/start", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("model must be one of: opus, sonnet, haiku");
    }

    [Fact]
    public async Task PostCouncilStart_WithValidModelOverride_Returns201()
    {
        var request = new { topic = "Test topic", configPath = _configPath, model = "haiku" };
        var response = await _client.PostAsJsonAsync("/council/start", request);

        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var body = await response.Content.ReadFromJsonAsync<StartResponse>();
        body.Should().NotBeNull();
        body!.RunId.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task GetCouncilRuns_ReturnsListSortedByStartedAtDesc()
    {
        // Create multiple runs
        var run1 = await CreateRunAsync("Topic 1");
        await Task.Delay(10); // Ensure different timestamps
        var run2 = await CreateRunAsync("Topic 2");

        var response = await _client.GetAsync("/council/runs");
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var runs = await response.Content.ReadFromJsonAsync<RunMeta[]>();
        runs.Should().NotBeNull();
        runs!.Length.Should().BeGreaterThanOrEqualTo(2);
        
        // Verify sorted by startedAt descending (most recent first)
        for (int i = 0; i < runs.Length - 1; i++)
        {
            var current = DateTimeOffset.Parse(runs[i].StartedAt);
            var next = DateTimeOffset.Parse(runs[i + 1].StartedAt);
            current.Should().BeOnOrAfter(next);
        }
    }

    [Fact]
    public async Task PostAgentLog_WithValidRun_Returns202()
    {
        // Create run directly through RunManager to avoid stub finishing it
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<Services.RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator", "TestAgent" });
        
        var request = new { agent = "Coordinator", text = "Test message" };
        var response = await _client.PostAsJsonAsync($"/council/run/{run.RunId}/agent-log", request);

        response.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var body = await response.Content.ReadFromJsonAsync<AcceptedResponse>();
        body.Should().NotBeNull();
        body!.Status.Should().Be("accepted");
    }

    [Fact]
    public async Task PostAgentLog_WithNonExistentRun_Returns404()
    {
        var request = new { agent = "Coordinator", text = "Test" };
        var response = await _client.PostAsJsonAsync("/council/run/nonexistent/agent-log", request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("run not found");
    }

    [Fact]
    public async Task PostAgentLog_WithFinishedRun_Returns409()
    {
        var run = await CreateRunAsync("Test topic");
        // Finish the run by accessing RunManager through service scope
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<Services.RunManager>();
        var actualRun = runManager.GetRun(run.RunId);
        actualRun?.Finish(Models.RunStatus.Decision);
        
        var request = new { agent = "Coordinator", text = "Test" };
        var response = await _client.PostAsJsonAsync($"/council/run/{run.RunId}/agent-log", request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("run is not running");
    }

    [Fact]
    public async Task PostAgentLog_WithMissingAgent_Returns400()
    {
        // Create run directly through RunManager to avoid stub finishing it
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<Services.RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator", "TestAgent" });
        
        var request = new { text = "Test message" };
        var response = await _client.PostAsJsonAsync($"/council/run/{run.RunId}/agent-log", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("agent and text are required");
    }

    [Fact]
    public async Task PostAgentLog_WithMissingText_Returns400()
    {
        // Create run directly through RunManager to avoid stub finishing it
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<Services.RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator", "TestAgent" });
        
        var request = new { agent = "Coordinator" };
        var response = await _client.PostAsJsonAsync($"/council/run/{run.RunId}/agent-log", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("agent and text are required");
    }

    [Fact]
    public async Task PostAgentLog_WithInvalidAgent_Returns400()
    {
        // Create run directly through RunManager to avoid stub finishing it
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<Services.RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator", "TestAgent" });
        
        var request = new { agent = "InvalidAgent", text = "Test" };
        var response = await _client.PostAsJsonAsync($"/council/run/{run.RunId}/agent-log", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("agent not in whitelist");
    }

    [Fact]
    public async Task GetRunResult_WithNonExistentRun_Returns404()
    {
        var response = await _client.GetAsync("/council/run/nonexistent/result");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("run not found");
    }

    [Fact]
    public async Task GetRunResult_WithRunningRun_Returns409()
    {
        // Create run directly through RunManager to avoid stub finishing it
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<Services.RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator", "TestAgent" });
        
        // Set log info and create directory so we get past the checks and hit the "still running" check
        var logDir = Path.Combine(_tempDir, "council-log");
        var topicSlug = Services.PromptComposer.ToSlug("Test topic");
        var runLogDir = Path.Combine(logDir, topicSlug);
        Directory.CreateDirectory(runLogDir);
        run.SetCouncilLogInfo(topicSlug, logDir);
        
        var response = await _client.GetAsync($"/council/run/{run.RunId}/result");

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("run still running");
    }

    [Fact]
    public async Task GetRunResult_WithNoLogInfo_Returns404()
    {
        var run = await CreateRunAsync("Test topic");
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<Services.RunManager>();
        var actualRun = runManager.GetRun(run.RunId);
        actualRun?.Finish(Models.RunStatus.Decision);
        
        var response = await _client.GetAsync($"/council/run/{run.RunId}/result");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("run has no council log info");
    }

    [Fact]
    public async Task GetRunResult_WithValidResult_Returns200()
    {
        var run = await CreateRunAsync("Test topic");
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<Services.RunManager>();
        var actualRun = runManager.GetRun(run.RunId);
        
        // Set up log directory with result files
        var logDir = Path.Combine(_tempDir, "council-log");
        var topicSlug = Services.PromptComposer.ToSlug("Test topic");
        var runLogDir = Path.Combine(logDir, topicSlug);
        Directory.CreateDirectory(runLogDir);
        
        actualRun?.SetCouncilLogInfo(topicSlug, logDir);
        File.WriteAllText(Path.Combine(runLogDir, "decision.md"), "# Decision\n\nTest decision");
        File.WriteAllText(Path.Combine(runLogDir, "round-1.md"), "# Round 1\n\nContent");
        File.WriteAllText(Path.Combine(runLogDir, "round-2.md"), "# Round 2\n\nContent");
        
        actualRun?.Finish(Models.RunStatus.Decision);
        
        var response = await _client.GetAsync($"/council/run/{run.RunId}/result");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<ResultResponse>();
        body.Should().NotBeNull();
        body!.Outcome.Should().Be("decision");
        body.MainFile.Should().NotBeNull();
        body.MainFile.Name.Should().Be("decision.md");
        body.MainFile.Content.Should().Contain("Decision");
        body.Rounds.Should().HaveCount(2);
        body.Rounds[0].Name.Should().Be("round-1.md");
        body.Rounds[1].Name.Should().Be("round-2.md");
    }

    [Fact]
    public async Task GetRunResult_WithNoMainFile_Returns404()
    {
        var run = await CreateRunAsync("Test topic");
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<Services.RunManager>();
        var actualRun = runManager.GetRun(run.RunId);
        
        var logDir = Path.Combine(_tempDir, "council-log");
        var topicSlug = Services.PromptComposer.ToSlug("Test topic");
        var runLogDir = Path.Combine(logDir, topicSlug);
        Directory.CreateDirectory(runLogDir);
        
        actualRun?.SetCouncilLogInfo(topicSlug, logDir);
        actualRun?.Finish(Models.RunStatus.Decision);
        
        var response = await _client.GetAsync($"/council/run/{run.RunId}/result");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("no main result file found");
    }

    [Fact]
    public async Task GetRunResult_WithMissingDirectory_Returns404()
    {
        var run = await CreateRunAsync("Test topic");
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<Services.RunManager>();
        var actualRun = runManager.GetRun(run.RunId);
        
        var logDir = Path.Combine(_tempDir, "council-log");
        var topicSlug = Services.PromptComposer.ToSlug("Test topic");
        
        actualRun?.SetCouncilLogInfo(topicSlug, logDir);
        actualRun?.Finish(Models.RunStatus.Decision);
        
        var response = await _client.GetAsync($"/council/run/{run.RunId}/result");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("council log directory not found");
    }

    private async Task<StartResponse> CreateRunAsync(string topic)
    {
        var request = new { topic, configPath = _configPath };
        var response = await _client.PostAsJsonAsync("/council/start", request);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<StartResponse>())!;
    }

    // Response DTOs
    private record HealthResponse(string Status);
    private record StartResponse(string RunId, string StreamUrl, string[] Speakers);
    private record RunMeta(string RunId, string Topic, string Status, string StartedAt, string? FinishedAt);
    private record AcceptedResponse(string Status);
    private record ErrorResponse(string Error);
    private record ResultResponse(string Outcome, MainFileInfo MainFile, RoundFileInfo[] Rounds);
    private record MainFileInfo(string Name, string Content);
    private record RoundFileInfo(string Name, string Content);
}
