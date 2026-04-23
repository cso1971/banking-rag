using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Api.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests.Api;

public class AgentCatalogServiceTests : IDisposable
{
    private readonly string _root;
    private readonly ModelCatalogService _models;
    private readonly AgentCatalogService _svc;

    public AgentCatalogServiceTests()
    {
        _root = Path.Combine(Path.GetTempPath(), "ccs-agent-catalog-" + Guid.NewGuid());
        Directory.CreateDirectory(Path.Combine(_root, "council-models"));
        SeedModel("alpha", new[] { "Architect", "QA Strategist" });
        SeedModel("beta",  new[] { "Architect", "Judge" });

        _models = new ModelCatalogService(_root, _ => 0);
        _svc = new AgentCatalogService(_root, _models, new AgentBadgeService(),
                                       agentStats: (_, _) => new ApiAgentStats(0, 0, 0));
    }

    private void SeedModel(string id, string[] teammates)
    {
        var dir = Path.Combine(_root, "council-models", id);
        Directory.CreateDirectory(Path.Combine(dir, "agents"));
        File.WriteAllText(Path.Combine(dir, "README.md"), $"# {id}\n\nDesc.");

        var tmObj = string.Join(",", teammates.Select(n =>
            $@"{{""name"":""{n}"",""promptFile"":""agents/{Slug(n)}.md""}}"));
        var json = $@"{{""maxRounds"":2,""teammateMode"":""in-process"",""model"":""sonnet"",""requirePlanApproval"":false,""logDir"":""council-log"",""agents"":{{""coordinator"":{{""promptFile"":""agents/coordinator.md""}},""teammates"":[{tmObj}]}}}}";
        File.WriteAllText(Path.Combine(dir, "council.config.json"), json);

        File.WriteAllText(Path.Combine(dir, "agents", "coordinator.md"), "# Coordinator\n\nRole: coordinates.\n\n## Skills\n- coordination\n");
        foreach (var n in teammates)
            File.WriteAllText(Path.Combine(dir, "agents", $"{Slug(n)}.md"),
                $"# {n}\n\nRole: does {n} things.\n\n## Skills\n- skill-{Slug(n)}\n- shared-skill\n");
    }
    private static string Slug(string s) => new string(s.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');

    public void Dispose() { try { Directory.Delete(_root, true); } catch { } }

    [Fact]
    public void List_GroupsSharedAgentNameAcrossModels()
    {
        var agents = _svc.List();
        var architect = agents.Single(a => a.Name == "Architect");

        architect.Instances.Should().HaveCount(2);
        architect.Instances.Select(i => i.CouncilModelId)
            .Should().BeEquivalentTo(new[] { "alpha", "beta" }, o => o.WithStrictOrdering());
    }

    [Fact]
    public void List_UnionsSkillsAcrossInstances()
    {
        var architect = _svc.List().Single(a => a.Name == "Architect");
        architect.Skills.Should().Contain(new[] { "skill-architect", "shared-skill" });
    }

    [Fact]
    public void List_AssignsPrimaryFromAlphabeticalCouncilModelId()
    {
        // alpha comes before beta alphabetically; primary = alpha
        var architect = _svc.List().Single(a => a.Name == "Architect");
        architect.Instances.First().CouncilModelId.Should().Be("alpha");
    }

    [Fact]
    public void GetById_ReturnsByLogicalId()
    {
        var agent = _svc.GetById("architect");
        agent.Should().NotBeNull();
        agent!.Name.Should().Be("Architect");
    }

    [Fact]
    public void QualifiedId_FollowsNamespacePattern()
    {
        var architect = _svc.List().Single(a => a.Name == "Architect");
        architect.Instances.First().QualifiedId.Should().Be("alpha/architect");
    }
}
