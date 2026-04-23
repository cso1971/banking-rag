using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class ConfigLoaderTests
{
    private static string FixturesRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "test", "fixtures");
                if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "valid-config.json")))
                    return candidate;

                dir = dir.Parent;
            }

            throw new InvalidOperationException("Could not locate council-console/test/fixtures from test run directory.");
        }
    }

    private static string Fixture(string relativeUnderFixtures) =>
        Path.Combine(FixturesRoot, relativeUnderFixtures);

    [Fact]
    public async Task LoadConfig_ValidConfig_ReturnsExpectedValues()
    {
        var path = Fixture("valid-config.json");

        var config = await ConfigLoader.LoadConfigAsync(path);

        config.MaxRounds.Should().Be(2);
        config.TeammateMode.Should().Be("in-process");
        config.Model.Should().Be("claude-sonnet-4-20250514");
        config.RequirePlanApproval.Should().BeFalse();
        config.LogDir.Should().Be("council-log");
        config.AdditionalDirs.Should().BeNull();
        config.Agents.Coordinator.PromptFile.Should().Be("agents/coordinator.md");
        config.Agents.Teammates.Should().HaveCount(1);
        config.Agents.Teammates[0].Name.Should().Be("TestAgent");
        config.Agents.Teammates[0].PromptFile.Should().Be("agents/test-agent.md");
    }

    [Fact]
    public async Task LoadConfig_FileNotFound_ThrowsWithExactMessage()
    {
        var missing = Path.Combine(FixturesRoot, "nonexistent-config-7f3a2c1e.json");
        var expected = $"Config file not found: {Path.GetFullPath(missing)}";

        var act = async () => await ConfigLoader.LoadConfigAsync(missing);

        var ex = await act.Should().ThrowAsync<ConfigException>();
        ex.Which.Message.Should().Be(expected);
    }

    [Fact]
    public async Task LoadConfig_InvalidJson_ThrowsWithExactMessage()
    {
        var temp = Path.Combine(Path.GetTempPath(), $"council-invalid-json-{Guid.NewGuid():N}.json");
        await File.WriteAllTextAsync(temp, "{ not json");

        try
        {
            var act = async () => await ConfigLoader.LoadConfigAsync(temp);

            var ex = await act.Should().ThrowAsync<ConfigException>();
            ex.Which.Message.Should().StartWith("Invalid JSON in config file:");
        }
        finally
        {
            try { File.Delete(temp); } catch { /* ignore */ }
        }
    }

    [Theory]
    [InlineData("invalid-configs/null-root.json", "Config must be a JSON object")]
    [InlineData("invalid-configs/maxRounds-string.json", "\"maxRounds\" must be a finite number")]
    [InlineData("invalid-configs/missing-maxRounds.json", "\"maxRounds\" must be a finite number")]
    [InlineData("invalid-configs/array-root.json", "\"maxRounds\" must be a finite number")]
    [InlineData("invalid-configs/maxRounds-zero.json", "\"maxRounds\" must be >= 1, got 0")]
    [InlineData("invalid-configs/missing-teammateMode.json", "\"teammateMode\" must be a non-empty string")]
    [InlineData("invalid-configs/missing-model.json", "\"model\" must be a non-empty string")]
    [InlineData("invalid-configs/missing-requirePlanApproval.json", "\"requirePlanApproval\" must be a boolean")]
    [InlineData("invalid-configs/missing-logDir.json", "\"logDir\" must be a non-empty string")]
    [InlineData("invalid-configs/agents-null.json", "\"agents\" must be an object")]
    [InlineData("invalid-configs/coordinator-null.json", "\"agents.coordinator\" must be an object")]
    [InlineData("invalid-configs/coordinator-missing-promptFile.json", "\"agents.coordinator.promptFile\" must be a non-empty string")]
    [InlineData("invalid-configs/teammates-not-array.json", "\"agents.teammates\" must be an array")]
    [InlineData("invalid-configs/empty-teammates.json", "\"agents.teammates\" must contain at least one teammate")]
    [InlineData("invalid-configs/teammate-null-entry.json", "\"agents.teammates[0]\" must be an object")]
    [InlineData("invalid-configs/teammate-missing-name.json", "\"agents.teammates[0].name\" must be a non-empty string")]
    [InlineData("invalid-configs/teammate-missing-promptFile.json", "\"agents.teammates[0].promptFile\" must be a non-empty string")]
    [InlineData("invalid-configs/additionalDirs-not-array.json", "\"additionalDirs\" must be an array of strings")]
    [InlineData("invalid-configs/additionalDirs-empty-string.json", "\"additionalDirs[0]\" must be a non-empty string")]
    public async Task LoadConfig_InvalidFixture_ThrowsConfigExceptionWithExactMessage(string relativePath, string expectedMessage)
    {
        var path = Fixture(relativePath);

        var act = async () => await ConfigLoader.LoadConfigAsync(path);

        var ex = await act.Should().ThrowAsync<ConfigException>();
        ex.Which.Message.Should().Be(expectedMessage);
    }
}
