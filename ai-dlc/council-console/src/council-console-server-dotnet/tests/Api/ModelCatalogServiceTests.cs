using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Api.Services;
using FluentAssertions;
using System.Text.Json;
using Xunit;

namespace CouncilConsoleServer.Tests.Api;

public class ModelCatalogServiceTests : IDisposable
{
    private readonly string _root;

    public ModelCatalogServiceTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "ccs-model-catalog-" + Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(_root, "council-models"));
    }

    public void Dispose()
    {
        try { Directory.Delete(_root, recursive: true); } catch { }
    }

    private void CreateModel(string id, string? readmeH1, string? configJson, string? metaJson)
    {
        var dir = Path.Combine(_root, "council-models", id);
        Directory.CreateDirectory(Path.Combine(dir, "agents"));
        if (readmeH1 is not null)
            File.WriteAllText(Path.Combine(dir, "README.md"), readmeH1 + "\n\nBody description.\n");
        if (configJson is not null)
            File.WriteAllText(Path.Combine(dir, "council.config.json"), configJson);
        if (metaJson is not null)
            File.WriteAllText(Path.Combine(dir, "model.meta.json"), metaJson);
    }

    [Fact]
    public void List_ReturnsEmpty_WhenNoModels()
    {
        var svc = new ModelCatalogService(_root, runsCount: _ => 0);
        svc.List().Should().BeEmpty();
    }

    [Fact]
    public void List_AppliesDefaults_WhenNoMetaJson()
    {
        CreateModel("demo-model",
            readmeH1: "# Demo Model — Deliberative",
            configJson: """{"maxRounds":3,"teammateMode":"in-process","model":"sonnet","requirePlanApproval":false,"logDir":"council-log","agents":{"coordinator":{"promptFile":"agents/coordinator.md"},"teammates":[{"name":"Architect","promptFile":"agents/architect.md"}]}}""",
            metaJson: null);

        var svc = new ModelCatalogService(_root, runsCount: _ => 0);
        var models = svc.List();

        models.Should().HaveCount(1);
        var m = models[0];
        m.Id.Should().Be("demo-model");
        m.Name.Should().Be("Demo Model — Deliberative");
        m.Pattern.Should().Be("unknown");
        m.Group.Should().Be(ApiModelGroup.Specialist);
        m.Outcomes.Should().BeEquivalentTo(new[] { ApiOutcome.Decision, ApiOutcome.Rejection, ApiOutcome.Escalation });
        m.Agents.Should().BeEquivalentTo(new[] { "Coordinator", "Architect" });
        m.ConfigPath.Should().EndWith("council.config.json");
    }

    [Fact]
    public void List_OverridesFromMetaJson()
    {
        CreateModel("dispatch-1",
            readmeH1: "# Dispatch 1",
            configJson: """{"maxRounds":2,"teammateMode":"in-process","model":"sonnet","requirePlanApproval":false,"logDir":"council-log","agents":{"coordinator":{"promptFile":"agents/o.md"},"teammates":[{"name":"Worker","promptFile":"agents/worker.md"}]}}""",
            metaJson: """{"pattern":"dispatch","group":"Specialist","outcomes":["decision","escalation"],"desc":"Fan-out producer","detail":"No voting."}""");

        var svc = new ModelCatalogService(_root, runsCount: _ => 0);
        var m = svc.List().Single(x => x.Id == "dispatch-1");

        m.Pattern.Should().Be("dispatch");
        m.Desc.Should().Be("Fan-out producer");
        m.Detail.Should().Be("No voting.");
        m.Outcomes.Should().BeEquivalentTo(new[] { ApiOutcome.Decision, ApiOutcome.Escalation });
    }

    [Fact]
    public void List_FallsBackOnInvalidMetaJson()
    {
        CreateModel("bad-meta",
            readmeH1: "# Bad Meta",
            configJson: """{"maxRounds":2,"teammateMode":"in-process","model":"sonnet","requirePlanApproval":false,"logDir":"council-log","agents":{"coordinator":{"promptFile":"agents/o.md"},"teammates":[{"name":"Worker","promptFile":"agents/worker.md"}]}}""",
            metaJson: """{"group":"NotAGroup"}""");

        var svc = new ModelCatalogService(_root, runsCount: _ => 0);
        var m = svc.List().Single(x => x.Id == "bad-meta");
        m.Group.Should().Be(ApiModelGroup.Specialist);
    }

    [Fact]
    public void GetById_ReturnsNull_WhenMissing()
    {
        var svc = new ModelCatalogService(_root, runsCount: _ => 0);
        svc.GetById("no-such").Should().BeNull();
    }
}
