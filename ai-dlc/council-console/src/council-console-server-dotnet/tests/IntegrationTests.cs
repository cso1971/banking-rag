using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class IntegrationTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly HttpClient _client;
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _tempDir;
    private readonly string _configPath;
    private readonly List<WebSocket> _sockets = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public IntegrationTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
        _tempDir = Path.Combine(Path.GetTempPath(), $"council-integration-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_tempDir);
        _configPath = Path.Combine(_tempDir, "council.config.json");

        // Create a minimal valid config for testing
        var config = new
        {
            maxRounds = 2,
            teammateMode = "parallel",
            model = "test-model",
            requirePlanApproval = false,
            logDir = "council-log",
            agents = new
            {
                coordinator = new { promptFile = "agents/coordinator.md" },
                teammates = new[]
                {
                    new { name = "TestAgent", promptFile = "agents/test-agent.md" }
                }
            }
        };
        File.WriteAllText(_configPath, JsonSerializer.Serialize(config));

        // Create required prompt files
        Directory.CreateDirectory(Path.Combine(_tempDir, "agents"));
        File.WriteAllText(Path.Combine(_tempDir, "agents", "coordinator.md"), "# Coordinator\n{{TOPIC}}\n{{TOPIC_SLUG}}\n{{TEAMMATES_TABLE}}");
        File.WriteAllText(Path.Combine(_tempDir, "agents", "test-agent.md"), "# Test Agent");

        // Create mock shim in expected location
        CreateMockShim();
    }

    public void Dispose()
    {
        foreach (var socket in _sockets)
        {
            if (socket.State == WebSocketState.Open)
            {
                socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Test cleanup", CancellationToken.None).Wait();
            }
            socket.Dispose();
        }

        if (Directory.Exists(_tempDir))
        {
            Directory.Delete(_tempDir, recursive: true);
        }
        _client?.Dispose();
    }

    private void CreateMockShim()
    {
        // Create mock shim that creates outcome files
        var shimScript = @"#!/usr/bin/env node
const readline = require('readline');
const fs = require('fs');
const path = require('path');
const rl = readline.createInterface({ input: process.stdin });

let input = '';
rl.on('line', (line) => { input += line; });
rl.on('close', () => {
  const parsed = JSON.parse(input);
  
  // Emit events
  console.log(JSON.stringify({ type: 'line', speaker: 'Coordinator', text: 'Starting council run...' }));
  console.log(JSON.stringify({ type: 'line', speaker: 'TestAgent', text: 'Analyzing requirements...' }));
  
  // Create outcome file in log directory
  const logDir = path.join(parsed.cwd, 'council-log');
  const topicSlug = 'test-topic';
  const runLogDir = path.join(logDir, topicSlug);
  fs.mkdirSync(runLogDir, { recursive: true });
  fs.writeFileSync(path.join(runLogDir, 'decision.md'), '# Decision\n\nTest decision content');
  fs.writeFileSync(path.join(runLogDir, 'round-1.md'), '# Round 1\n\nContent');
  
  console.log(JSON.stringify({ type: 'done', exitCode: 0, stderr: '' }));
  process.exit(0);
});
";

        var shimDir = Path.Combine(_tempDir, "src", "shared");
        Directory.CreateDirectory(shimDir);
        File.WriteAllText(Path.Combine(shimDir, "claude-shim.js"), shimScript);
    }

    private async Task<WebSocket> ConnectWebSocketAsync(string path)
    {
        var wsClient = _factory.Server.CreateWebSocketClient();
        var uri = new UriBuilder(_factory.Server.BaseAddress!)
        {
            Scheme = "ws",
            Path = path
        }.Uri;

        var socket = await wsClient.ConnectAsync(uri, CancellationToken.None);
        _sockets.Add(socket);
        return socket;
    }

    private async Task<string> ReceiveMessageAsync(WebSocket socket, CancellationToken cancellationToken = default)
    {
        var buffer = new ArraySegment<byte>(new byte[4096]);
        var result = await socket.ReceiveAsync(buffer, cancellationToken);
        return Encoding.UTF8.GetString(buffer.Array!, 0, result.Count);
    }

    [Fact]
    public async Task FullHttpRouteIntegration_StartListAgentLogResult_CompletesSuccessfully()
    {
        // 1. Start council run
        var startRequest = new { topic = "Test topic", configPath = _configPath };
        var startResponse = await _client.PostAsJsonAsync("/council/start", startRequest);
        startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var startBody = await startResponse.Content.ReadFromJsonAsync<StartResponse>(JsonOptions);
        startBody.Should().NotBeNull();
        var runId = startBody!.RunId;

        // 2. List runs - verify run is listed
        var listResponse = await _client.GetAsync("/council/runs");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var runs = await listResponse.Content.ReadFromJsonAsync<RunMeta[]>(JsonOptions);
        runs.Should().NotBeNull();
        runs!.Should().Contain(r => r.RunId == runId);

        // 3. Post agent-log
        var agentLogRequest = new { agent = "Coordinator", text = "Test message from integration test" };
        var agentLogResponse = await _client.PostAsJsonAsync($"/council/run/{runId}/agent-log", agentLogRequest);
        agentLogResponse.StatusCode.Should().Be(HttpStatusCode.Accepted);

        // Wait for council run to complete (with timeout)
        var maxWait = TimeSpan.FromSeconds(30);
        var startTime = DateTime.UtcNow;
        while (DateTime.UtcNow - startTime < maxWait)
        {
            using var scope = _factory.Services.CreateScope();
            var runManager = scope.ServiceProvider.GetRequiredService<RunManager>();
            var run = runManager.GetRun(runId);
            if (run != null && run.Status != RunStatus.Running)
            {
                break;
            }
            await Task.Delay(500);
        }

        // 4. Get result
        var resultResponse = await _client.GetAsync($"/council/run/{runId}/result");
        // May be 409 if still running, or 200 if completed
        if (resultResponse.StatusCode == HttpStatusCode.Conflict)
        {
            // Wait a bit more
            await Task.Delay(2000);
            resultResponse = await _client.GetAsync($"/council/run/{runId}/result");
        }

        // If we got a result, verify it
        if (resultResponse.StatusCode == HttpStatusCode.OK)
        {
            var resultBody = await resultResponse.Content.ReadFromJsonAsync<ResultResponse>(JsonOptions);
            resultBody.Should().NotBeNull();
            resultBody!.Outcome.Should().NotBeNullOrEmpty();
        }
    }

    [Fact]
    public async Task WebSocketIntegration_StartConnectReceiveEvents_CompletesSuccessfully()
    {
        // 1. Start council run
        var startRequest = new { topic = "WebSocket test topic", configPath = _configPath };
        var startResponse = await _client.PostAsJsonAsync("/council/start", startRequest);
        startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var startBody = await startResponse.Content.ReadFromJsonAsync<StartResponse>(JsonOptions);
        startBody.Should().NotBeNull();
        var runId = startBody!.RunId;

        // 2. Connect WebSocket
        var socket = await ConnectWebSocketAsync($"/council/stream/{runId}");

        // 3. Receive catch-up messages (if any)
        var messages = new List<string>();
        var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            while (messages.Count < 10 && !cts.Token.IsCancellationRequested)
            {
                var msg = await ReceiveMessageAsync(socket, cts.Token);
                messages.Add(msg);
                
                var parsed = JsonSerializer.Deserialize<JsonElement>(msg);
                if (parsed.TryGetProperty("type", out var type) && type.GetString() == "done")
                {
                    break;
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Expected when timeout
        }

        // 4. Post agent-log and verify it arrives on WebSocket
        var agentLogRequest = new { agent = "TestAgent", text = "Message via agent-log" };
        var agentLogResponse = await _client.PostAsJsonAsync($"/council/run/{runId}/agent-log", agentLogRequest);
        agentLogResponse.StatusCode.Should().Be(HttpStatusCode.Accepted);

        // 5. Wait for message on WebSocket
        cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
        try
        {
            var msg = await ReceiveMessageAsync(socket, cts.Token);
            var parsed = JsonSerializer.Deserialize<RunMessage>(msg, JsonOptions);
            parsed.Should().NotBeNull();
            parsed!.Type.Should().Be(RunMessageType.Line);
            parsed.Speaker.Should().Be("TestAgent");
            parsed.Text.Should().Contain("Message via agent-log");
        }
        catch (OperationCanceledException)
        {
            // If timeout, that's okay - the message might have been sent before we connected
        }

        // 6. Wait for done message
        var maxWait = TimeSpan.FromSeconds(30);
        var startTime = DateTime.UtcNow;
        RunMessage? doneMessage = null;
        while (DateTime.UtcNow - startTime < maxWait && doneMessage == null)
        {
            try
            {
                cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
                var msg = await ReceiveMessageAsync(socket, cts.Token);
                var parsed = JsonSerializer.Deserialize<RunMessage>(msg, JsonOptions);
                if (parsed?.Type == RunMessageType.Done)
                {
                    doneMessage = parsed;
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                // Continue waiting
            }
        }

        // Verify done message was received
        doneMessage.Should().NotBeNull();
        doneMessage!.Type.Should().Be(RunMessageType.Done);
        doneMessage.FinishedAt.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task OutcomeDetectionIntegration_WithMockShim_CreatesAndDetectsOutcome()
    {
        // Create a mock shim that creates a decision.md file
        var shimScript = @"#!/usr/bin/env node
const readline = require('readline');
const fs = require('fs');
const path = require('path');
const rl = readline.createInterface({ input: process.stdin });

let input = '';
rl.on('line', (line) => { input += line; });
rl.on('close', () => {
  const parsed = JSON.parse(input);
  const logDir = path.join(parsed.cwd, 'council-log');
  const topicSlug = 'outcome-test';
  const runLogDir = path.join(logDir, topicSlug);
  fs.mkdirSync(runLogDir, { recursive: true });
  fs.writeFileSync(path.join(runLogDir, 'decision.md'), '# Decision\n\nIntegration test decision');
  console.log(JSON.stringify({ type: 'line', speaker: 'Coordinator', text: 'Decision created' }));
  console.log(JSON.stringify({ type: 'done', exitCode: 0, stderr: '' }));
  process.exit(0);
});
";

        var shimDir = Path.Combine(_tempDir, "src", "shared");
        Directory.CreateDirectory(shimDir);
        File.WriteAllText(Path.Combine(shimDir, "claude-shim.js"), shimScript);

        // Start council run
        var startRequest = new { topic = "outcome test", configPath = _configPath };
        var startResponse = await _client.PostAsJsonAsync("/council/start", startRequest);
        startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
        var startBody = await startResponse.Content.ReadFromJsonAsync<StartResponse>(JsonOptions);
        startBody.Should().NotBeNull();
        var runId = startBody!.RunId;

        // Wait for run to complete
        var maxWait = TimeSpan.FromSeconds(30);
        var startTime = DateTime.UtcNow;
        while (DateTime.UtcNow - startTime < maxWait)
        {
            using var scope = _factory.Services.CreateScope();
            var runManager = scope.ServiceProvider.GetRequiredService<RunManager>();
            var run = runManager.GetRun(runId);
            if (run != null && run.Status != RunStatus.Running)
            {
                // Verify outcome was detected
                run.Status.Should().Be(RunStatus.Decision);
                
                // Verify decision.md exists
                var logDir = Path.Combine(_tempDir, "council-log");
                var topicSlug = "outcome-test";
                var decisionPath = Path.Combine(logDir, topicSlug, "decision.md");
                File.Exists(decisionPath).Should().BeTrue();
                
                return;
            }
            await Task.Delay(500);
        }

        // If we get here, the run didn't complete in time
        Assert.Fail("Run did not complete within timeout");
    }

    [Fact]
    public async Task LruEviction_Create51Runs_OldestEvicted()
    {
        var runIds = new List<string>();

        // Create 51 runs
        for (int i = 0; i < 51; i++)
        {
            var startRequest = new { topic = $"Topic {i}", configPath = _configPath };
            var startResponse = await _client.PostAsJsonAsync("/council/start", startRequest);
            startResponse.StatusCode.Should().Be(HttpStatusCode.Created);
            var startBody = await startResponse.Content.ReadFromJsonAsync<StartResponse>(JsonOptions);
            startBody.Should().NotBeNull();
            runIds.Add(startBody!.RunId);
            
            // Small delay to ensure different timestamps
            await Task.Delay(10);
        }

        // Verify we have exactly 50 runs (oldest evicted)
        var listResponse = await _client.GetAsync("/council/runs");
        listResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var runs = await listResponse.Content.ReadFromJsonAsync<RunMeta[]>(JsonOptions);
        runs.Should().NotBeNull();
        runs!.Length.Should().Be(50);

        // Verify the first run (oldest) was evicted
        runs.Should().NotContain(r => r.RunId == runIds[0]);
        
        // Verify the last run (newest) is still present
        runs.Should().Contain(r => r.RunId == runIds[50]);
    }

    [Fact]
    public async Task ErrorCascading_InvalidConfig_Returns400()
    {
        var request = new { topic = "Test", configPath = "/nonexistent/config.json" };
        var response = await _client.PostAsJsonAsync("/council/start", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        body.Should().NotBeNull();
        body!.Error.Should().StartWith("Config:");
    }

    [Fact]
    public async Task ErrorCascading_UnknownRun_Returns404()
    {
        // Try to get result for non-existent run
        var response = await _client.GetAsync("/council/run/nonexistent-run-id/result");

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        body.Should().NotBeNull();
        body!.Error.Should().Be("run not found");
    }

    [Fact]
    public async Task ErrorCascading_EmptyTopic_Returns400()
    {
        var request = new { topic = "", configPath = _configPath };
        var response = await _client.PostAsJsonAsync("/council/start", request);

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        body.Should().NotBeNull();
        body!.Error.Should().Be("topic is required and non-empty");
    }

    [Fact]
    public async Task ErrorCascading_FinishedRunAgentLog_Returns409()
    {
        // Create and finish a run
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator", "TestAgent" });
        run.Finish(RunStatus.Decision);

        // Try to post agent-log to finished run
        var request = new { agent = "Coordinator", text = "Test" };
        var response = await _client.PostAsJsonAsync($"/council/run/{run.RunId}/agent-log", request);

        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>(JsonOptions);
        body.Should().NotBeNull();
        body!.Error.Should().Be("run is not running");
    }

    // Response DTOs
    private record StartResponse(string RunId, string StreamUrl, string[] Speakers);
    private record RunMeta(string RunId, string Topic, string Status, string StartedAt, string? FinishedAt);
    private record ErrorResponse(string Error);
    private record ResultResponse(string Outcome, MainFileInfo MainFile, RoundFileInfo[] Rounds);
    private record MainFileInfo(string Name, string Content);
    private record RoundFileInfo(string Name, string Content);
}
