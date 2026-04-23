using System.Text.RegularExpressions;
using CouncilConsoleServer.Api.Dto;

namespace CouncilConsoleServer.Api.Services;

public sealed class AgentCatalogService
{
    private readonly string _councilConsoleRoot;
    private readonly ModelCatalogService _models;
    private readonly AgentBadgeService _badges;
    private readonly Func<string /*councilModelId*/, string /*agentName*/, ApiAgentStats> _agentStats;

    public AgentCatalogService(
        string councilConsoleRoot,
        ModelCatalogService models,
        AgentBadgeService badges,
        Func<string, string, ApiAgentStats> agentStats)
    {
        _councilConsoleRoot = councilConsoleRoot;
        _models = models;
        _badges = badges;
        _agentStats = agentStats;
    }

    public IReadOnlyList<ApiAgent> List()
    {
        var byName = new Dictionary<string, List<(string ModelId, ApiAgentInstance Inst, string Role, List<string> Skills)>>();

        foreach (var m in _models.List())
        {
            var modelDir = Path.Combine(_councilConsoleRoot, "council-models", m.Id);
            foreach (var agentName in m.Agents) // Coordinator + teammates
            {
                var agentId = Slug(agentName);
                var mdPath = Path.Combine(modelDir, "agents", $"{agentId}.md");
                var (role, skills, prompt) = ParseAgentMarkdown(mdPath);

                var inst = new ApiAgentInstance(
                    CouncilModelId: m.Id,
                    QualifiedId: $"{m.Id}/{agentId}",
                    Prompt: prompt,
                    Stats: _agentStats(m.Id, agentName));

                if (!byName.TryGetValue(agentName, out var list))
                    byName[agentName] = list = new();
                list.Add((m.Id, inst, role, skills));
            }
        }

        var result = new List<ApiAgent>();
        foreach (var (name, instances) in byName.OrderBy(kv => kv.Key))
        {
            instances.Sort((a, b) => string.Compare(a.ModelId, b.ModelId, StringComparison.Ordinal));
            var primary = instances[0];
            var (color, shape) = _badges.Badge(name);

            var skillsUnion = instances.SelectMany(i => i.Skills).Distinct().ToArray();

            // aggregated stats = weighted by runs
            var totalRuns = instances.Sum(i => i.Inst.Stats.Runs);
            double avgRounds = 0, decisionRate = 0;
            if (totalRuns > 0)
            {
                avgRounds    = instances.Sum(i => i.Inst.Stats.AvgRounds    * i.Inst.Stats.Runs) / totalRuns;
                decisionRate = instances.Sum(i => i.Inst.Stats.DecisionRate * i.Inst.Stats.Runs) / totalRuns;
            }

            result.Add(new ApiAgent(
                Id: Slug(name),
                Name: name,
                Short: name.Length >= 3 ? name[..3].ToUpperInvariant() : name.ToUpperInvariant(),
                Role: primary.Role,
                Color: color,
                Shape: shape,
                Skills: skillsUnion,
                Prompt: primary.Inst.Prompt,
                Stats: new ApiAgentStats(totalRuns, avgRounds, decisionRate),
                Instances: instances.Select(i => i.Inst).ToArray()));
        }
        return result;
    }

    public ApiAgent? GetById(string logicalId)
    {
        return List().FirstOrDefault(a => a.Id == logicalId);
    }

    private static string Slug(string s)
    {
        var chars = s.ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '-');
        var slug = new string(chars.ToArray());
        while (slug.Contains("--")) slug = slug.Replace("--", "-");
        return slug.Trim('-');
    }

    private static (string Role, List<string> Skills, string Prompt) ParseAgentMarkdown(string path)
    {
        if (!File.Exists(path))
            return ("", new List<string>(), "");

        var text = File.ReadAllText(path);

        // role = first non-heading paragraph
        var withoutH1 = Regex.Replace(text, @"^#\s+.+$", "", RegexOptions.Multiline).TrimStart();
        var firstPara = withoutH1.Split("\n\n", 2)[0].Trim();
        var role = firstPara.Length > 200 ? firstPara[..200] + "…" : firstPara;

        // skills = bullets under "## Skills" section, if present
        var skills = new List<string>();
        var skillsMatch = Regex.Match(text, @"^##\s+Skills\s*$(?<body>.*?)(?=^##\s|\z)",
            RegexOptions.Multiline | RegexOptions.Singleline);
        if (skillsMatch.Success)
        {
            var body = skillsMatch.Groups["body"].Value;
            foreach (Match m in Regex.Matches(body, @"^\s*[-*]\s+(.+)$", RegexOptions.Multiline))
                skills.Add(m.Groups[1].Value.Trim());
        }

        return (role, skills, text);
    }
}
