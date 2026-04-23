using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using CouncilConsoleServer.Api.Dto;
using FluentAssertions;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace CouncilConsoleServer.Tests.Api;

public class ApiEndpointsIntegrationTests : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    private static readonly JsonSerializerOptions JsonOpts = BuildJsonOptions();

    private static JsonSerializerOptions BuildJsonOptions()
    {
        var o = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
        // Typed converters first so they win over the fallback JsonStringEnumConverter.
        o.Converters.Add(new ApiClaudeModelConverter());
        o.Converters.Add(new ApiOutcomeConverter());
        o.Converters.Add(new ApiRoundStateConverter());
        o.Converters.Add(new ApiModelGroupConverter());
        o.Converters.Add(new ApiToolKindConverter());
        o.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return o;
    }

    public ApiEndpointsIntegrationTests(WebApplicationFactory<Program> f) => _factory = f;

    [Fact]
    public async Task GetRuns_ReturnsPagedShape()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/runs?limit=5");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var page = await resp.Content.ReadFromJsonAsync<ApiPagedResult<ApiRunSummary>>(JsonOpts);
        page.Should().NotBeNull();
        page!.Items.Should().NotBeNull();
    }

    [Fact]
    public async Task GetRuns_Active_ReturnsEmptyOrRunning()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/runs/active");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await resp.Content.ReadFromJsonAsync<List<ApiRunSummary>>(JsonOpts);
        items.Should().NotBeNull();
        items!.Should().OnlyContain(r => r.Outcome == ApiOutcome.Running);
    }

    [Fact]
    public async Task GetRun_NonExistent_404()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/runs/does-not-exist");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
        var err = await resp.Content.ReadFromJsonAsync<ApiError>(JsonOpts);
        err!.Code.Should().Be(ApiErrorCodes.NotFound);
    }

    [Fact]
    public async Task PostRun_InvalidBody_400()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsJsonAsync("/api/runs", new
        {
            topic = "",
            modelId = "unknown",
            claudeModel = "sonnet-4.5",
            maxRounds = 3
        });
        resp.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var err = await resp.Content.ReadFromJsonAsync<ApiError>(JsonOpts);
        err!.Field.Should().Be("topic");
    }

    [Fact]
    public async Task CancelRun_NonExistent_404()
    {
        var client = _factory.CreateClient();
        var resp = await client.PostAsync("/api/runs/nope/cancel", content: null);
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetModels_ReturnsArray()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/models");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await resp.Content.ReadFromJsonAsync<List<ApiModel>>(JsonOpts);
        items.Should().NotBeNull();
    }

    [Fact]
    public async Task GetModelById_NonExistent_404()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/models/does-not-exist");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task GetAgents_ReturnsArray()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/agents");
        resp.StatusCode.Should().Be(HttpStatusCode.OK);
        var items = await resp.Content.ReadFromJsonAsync<List<ApiAgent>>(JsonOpts);
        items.Should().NotBeNull();
    }

    [Fact]
    public async Task GetAgentById_NonExistent_404()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/agents/nope");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task RunEvents_NonExistent_404()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/runs/nope/events");
        resp.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
