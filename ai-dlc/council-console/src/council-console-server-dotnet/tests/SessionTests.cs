using System.Text.Json;
using System.Text.Json.Serialization;
using CouncilConsoleServer.Configuration;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class SessionTests : IDisposable
{
    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    private readonly string _tempDir;

    public SessionTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        // Do NOT create the directory here — some tests verify auto-creation
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public void ServerOptions_SessionsDir_DefaultsToSessionsFolder()
    {
        var original = Environment.GetEnvironmentVariable("SESSIONS_DIR");
        try
        {
            Environment.SetEnvironmentVariable("SESSIONS_DIR", null);
            Environment.SetEnvironmentVariable("COUNCIL_CONSOLE_ROOT", Directory.GetCurrentDirectory());
            var opts = ServerOptions.FromEnvironment();
            opts.SessionsDir.Should().Be("./sessions");
        }
        finally
        {
            Environment.SetEnvironmentVariable("SESSIONS_DIR", original);
        }
    }

    [Fact]
    public void ServerOptions_SessionsDir_ReadsFromEnvVar()
    {
        var original = Environment.GetEnvironmentVariable("SESSIONS_DIR");
        try
        {
            Environment.SetEnvironmentVariable("SESSIONS_DIR", "/data/my-sessions");
            Environment.SetEnvironmentVariable("COUNCIL_CONSOLE_ROOT", Directory.GetCurrentDirectory());
            var opts = ServerOptions.FromEnvironment();
            opts.SessionsDir.Should().Be("/data/my-sessions");
        }
        finally
        {
            Environment.SetEnvironmentVariable("SESSIONS_DIR", original);
        }
    }

    [Fact]
    public void Finish_WritesJsonFileToDisk_Immediately()
    {
        var sessionId = Guid.NewGuid().ToString();
        using var session = new Session(sessionId, "Test topic", _tempDir);
        session.AppendLine("Line one");

        session.Finish(RunStatus.Decision, "Reached consensus");

        var path = Path.Combine(_tempDir, $"{sessionId}.json");
        File.Exists(path).Should().BeTrue("file should be written immediately on Finish");
    }

    [Fact]
    public void Finish_WrittenJson_DeserializesToSessionData()
    {
        var sessionId = Guid.NewGuid().ToString();
        using var session = new Session(sessionId, "Test topic", _tempDir);
        session.AppendLine("Hello");
        session.AppendLine("World");

        session.Finish(RunStatus.Decision, "Summary text");

        var path = Path.Combine(_tempDir, $"{sessionId}.json");
        var json = File.ReadAllText(path);
        var data = JsonSerializer.Deserialize<SessionData>(json, JsonOpts);

        data.Should().NotBeNull();
        data!.SessionId.Should().Be(sessionId);
        data.Topic.Should().Be("Test topic");
        data.Status.Should().Be(RunStatus.Decision);
        data.StartedAt.Should().NotBeNullOrEmpty();
        data.FinishedAt.Should().NotBeNullOrEmpty();
        data.ResultSummary.Should().Be("Summary text");
        data.Lines.Should().HaveCount(2);
        data.Lines![0].Text.Should().Be("Hello");
        data.Lines![1].Text.Should().Be("World");
    }

    [Fact]
    public void Finish_AutoCreatesSessionsDirectory()
    {
        Directory.Exists(_tempDir).Should().BeFalse("temp dir should not exist yet");

        var sessionId = Guid.NewGuid().ToString();
        using var session = new Session(sessionId, "Auto-create test", _tempDir);
        session.Finish(RunStatus.Completed);

        Directory.Exists(_tempDir).Should().BeTrue("directory should be auto-created by Finish");
    }

    [Fact]
    public void Finish_IsIdempotent_SecondCallIsNoOp()
    {
        var sessionId = Guid.NewGuid().ToString();
        using var session = new Session(sessionId, "Idempotent test", _tempDir);
        session.Finish(RunStatus.Decision, "First call");
        session.Finish(RunStatus.Error, "Second call"); // should be ignored

        session.Status.Should().Be(RunStatus.Decision);
        session.ResultSummary.Should().Be("First call");
    }

    [Fact]
    public void ToMeta_ReturnsCorrectFields()
    {
        var sessionId = Guid.NewGuid().ToString();
        using var session = new Session(sessionId, "Meta test", _tempDir);
        session.AppendLine("Line one");
        session.AppendLine("Line two");

        var meta = session.ToMeta();

        meta.SessionId.Should().Be(sessionId);
        meta.Topic.Should().Be("Meta test");
        meta.Status.Should().Be(RunStatus.Running);
        meta.FinishedAt.Should().BeNull();
        meta.LineCount.Should().Be(2);
    }

    [Fact]
    public void KillProcess_ReturnsFalse_WhenNoProcessSet()
    {
        using var session = new Session(Guid.NewGuid().ToString(), "Kill test", _tempDir);
        var result = session.KillProcess();
        result.Should().BeFalse();
    }
}
