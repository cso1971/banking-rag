using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using CouncilConsoleServer.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class SessionDetailTests : IDisposable
{
    private readonly string _tempDir;
    private readonly string? _originalSessionsDir;

    public SessionDetailTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"session-detail-test-{Guid.NewGuid()}");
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

    private HttpClient CreateClient() =>
        new WebApplicationFactory<Program>().CreateClient();

    [Fact]
    public async Task GetSessionDetail_Returns404_WhenNotFound()
    {
        var client = CreateClient();
        var response = await client.GetAsync("/sessions/nonexistent-session");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("Session not found");
    }

    [Fact]
    public async Task GetSessionDetail_Returns404_ForCorruptDiskFile()
    {
        File.WriteAllText(Path.Combine(_tempDir, "bad-session.json"), "{not: json}");
        var client = CreateClient();
        var response = await client.GetAsync("/sessions/bad-session");
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetSessionDetail_ReturnsDiskSession_WhenNotInMemory()
    {
        var sessionId = Guid.NewGuid().ToString();
        var diskSession = new
        {
            sessionId,
            topic = "Disk session topic",
            status = "decision",
            startedAt = "2026-03-20T10:00:00.0000000+00:00",
            finishedAt = "2026-03-20T10:06:00.0000000+00:00",
            resultSummary = (string?)null,
            lines = new[] { new { ts = "2026-03-20T10:00:01.0000000+00:00", text = "Test line" } }
        };
        var opts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        File.WriteAllText(
            Path.Combine(_tempDir, $"{sessionId}.json"),
            JsonSerializer.Serialize(diskSession, opts));

        var client = CreateClient();
        var response = await client.GetAsync($"/sessions/{sessionId}");
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var session = await response.Content.ReadFromJsonAsync<SessionFull>(opts);
        session.Should().NotBeNull();
        session!.SessionId.Should().Be(sessionId);
        session.Topic.Should().Be("Disk session topic");
        session.Lines.Should().HaveCount(1);
    }

    [Fact]
    public async Task GetSessionDetail_RouteRegistered_Returns404NotMethodNotAllowed()
    {
        var client = CreateClient();
        var response = await client.GetAsync($"/sessions/{Guid.NewGuid()}");
        response.StatusCode.Should().NotBe(HttpStatusCode.MethodNotAllowed);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private record ErrorResponse(string Error);
}
