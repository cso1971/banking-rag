using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CouncilConsoleServer.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class SessionWebSocketTests : IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly string _tempDir;
    private readonly string? _originalSessionsDir;
    private readonly List<WebSocket> _sockets = new();

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public SessionWebSocketTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), $"session-websocket-test-{Guid.NewGuid()}");
        Directory.CreateDirectory(_tempDir);
        _originalSessionsDir = Environment.GetEnvironmentVariable("SESSIONS_DIR");
        Environment.SetEnvironmentVariable("SESSIONS_DIR", _tempDir);
        _factory = new WebApplicationFactory<Program>();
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
        _factory.Dispose();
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
    public async Task SessionStream_NonExistent_SendsErrorThenCloses()
    {
        // Act
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var socket = await ConnectWebSocketAsync("/sessions/nonexistent-session-id/stream");

        // Assert: receive error message
        var errorMsg = await ReceiveMessageAsync(socket, cts.Token);
        var error = JsonSerializer.Deserialize<SessionErrorMessage>(errorMsg, JsonOptions);

        error.Should().NotBeNull();
        error!.Type.Should().Be("error");
        error.Message.Should().Be("Session not found");

        // Assert: socket should be closed (or closing)
        await Task.Delay(100); // Give time for close
        socket.State.Should().BeOneOf(WebSocketState.Closed, WebSocketState.CloseReceived, WebSocketState.CloseSent);
    }

    [Fact]
    public async Task SessionStream_DiskSession_SendsAllLinesThenDone()
    {
        // Arrange: create a disk session
        var sessionId = Guid.NewGuid().ToString();
        var diskSession = new
        {
            sessionId,
            topic = "Disk session topic",
            status = "decision",
            startedAt = "2026-03-20T10:00:00.0000000+00:00",
            finishedAt = "2026-03-20T10:06:00.0000000+00:00",
            resultSummary = (string?)null,
            lines = new[]
            {
                new { ts = "2026-03-20T10:00:01.0000000+00:00", text = "First line" },
                new { ts = "2026-03-20T10:00:02.0000000+00:00", text = "Second line" },
                new { ts = "2026-03-20T10:00:03.0000000+00:00", text = "Third line" }
            },
            lineCount = 3
        };
        var opts = new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
        File.WriteAllText(
            Path.Combine(_tempDir, $"{sessionId}.json"),
            JsonSerializer.Serialize(diskSession, opts));

        // Act
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var socket = await ConnectWebSocketAsync($"/sessions/{sessionId}/stream");

        // Assert: receive all line messages
        var line1Msg = await ReceiveMessageAsync(socket, cts.Token);
        var line1 = JsonSerializer.Deserialize<SessionLineMessage>(line1Msg, JsonOptions);
        line1.Should().NotBeNull();
        line1!.Type.Should().Be("line");
        line1.Ts.Should().Be("2026-03-20T10:00:01.0000000+00:00");
        line1.Text.Should().Be("First line");

        var line2Msg = await ReceiveMessageAsync(socket, cts.Token);
        var line2 = JsonSerializer.Deserialize<SessionLineMessage>(line2Msg, JsonOptions);
        line2.Should().NotBeNull();
        line2!.Type.Should().Be("line");
        line2.Ts.Should().Be("2026-03-20T10:00:02.0000000+00:00");
        line2.Text.Should().Be("Second line");

        var line3Msg = await ReceiveMessageAsync(socket, cts.Token);
        var line3 = JsonSerializer.Deserialize<SessionLineMessage>(line3Msg, JsonOptions);
        line3.Should().NotBeNull();
        line3!.Type.Should().Be("line");
        line3.Ts.Should().Be("2026-03-20T10:00:03.0000000+00:00");
        line3.Text.Should().Be("Third line");

        // Assert: receive done message
        var doneMsg = await ReceiveMessageAsync(socket, cts.Token);
        var done = JsonSerializer.Deserialize<SessionDoneMessage>(doneMsg, JsonOptions);

        done.Should().NotBeNull();
        done!.Type.Should().Be("done");
        done.Status.Should().Be(RunStatus.Decision);
        done.FinishedAt.Should().Be("2026-03-20T10:06:00.0000000+00:00");

        // Assert: socket should be closed
        await Task.Delay(100); // Give time for close
        socket.State.Should().BeOneOf(WebSocketState.Closed, WebSocketState.CloseReceived);
    }

    [Fact]
    public async Task SessionStream_RouteHandled_NotHttpNotFound()
    {
        // This test verifies that the route is handled by the middleware (not HTTP 404)
        // We use a regular HTTP request to check that the route exists
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/sessions/test-session-id/stream");

        // The route should be handled by WebSocketMiddleware, which will return 400
        // if it's not a WebSocket request (not 404)
        response.StatusCode.Should().NotBe(HttpStatusCode.NotFound);
        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }
}
