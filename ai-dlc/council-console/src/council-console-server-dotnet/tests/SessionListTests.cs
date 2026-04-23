using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CouncilConsoleServer.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class SessionListTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _tempDir;
    private readonly string? _originalSessionsDir;

    public SessionListTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
        _tempDir = Path.Combine(Path.GetTempPath(), $"sessions-test-{Guid.NewGuid()}");
        Directory.CreateDirectory(_tempDir);
        _originalSessionsDir = Environment.GetEnvironmentVariable("SESSIONS_DIR");
        Environment.SetEnvironmentVariable("SESSIONS_DIR", _tempDir);
    }

    public void Dispose()
    {
        Environment.SetEnvironmentVariable("SESSIONS_DIR", _originalSessionsDir);
        if (Directory.Exists(_tempDir))
        {
            try
            {
                Directory.Delete(_tempDir, recursive: true);
            }
            catch
            {
                // Ignore cleanup errors
            }
        }
    }

    private HttpClient CreateClient()
    {
        // Factory must be created AFTER env var is set
        return _factory.CreateClient();
    }

    [Fact]
    public async Task GetSessions_ReturnsEmptyArray_WhenNoSessionsExist()
    {
        var client = CreateClient();
        var response = await client.GetAsync("/sessions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadAsStringAsync();
        body.Trim().Should().Be("[]");
    }

    [Fact]
    public async Task GetSessions_IncludesDiskSession()
    {
        // Write a disk session
        var diskSession = new
        {
            sessionId = "disk-session-001",
            topic = "Disk test topic",
            status = "decision",
            startedAt = "2026-03-20T12:00:00.0000000+00:00",
            finishedAt = "2026-03-20T12:06:00.0000000+00:00",
            resultSummary = (string?)null,
            lines = new[] { new { ts = "2026-03-20T12:00:01.0000000+00:00", text = "Line 1" } },
            lineCount = 1
        };
        var path = Path.Combine(_tempDir, "disk-session-001.json");
        File.WriteAllText(path, JsonSerializer.Serialize(diskSession,
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase }));

        var client = CreateClient();
        var response = await client.GetAsync("/sessions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var sessions = await response.Content.ReadFromJsonAsync<SessionMeta[]>();
        sessions.Should().NotBeNull();
        sessions.Should().ContainSingle(s => s.SessionId == "disk-session-001");
        var session = sessions!.First(s => s.SessionId == "disk-session-001");
        session.Topic.Should().Be("Disk test topic");
        session.Status.Should().Be(RunStatus.Decision);
        session.LineCount.Should().Be(1);
    }

    [Fact]
    public async Task GetSessions_SkipsCorruptJsonFile()
    {
        File.WriteAllText(Path.Combine(_tempDir, "corrupt.json"), "{not valid json");

        var client = CreateClient();
        var response = await client.GetAsync("/sessions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var sessions = await response.Content.ReadFromJsonAsync<SessionMeta[]>();
        sessions.Should().NotBeNull();
        sessions.Should().NotContain(s => s.SessionId == "corrupt");
    }

    [Fact]
    public async Task GetSessions_ReturnsSessionsSortedByStartedAtDescending()
    {
        // Create two sessions with different start times
        var session1 = new
        {
            sessionId = "session-001",
            topic = "First topic",
            status = "decision",
            startedAt = "2026-03-20T10:00:00.0000000+00:00",
            finishedAt = (string?)null,
            resultSummary = (string?)null,
            lines = (object?)null,
            lineCount = 0
        };
        var session2 = new
        {
            sessionId = "session-002",
            topic = "Second topic",
            status = "decision",
            startedAt = "2026-03-20T12:00:00.0000000+00:00",
            finishedAt = (string?)null,
            resultSummary = (string?)null,
            lines = (object?)null,
            lineCount = 0
        };

        var opts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        File.WriteAllText(Path.Combine(_tempDir, "session-001.json"), JsonSerializer.Serialize(session1, opts));
        File.WriteAllText(Path.Combine(_tempDir, "session-002.json"), JsonSerializer.Serialize(session2, opts));

        var client = CreateClient();
        var response = await client.GetAsync("/sessions");

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var sessions = await response.Content.ReadFromJsonAsync<SessionMeta[]>();
        sessions.Should().NotBeNull();
        sessions.Should().HaveCount(2);
        // Most recent first
        sessions![0].SessionId.Should().Be("session-002");
        sessions[1].SessionId.Should().Be("session-001");
    }
}
