using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class PromptComposerTests
{
    private static async Task<(string Dir, CouncilConfig Config)> CreateScenarioAsync(
        string coordinatorBody,
        IReadOnlyList<(string RelativePath, string Body, string Name)> teammateFiles)
    {
        var dir = Path.Combine(Path.GetTempPath(), $"council-prompt-test-{Guid.NewGuid():N}");
        Directory.CreateDirectory(dir);

        foreach (var (rel, body, _) in teammateFiles)
        {
            var full = Path.Combine(dir, rel);
            Directory.CreateDirectory(Path.GetDirectoryName(full)!);
            await File.WriteAllTextAsync(full, body);
        }

        var teammates = teammateFiles
            .Select(f => new TeammateConfig(f.Name, f.RelativePath.Replace('\\', '/')))
            .ToList();

        var config = new CouncilConfig(
            MaxRounds: 2,
            TeammateMode: "in-process",
            Model: "test-model",
            RequirePlanApproval: false,
            new AgentsConfig(new CoordinatorConfig("coordinator.md"), teammates),
            LogDir: "council-log");

        await File.WriteAllTextAsync(Path.Combine(dir, "coordinator.md"), coordinatorBody);

        return (dir, config);
    }

    [Fact]
    public async Task ComposePromptAsync_BasicComposition_IncludesTopicSlugTableAndSpawnPrompt()
    {
        var coordinator = """
            Plan for {{TOPIC}} ({{TOPIC_SLUG}})

            {{TEAMMATES_TABLE}}
            """;
        var (dir, config) = await CreateScenarioAsync(coordinator, [("agents/a.md", "spawn body", "Agent One")]);

        try
        {
            var result = await PromptComposer.ComposePromptAsync(new ComposeOptions(config, "My Topic", dir));

            result.TopicSlug.Should().Be(PromptComposer.ToSlug("My Topic"));
            result.Prompt.Should().Contain("Plan for My Topic");
            result.Prompt.Should().Contain(result.TopicSlug);
            result.Prompt.Should().Contain("| **Agent One** | `agents/a.md` |");
            result.Prompt.Should().Contain("<spawn-prompt name=\"Agent One\">");
            result.Prompt.Should().Contain("spawn body");
            result.Prompt.Should().Contain("## Council Parameters");
            result.Prompt.Should().Contain("- **Log directory**: council-log/" + result.TopicSlug + "/");
        }
        finally
        {
            TryDelete(dir);
        }
    }

    [Fact]
    public async Task ComposePromptAsync_WithRunIdAndConsoleUrl_IncludesCouncilConsolePreamble()
    {
        var coordinator = "Topic {{TOPIC}} slug {{TOPIC_SLUG}} table {{TEAMMATES_TABLE}}";
        var (dir, config) = await CreateScenarioAsync(coordinator, [("agents/a.md", "x", "Agent One")]);

        try
        {
            var result = await PromptComposer.ComposePromptAsync(new ComposeOptions(
                config,
                "T",
                dir,
                RunId: "run-1",
                ConsoleServerUrl: "http://localhost:8002"));

            result.Prompt.Should().Contain("## COUNCIL CONSOLE — MANDATORY BEHAVIOR");
            result.Prompt.Should().Contain("## Council Console real-time reporting");
            result.Prompt.Should().Contain("http://localhost:8002/council/run/run-1/agent-log");
            result.Prompt.Should().Contain("- **This run is non-interactive**");
            result.Prompt.Should().Contain("## Start now");
        }
        finally
        {
            TryDelete(dir);
        }
    }

    [Fact]
    public async Task ComposePromptAsync_WithoutConsoleContext_OmitsPreambleAndExtraSections()
    {
        var coordinator = "c {{TOPIC}} {{TOPIC_SLUG}} {{TEAMMATES_TABLE}}";
        var (dir, config) = await CreateScenarioAsync(coordinator, [("agents/a.md", "y", "Agent One")]);

        try
        {
            var result = await PromptComposer.ComposePromptAsync(new ComposeOptions(config, "Only", dir));

            result.Prompt.Should().NotContain("## COUNCIL CONSOLE — MANDATORY BEHAVIOR");
            result.Prompt.Should().NotContain("## Council Console real-time reporting");
            result.Prompt.Should().NotContain("- **This run is non-interactive**");
            result.Prompt.Should().NotContain("## Start now");
        }
        finally
        {
            TryDelete(dir);
        }
    }

    [Fact]
    public async Task ComposePromptAsync_MultipleTeammates_IncludesAllSpawnSections()
    {
        var coordinator = "{{TOPIC}} {{TEAMMATES_TABLE}}";
        var (dir, config) = await CreateScenarioAsync(coordinator,
        [
            ("agents/one.md", "one", "Agent One"),
            ("agents/two.md", "two", "Agent Two"),
        ]);

        try
        {
            var result = await PromptComposer.ComposePromptAsync(new ComposeOptions(config, "Multi", dir));

            result.Prompt.Should().Contain("<spawn-prompt name=\"Agent One\">");
            result.Prompt.Should().Contain("<spawn-prompt name=\"Agent Two\">");
            result.Prompt.Should().Contain("one");
            result.Prompt.Should().Contain("two");
            result.Prompt.Should().Contain("| **Agent One** | `agents/one.md` |");
            result.Prompt.Should().Contain("| **Agent Two** | `agents/two.md` |");
        }
        finally
        {
            TryDelete(dir);
        }
    }

    [Fact]
    public async Task ComposePromptAsync_ReplacesPlaceholders_NoRawPlaceholdersRemain()
    {
        var coordinator = "{{TOPIC}} {{TOPIC_SLUG}} {{TEAMMATES_TABLE}}";
        var (dir, config) = await CreateScenarioAsync(coordinator, [("agents/x.md", "z", "Agent One")]);

        try
        {
            var result = await PromptComposer.ComposePromptAsync(new ComposeOptions(config, "Alpha Beta", dir));

            result.Prompt.Should().NotContain("{{TOPIC}}");
            result.Prompt.Should().NotContain("{{TOPIC_SLUG}}");
            result.Prompt.Should().NotContain("{{TEAMMATES_TABLE}}");
            result.Prompt.Should().Contain("Alpha Beta");
            result.Prompt.Should().Contain(PromptComposer.ToSlug("Alpha Beta"));
        }
        finally
        {
            TryDelete(dir);
        }
    }

    private static void TryDelete(string dir)
    {
        try
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
        catch
        {
            // ignore test cleanup failures
        }
    }
}
