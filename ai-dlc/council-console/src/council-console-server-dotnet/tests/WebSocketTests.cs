using System.Net;
using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class WebSocketTests : IClassFixture<WebApplicationFactory<Program>>, IDisposable
{
    private readonly WebApplicationFactory<Program> _factory;
    private readonly List<WebSocket> _sockets = new();

    public WebSocketTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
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
    }

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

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
    public async Task ConnectToValidRunningRun_ReceivesCatchUpAndLiveMessages()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator", "TestAgent" });
        
        // Add some existing lines
        run.AppendLine("Coordinator", "Line 1");
        run.AppendLine("TestAgent", "Line 2");

        // Act
        var socket = await ConnectWebSocketAsync($"/council/stream/{run.RunId}");

        // Assert: receive catch-up messages
        var msg1 = await ReceiveMessageAsync(socket);
        var msg2 = await ReceiveMessageAsync(socket);
        
        var line1 = JsonSerializer.Deserialize<RunMessage>(msg1, JsonOptions);
        var line2 = JsonSerializer.Deserialize<RunMessage>(msg2, JsonOptions);
        
        line1.Should().NotBeNull();
        line1!.Type.Should().Be(RunMessageType.Line);
        line1.Speaker.Should().Be("Coordinator");
        line1.Text.Should().Be("Line 1");
        
        line2.Should().NotBeNull();
        line2!.Type.Should().Be(RunMessageType.Line);
        line2.Speaker.Should().Be("TestAgent");
        line2.Text.Should().Be("Line 2");

        // Send a live message
        run.AppendLine("Coordinator", "Line 3");

        // Assert: receive live message
        var msg3 = await ReceiveMessageAsync(socket);
        var line3 = JsonSerializer.Deserialize<RunMessage>(msg3, JsonOptions);
        
        line3.Should().NotBeNull();
        line3!.Type.Should().Be(RunMessageType.Line);
        line3.Speaker.Should().Be("Coordinator");
        line3.Text.Should().Be("Line 3");

        // Finish the run
        run.Finish(RunStatus.Decision);

        // Assert: receive done message
        var doneMsg = await ReceiveMessageAsync(socket);
        var done = JsonSerializer.Deserialize<RunMessage>(doneMsg, JsonOptions);
        
        done.Should().NotBeNull();
        done!.Type.Should().Be(RunMessageType.Done);
        done.Status.Should().Be(RunStatus.Decision);
        done.FinishedAt.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public async Task ConnectToFinishedRun_ReceivesCatchUpAndDoneThenCloses()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator" });
        
        run.AppendLine("Coordinator", "Line 1");
        run.Finish(RunStatus.Completed);

        // Act
        var socket = await ConnectWebSocketAsync($"/council/stream/{run.RunId}");

        // Assert: receive catch-up line
        var lineMsg = await ReceiveMessageAsync(socket);
        var line = JsonSerializer.Deserialize<RunMessage>(lineMsg, JsonOptions);
        
        line.Should().NotBeNull();
        line!.Type.Should().Be(RunMessageType.Line);
        line.Text.Should().Be("Line 1");

        // Assert: receive done message
        var doneMsg = await ReceiveMessageAsync(socket);
        var done = JsonSerializer.Deserialize<RunMessage>(doneMsg, JsonOptions);
        
        done.Should().NotBeNull();
        done!.Type.Should().Be(RunMessageType.Done);
        done.Status.Should().Be(RunStatus.Completed);
        done.FinishedAt.Should().NotBeNullOrEmpty();

        // Assert: socket should be closed
        await Task.Delay(100); // Give time for close
        socket.State.Should().BeOneOf(WebSocketState.Closed, WebSocketState.CloseReceived);
    }

    [Fact]
    public async Task ConnectToInvalidRunId_ReceivesErrorAndCloses()
    {
        // Act
        var socket = await ConnectWebSocketAsync("/council/stream/nonexistent-run-id");

        // Assert: receive error message
        var errorMsg = await ReceiveMessageAsync(socket);
        var error = JsonSerializer.Deserialize<JsonElement>(errorMsg);
        
        error.GetProperty("type").GetString().Should().Be("error");
        error.GetProperty("message").GetString().Should().Be("run not found");

        // Assert: socket should be closed (or closing)
        await Task.Delay(100); // Give time for close
        socket.State.Should().BeOneOf(WebSocketState.Closed, WebSocketState.CloseReceived, WebSocketState.CloseSent);
    }

    [Fact]
    public async Task ConnectToRunWithIntermediateLines_IncludesIntermediateFlag()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator" });
        
        run.AppendLine("Coordinator", "Final line", intermediate: false);
        run.AppendLine("Coordinator", "Intermediate line", intermediate: true);

        // Act
        var socket = await ConnectWebSocketAsync($"/council/stream/{run.RunId}");

        // Assert: receive both messages with correct intermediate flags
        var msg1 = await ReceiveMessageAsync(socket);
        var msg2 = await ReceiveMessageAsync(socket);
        
        var line1 = JsonSerializer.Deserialize<RunMessage>(msg1, JsonOptions);
        var line2 = JsonSerializer.Deserialize<RunMessage>(msg2, JsonOptions);
        
        line1.Should().NotBeNull();
        line1!.Intermediate.Should().BeFalse();
        line1.Text.Should().Be("Final line");
        
        line2.Should().NotBeNull();
        line2!.Intermediate.Should().BeTrue();
        line2.Text.Should().Be("Intermediate line");
    }

    [Fact]
    public async Task ClientDisconnect_UnsubscribesFromRun()
    {
        // Arrange
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator" });
        
        var socket = await ConnectWebSocketAsync($"/council/stream/{run.RunId}");

        // Act: disconnect client
        if (socket.State == WebSocketState.Open)
        {
            await socket.CloseAsync(WebSocketCloseStatus.NormalClosure, "Client disconnect", CancellationToken.None);
        }
        await Task.Delay(200); // Give time for unsubscribe

        // Assert: appending lines after disconnect should not cause errors
        // (The channel should be closed, so no exceptions should occur)
        run.AppendLine("Coordinator", "After disconnect");
        
        // Verify run is still functional
        run.Status.Should().Be(RunStatus.Running);
        run.Lines.Should().HaveCount(1);
    }
}
