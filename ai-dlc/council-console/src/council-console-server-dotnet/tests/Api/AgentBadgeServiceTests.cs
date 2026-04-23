using CouncilConsoleServer.Api.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests.Api;

public class AgentBadgeServiceTests
{
    private readonly AgentBadgeService _svc = new();

    [Fact]
    public void Badge_IsDeterministic()
    {
        var (c1, s1) = _svc.Badge("Architect");
        var (c2, s2) = _svc.Badge("Architect");
        c1.Should().Be(c2);
        s1.Should().Be(s2);
    }

    [Fact]
    public void Badge_IsCaseInsensitive()
    {
        _svc.Badge("Architect").Should().Be(_svc.Badge("ARCHITECT"));
        _svc.Badge("Architect").Should().Be(_svc.Badge("architect"));
    }

    [Fact]
    public void Badge_ReturnsKnownPaletteAndShape()
    {
        var knownColors = new[] { "#60a5fa", "#f472b6", "#fbbf24", "#34d399",
                                  "#a78bfa", "#fb7185", "#22d3ee", "#facc15" };
        var knownShapes = new[] { "hexagon", "square", "triangle",
                                  "circle", "diamond", "plus" };
        var (color, shape) = _svc.Badge("Judge");
        knownColors.Should().Contain(color);
        knownShapes.Should().Contain(shape);
    }

    [Fact]
    public void Badge_SpreadsAcrossSample()
    {
        var names = new[] { "Coordinator", "Product Analyst", "Architect",
                            "QA Strategist", "Devil's Advocate", "RAG Responder",
                            "Generalist Responder", "Judge", "IHE Worker",
                            "FHIR Worker", "Legal Worker", "Internal Worker",
                            "Config Worker", "Story Analyst", "Code Archaeologist",
                            "Acceptance Gate" };
        var distinctColors = names.Select(n => _svc.Badge(n).Color).Distinct().Count();
        distinctColors.Should().BeGreaterThanOrEqualTo(6);
    }
}
