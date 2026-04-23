using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using CouncilConsoleServer.Models;

namespace CouncilConsoleServer.Services;

public record ComposeOptions(
    CouncilConfig Config,
    string Topic,
    string BasePath,
    string? RunId = null,
    string? ConsoleServerUrl = null);

public record ComposedPrompt(string Prompt, string TopicSlug);

public static class PromptComposer
{
    private const int MaxSlugLength = 80;

    public static string ToSlug(string text)
    {
        var slug = text.ToLowerInvariant();
        slug = slug.Normalize(NormalizationForm.FormD);
        slug = Regex.Replace(slug, @"[\u0300-\u036f]", "");
        slug = Regex.Replace(slug, @"[^a-z0-9]+", "-");
        slug = slug.Trim('-');

        if (slug.Length <= MaxSlugLength)
            return slug;

        var truncated = slug[..MaxSlugLength].TrimEnd('-');
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(text));
        var hash = Convert.ToHexStringLower(hashBytes)[..8];
        return $"{truncated}-{hash}";
    }

    public static async Task<ComposedPrompt> ComposePromptAsync(ComposeOptions options)
    {
        var config = options.Config;
        var topic = options.Topic;
        var basePath = options.BasePath;
        var topicSlug = ToSlug(topic);

        var coordinatorPath = Path.Combine(basePath, config.Agents.Coordinator.PromptFile);
        var template = await File.ReadAllTextAsync(coordinatorPath);

        template = template.Replace("{{TOPIC}}", topic);
        template = template.Replace("{{TOPIC_SLUG}}", topicSlug);
        template = template.Replace("{{TEAMMATES_TABLE}}", BuildTeammatesTable(config.Agents.Teammates));

        var hasConsole = !string.IsNullOrEmpty(options.RunId) && !string.IsNullOrEmpty(options.ConsoleServerUrl);
        var reportUrl = hasConsole
            ? $"{options.ConsoleServerUrl}/council/run/{options.RunId}/agent-log"
            : null;

        var spawnTasks = config.Agents.Teammates.Select(t => ReadTeammatePromptAsync(basePath, t, reportUrl));
        var spawnSections = await Task.WhenAll(spawnTasks);

        var councilConsolePreamble = hasConsole
            ? string.Join(
                "\n",
                "## COUNCIL CONSOLE — MANDATORY BEHAVIOR",
                "",
                "You are being run by the **Council Console**. The run has already started.",
                "",
                "- Your **first response** must be to **spawn the three investigators** (Investigator SAML, Investigator YARP, Investigator Data). Do **not** output any greeting, question, or \"what would you like\" — spawn them immediately using the spawn prompts below.",
                "- If you do not spawn the three investigators in your first response, the run fails and no report is saved.",
                "- After spawning, run Round 1, then Round 2 (and more if needed), then write round-1.md, round-2.md, and findings.md to the log directory. The log directory is pre-created; write the files into it.",
                "- Do **not** ask the user what to do or offer options (Option 1 / Option 2 / \"Which would be most helpful?\").",
                "",
                "---",
                "")
            : "";

        var councilParamLines = new List<string>
        {
            $"- **Max rounds**: {config.MaxRounds}",
            $"- **Teammate mode**: {config.TeammateMode}",
            $"- **Model**: {config.Model}",
            $"- **Require plan approval**: {config.RequirePlanApproval}",
        };

        if (hasConsole)
        {
            councilParamLines.Add("");
            councilParamLines.Add("- **This run is non-interactive**: Do not wait for plan approval. Spawn the investigators and let them run; treat approval as granted.");
        }

        councilParamLines.Add($"- **Log directory**: {config.LogDir}/{topicSlug}/");

        if (hasConsole)
        {
            councilParamLines.Add("");
            councilParamLines.Add("- **Log directory pre-created**: The folder already exists. Write `round-1.md`, `round-2.md`, and `findings.md` directly into it. Do not skip writing these files.");
        }

        councilParamLines.Add("");

        var promptParts = new List<string>
        {
            councilConsolePreamble,
            template.Trim(),
            "",
            "---",
            "",
            "## Teammate Spawn Prompts",
            "",
            "Use the prompts below as each teammate's system instructions when spawning.",
            "",
            string.Join("\n\n", spawnSections),
            "",
            "---",
            "",
            "## Council Parameters",
            "",
        };
        promptParts.AddRange(councilParamLines);

        var prompt = string.Join("\n", promptParts);

        if (hasConsole)
        {
            prompt += string.Join(
                "\n",
                "",
                "---",
                "",
                "## Council Console real-time reporting",
                "",
                "Each teammate has received a Council Console Report URL in their spawn prompt. They will POST their round responses to the server automatically. No action needed from you.",
                "",
                "---",
                "",
                "## Execution instruction (Council Console)",
                "",
                "**Execute the protocol in this run.** Your first response must spawn all teammates and start Round 1. Do not ask \"what would you like me to do\" or offer Option 1/Option 2/Option 3. You must write `round-1.md`, `round-2.md`, and `findings.md` to the **Log directory** path stated in Council Parameters above; the run is only successful if those files exist on disk in that path.",
                "",
                "---",
                "",
                "## Start now",
                "",
                "Your **next action** must be to spawn the three investigators (Investigator SAML, Investigator YARP, Investigator Data). Do not reply with any other text first. Spawn them now.",
                "");
        }

        return new ComposedPrompt(prompt, topicSlug);
    }

    private static string BuildTeammatesTable(IReadOnlyList<TeammateConfig> teammates)
    {
        var rows = teammates.Select(t => $"| **{t.Name}** | `{t.PromptFile}` |");
        return string.Join(
            "\n",
            new[]
            {
                "| Teammate | Spawn prompt file |",
                "|----------|-------------------|",
            }.Concat(rows));
    }

    private static async Task<string> ReadTeammatePromptAsync(
        string basePath,
        TeammateConfig teammate,
        string? reportUrl)
    {
        var promptPath = Path.Combine(basePath, teammate.PromptFile);
        var content = await File.ReadAllTextAsync(promptPath);

        if (reportUrl is not null)
        {
            content +=
                "\n\n---\n\n**Council Console Report URL**: `" + reportUrl +
                "`\n\nUse this exact URL for your POST requests after each round response. Send multiple POSTs per round: use body field `" +
                "\"intermediate\": true" +
                "` for step-by-step updates (e.g. starting, reasoning, details), and omit it for the final full response.";
        }

        return string.Join(
            "\n",
            $"### {teammate.Name}",
            "",
            $"<spawn-prompt name=\"{teammate.Name}\">",
            content.Trim(),
            "</spawn-prompt>");
    }
}
