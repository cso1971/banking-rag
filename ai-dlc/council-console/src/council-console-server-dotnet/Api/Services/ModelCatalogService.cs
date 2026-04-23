using System.Text.Json;
using System.Text.RegularExpressions;
using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;

namespace CouncilConsoleServer.Api.Services;

public sealed class ModelCatalogService
{
    private static readonly JsonSerializerOptions Json = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly string _councilConsoleRoot;
    private readonly Func<string, int> _runsCount; // configPath → runs count

    public ModelCatalogService(string councilConsoleRoot, Func<string, int> runsCount)
    {
        _councilConsoleRoot = councilConsoleRoot;
        _runsCount = runsCount;
    }

    public IReadOnlyList<ApiModel> List()
    {
        var modelsDir = Path.Combine(_councilConsoleRoot, "council-models");
        if (!Directory.Exists(modelsDir)) return Array.Empty<ApiModel>();

        var result = new List<ApiModel>();
        foreach (var dir in Directory.GetDirectories(modelsDir).OrderBy(d => d))
        {
            var model = TryBuildModel(dir);
            if (model is not null) result.Add(model);
        }
        return result;
    }

    public ApiModel? GetById(string id)
    {
        var dir = Path.Combine(_councilConsoleRoot, "council-models", id);
        return Directory.Exists(dir) ? TryBuildModel(dir) : null;
    }

    private ApiModel? TryBuildModel(string dir)
    {
        var id = Path.GetFileName(dir);
        var configPath = Path.Combine(dir, "council.config.json");
        if (!File.Exists(configPath)) return null;

        CouncilConfig config;
        try
        {
            config = ConfigLoader.LoadConfigAsync(configPath).GetAwaiter().GetResult();
        }
        catch { return null; }

        var readmePath = Path.Combine(dir, "README.md");
        var (readmeName, readmeDesc) = ParseReadme(readmePath, id);
        var meta = LoadMetaOrDefault(Path.Combine(dir, "model.meta.json"));

        var agents = new List<string> { "Coordinator" };
        agents.AddRange(config.Agents.Teammates.Select(t => t.Name));

        var configPathRel = Path.GetRelativePath(_councilConsoleRoot, configPath)
                                .Replace('\\', '/');

        return new ApiModel(
            Id: id,
            Name: readmeName,
            Pattern: meta.Pattern ?? "unknown",
            Desc: meta.Desc ?? readmeDesc,
            Detail: meta.Detail ?? readmeDesc,
            Agents: agents,
            Outcomes: meta.Outcomes ?? DefaultOutcomes,
            ConfigPath: configPathRel,
            Runs: _runsCount(configPathRel),
            Group: meta.Group ?? ApiModelGroup.Specialist);
    }

    private static readonly ApiOutcome[] DefaultOutcomes =
        { ApiOutcome.Decision, ApiOutcome.Rejection, ApiOutcome.Escalation };

    private static (string Name, string Desc) ParseReadme(string path, string fallbackId)
    {
        if (!File.Exists(path)) return (Prettify(fallbackId), "");
        var text = File.ReadAllText(path);
        var h1 = Regex.Match(text, @"^#\s+(.+)$", RegexOptions.Multiline);
        var name = h1.Success ? h1.Groups[1].Value.Trim() : Prettify(fallbackId);

        var stripped = Regex.Replace(text, @"^#\s+.+$", "", RegexOptions.Multiline).TrimStart();
        var firstPara = stripped.Split("\n\n", 2)[0].Trim();
        if (firstPara.Length > 200) firstPara = firstPara[..200] + "…";
        return (name, firstPara);
    }

    private static string Prettify(string id) =>
        string.Join(' ', id.Split('-').Select(w => char.ToUpper(w[0]) + w[1..]));

    private static ApiModelMeta LoadMetaOrDefault(string path)
    {
        if (!File.Exists(path)) return new ApiModelMeta(null, null, null, null, null);
        try
        {
            var text = File.ReadAllText(path);
            using var doc = JsonDocument.Parse(text);
            var root = doc.RootElement;

            string? pattern = root.TryGetProperty("pattern", out var p) ? p.GetString() : null;
            string? desc    = root.TryGetProperty("desc",    out var d) ? d.GetString() : null;
            string? detail  = root.TryGetProperty("detail",  out var dt) ? dt.GetString() : null;

            ApiModelGroup? group = null;
            if (root.TryGetProperty("group", out var g) && g.GetString() is { } gs)
            {
                if (!Enum.TryParse(gs, ignoreCase: true, out ApiModelGroup parsed))
                    return new ApiModelMeta(null, null, null, null, null); // invalid file → discard
                group = parsed;
            }

            List<ApiOutcome>? outcomes = null;
            if (root.TryGetProperty("outcomes", out var o) && o.ValueKind == JsonValueKind.Array)
            {
                outcomes = new List<ApiOutcome>();
                foreach (var item in o.EnumerateArray())
                {
                    var v = item.GetString() ?? "";
                    outcomes.Add(v switch
                    {
                        "decision"   => ApiOutcome.Decision,
                        "rejection"  => ApiOutcome.Rejection,
                        "escalation" => ApiOutcome.Escalation,
                        _            => throw new JsonException("invalid outcome")
                    });
                }
            }

            return new ApiModelMeta(pattern, desc, detail, group, outcomes);
        }
        catch
        {
            return new ApiModelMeta(null, null, null, null, null);
        }
    }
}
