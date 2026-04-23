using System.Text.Json;
using CouncilConsoleServer.Models;

namespace CouncilConsoleServer.Services;

public static class ConfigLoader
{
    public static async Task<CouncilConfig> LoadConfigAsync(string configPath)
    {
        var resolved = Path.GetFullPath(configPath);

        if (!File.Exists(resolved))
            throw new ConfigException($"Config file not found: {resolved}");

        var raw = await File.ReadAllTextAsync(resolved).ConfigureAwait(false);

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(raw);
        }
        catch (JsonException ex)
        {
            throw new ConfigException($"Invalid JSON in config file: {ex.Message}", ex);
        }

        try
        {
            return ValidateConfig(doc.RootElement);
        }
        finally
        {
            doc.Dispose();
        }
    }

    private static CouncilConfig ValidateConfig(JsonElement root)
    {
        // Match TS: if (raw === null || typeof raw !== "object")
        // typeof [] === "object"; typeof null === "object" but raw === null catches null first.
        if (root.ValueKind == JsonValueKind.Null)
            throw new ConfigException("Config must be a JSON object");

        if (root.ValueKind != JsonValueKind.Object && root.ValueKind != JsonValueKind.Array)
            throw new ConfigException("Config must be a JSON object");

        AssertFiniteNumber(root, "maxRounds", out var maxRounds);
        if (maxRounds < 1)
            throw new ConfigException($"\"maxRounds\" must be >= 1, got {maxRounds}");

        AssertNonEmptyString(root, "teammateMode", "teammateMode");
        AssertNonEmptyString(root, "model", "model");
        AssertBoolean(root, "requirePlanApproval");
        AssertNonEmptyString(root, "logDir", "logDir");

        // TS: obj.agents === null || typeof obj.agents !== "object" — arrays count as object in JS.
        if (!TryGetProperty(root, "agents", out var agentsEl) || agentsEl.ValueKind == JsonValueKind.Null
            || IsNotJsObject(agentsEl))
            throw new ConfigException("\"agents\" must be an object");

        if (!TryGetProperty(agentsEl, "coordinator", out var coordinatorEl) || coordinatorEl.ValueKind == JsonValueKind.Null
            || IsNotJsObject(coordinatorEl))
            throw new ConfigException("\"agents.coordinator\" must be an object");

        AssertNonEmptyString(coordinatorEl, "agents.coordinator.promptFile", "promptFile");

        if (!TryGetProperty(agentsEl, "teammates", out var teammatesEl) || teammatesEl.ValueKind != JsonValueKind.Array)
            throw new ConfigException("\"agents.teammates\" must be an array");

        var teammatesArray = teammatesEl.EnumerateArray().ToList();
        if (teammatesArray.Count == 0)
            throw new ConfigException("\"agents.teammates\" must contain at least one teammate");

        var teammates = new List<TeammateConfig>(teammatesArray.Count);
        for (var i = 0; i < teammatesArray.Count; i++)
        {
            var t = teammatesArray[i];
            if (t.ValueKind == JsonValueKind.Null || IsNotJsObject(t))
                throw new ConfigException($"\"agents.teammates[{i}]\" must be an object");

            AssertNonEmptyString(t, $"agents.teammates[{i}].name", "name");
            AssertNonEmptyString(t, $"agents.teammates[{i}].promptFile", "promptFile");

            teammates.Add(new TeammateConfig(
                t.GetProperty("name").GetString()!,
                t.GetProperty("promptFile").GetString()!));
        }

        List<string>? additionalDirs = null;
        if (TryGetProperty(root, "additionalDirs", out var additionalDirsEl))
        {
            if (additionalDirsEl.ValueKind != JsonValueKind.Array)
                throw new ConfigException("\"additionalDirs\" must be an array of strings");

            var idx = 0;
            additionalDirs = new List<string>();
            foreach (var d in additionalDirsEl.EnumerateArray())
            {
                if (d.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(d.GetString()))
                    throw new ConfigException($"\"additionalDirs[{idx}]\" must be a non-empty string");

                additionalDirs.Add(d.GetString()!);
                idx++;
            }
        }

        var coordinatorPrompt = coordinatorEl.GetProperty("promptFile").GetString()!;
        var teammateMode = root.GetProperty("teammateMode").GetString()!;
        var model = root.GetProperty("model").GetString()!;
        var requirePlanApproval = root.GetProperty("requirePlanApproval").GetBoolean();
        var logDir = root.GetProperty("logDir").GetString()!;

        return new CouncilConfig(
            (int)maxRounds,
            teammateMode,
            model,
            requirePlanApproval,
            new AgentsConfig(new CoordinatorConfig(coordinatorPrompt), teammates),
            logDir,
            additionalDirs);
    }

    /// <summary>JS typeof x !== "object" (null is already handled).</summary>
    private static bool IsNotJsObject(JsonElement el) =>
        el.ValueKind != JsonValueKind.Object && el.ValueKind != JsonValueKind.Array;

    private static bool TryGetProperty(JsonElement obj, string name, out JsonElement value)
    {
        if (obj.ValueKind != JsonValueKind.Object)
        {
            value = default;
            return false;
        }

        return obj.TryGetProperty(name, out value);
    }

    private static void AssertFiniteNumber(JsonElement obj, string field, out double value)
    {
        if (!TryGetProperty(obj, field, out var el))
            throw new ConfigException($"\"{field}\" must be a finite number");

        if (el.ValueKind != JsonValueKind.Number)
            throw new ConfigException($"\"{field}\" must be a finite number");

        value = el.GetDouble();
        if (double.IsNaN(value) || double.IsInfinity(value))
            throw new ConfigException($"\"{field}\" must be a finite number");
    }

    private static void AssertNonEmptyString(JsonElement obj, string messageField, string jsonName)
    {
        if (!TryGetProperty(obj, jsonName, out var el) || el.ValueKind != JsonValueKind.String || string.IsNullOrEmpty(el.GetString()))
            throw new ConfigException($"\"{messageField}\" must be a non-empty string");
    }

    private static void AssertBoolean(JsonElement obj, string field)
    {
        if (!TryGetProperty(obj, field, out var el) || el.ValueKind is not (JsonValueKind.True or JsonValueKind.False))
            throw new ConfigException($"\"{field}\" must be a boolean");
    }
}
