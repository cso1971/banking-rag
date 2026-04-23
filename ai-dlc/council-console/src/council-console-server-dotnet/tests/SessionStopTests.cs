using System.Net;
using System.Net.Http.Json;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class SessionStopTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public SessionStopTests(WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task StopSession_Returns404_WhenSessionNotFound()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsync("/sessions/nonexistent-id/stop", null);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("Session not found");
    }

    [Fact]
    public async Task StopSession_Returns409_WhenSessionNotRunning()
    {
        // NOTE: Testing a "finished run" requires a completed council run in RunManager.
        // The 409 path is validated at unit level via Run.KillProcess() returning false
        // when process is null or HasExited. For integration test, we verify the route
        // handles the case correctly. A real finished run test would require complex setup.
        // This test verifies the route exists and returns 409 for non-running status.
        using var scope = _factory.Services.CreateScope();
        var runManager = scope.ServiceProvider.GetRequiredService<RunManager>();
        var run = runManager.CreateRun("Test topic", new[] { "Coordinator" });
        run.Finish(RunStatus.Decision);

        var client = _factory.CreateClient();
        var response = await client.PostAsync($"/sessions/{run.RunId}/stop", null);
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);
        var body = await response.Content.ReadFromJsonAsync<ErrorResponse>();
        body.Should().NotBeNull();
        body!.Error.Should().Be("Session is not running");
    }

    [Fact]
    public async Task StopSession_Returns404_ForNonExistentId()
    {
        var client = _factory.CreateClient();
        var response = await client.PostAsync($"/sessions/{Guid.NewGuid()}/stop", null);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task StopSession_RouteExists_NoMethodNotAllowedFor404()
    {
        // Verifies the route is registered (not a 405 Method Not Allowed)
        var client = _factory.CreateClient();
        var response = await client.PostAsync("/sessions/any-id/stop", null);
        // 404 (session not found) is expected, NOT 405 (method not allowed)
        response.StatusCode.Should().NotBe(HttpStatusCode.MethodNotAllowed);
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    private record ErrorResponse(string Error);
}
