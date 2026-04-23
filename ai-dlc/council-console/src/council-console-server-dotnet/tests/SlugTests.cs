using System.Text.Json;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class SlugTests
{
    private static string FixturesRoot
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "test", "fixtures");
                if (Directory.Exists(candidate) && File.Exists(Path.Combine(candidate, "slug-vectors.json")))
                    return candidate;

                dir = dir.Parent;
            }

            throw new InvalidOperationException("Could not locate council-console/test/fixtures/slug-vectors.json from test run directory.");
        }
    }

    public static IEnumerable<object[]> SlugVectors()
    {
        var path = Path.Combine(FixturesRoot, "slug-vectors.json");
        var json = File.ReadAllText(path);
        var vectors = JsonSerializer.Deserialize<List<SlugVector>>(json, SlugJsonOptions)
            ?? throw new InvalidOperationException("slug-vectors.json deserialized to null.");

        foreach (var v in vectors)
            yield return [v.Input, v.Expected];
    }

    private static readonly JsonSerializerOptions SlugJsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private sealed class SlugVector
    {
        public string Input { get; set; } = "";
        public string Expected { get; set; } = "";
    }

    [Theory]
    [MemberData(nameof(SlugVectors))]
    public void ToSlug_MatchesSharedFixture(string input, string expected)
    {
        PromptComposer.ToSlug(input).Should().Be(expected);
    }
}
