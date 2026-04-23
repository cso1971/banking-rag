using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Api.Services;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests.Api;

public class RunQueryServiceTests
{
    private readonly RunManager _runs = new();

    private RunQueryService Build()
    {
        var so = new CouncilConsoleServer.Configuration.ServerOptions
        {
            Port = 8002,
            ConsoleServerUrl = "http://localhost:8002",
            SessionsDir = Path.GetTempPath(),
            CouncilConsoleRoot = Path.GetTempPath()
        };
        var sm = new SessionManager(_runs, so);
        var models = new ModelCatalogService(so.CouncilConsoleRoot, _ => 0);
        return new RunQueryService(_runs, sm, models);
    }

    [Fact]
    public void ListActive_ReturnsOnlyRunning()
    {
        var svc = Build();
        var running = _runs.CreateRun("running-topic", new[] { "Coordinator" });
        var finished = _runs.CreateRun("finished-topic", new[] { "Coordinator" });
        finished.Finish(RunStatus.Decision);

        var active = svc.ListActive();
        active.Should().ContainSingle()
              .Which.Id.Should().Be(running.RunId);
    }

    [Fact]
    public void Get_ReturnsNullForUnknown()
    {
        var svc = Build();
        svc.Get("does-not-exist").Should().BeNull();
    }

    [Fact]
    public void List_PagesUsingCursor()
    {
        var svc = Build();
        for (int i = 0; i < 5; i++) _runs.CreateRun($"topic-{i}", new[] { "Coordinator" });

        var page1 = svc.List(filter: null, limit: 2, cursor: null);
        page1.Items.Should().HaveCount(2);
        page1.NextCursor.Should().NotBeNull();

        var page2 = svc.List(filter: null, limit: 2, cursor: page1.NextCursor);
        page2.Items.Should().HaveCount(2);

        var ids1 = page1.Items.Select(r => r.Id).ToHashSet();
        var ids2 = page2.Items.Select(r => r.Id).ToHashSet();
        ids1.Intersect(ids2).Should().BeEmpty();
    }
}
