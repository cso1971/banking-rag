using System.Text.Json;
using System.Text.Json.Serialization;

namespace CouncilConsoleServer.Api.Dto;

public sealed class ApiClaudeModelConverter : JsonConverter<ApiClaudeModel>
{
    private static readonly Dictionary<ApiClaudeModel, string> Names = new()
    {
        { ApiClaudeModel.SonnetFour5, "sonnet-4.5" },
        { ApiClaudeModel.OpusFour1,   "opus-4.1"   },
        { ApiClaudeModel.HaikuFour5,  "haiku-4.5"  }
    };
    private static readonly Dictionary<string, ApiClaudeModel> Values =
        Names.ToDictionary(kv => kv.Value, kv => kv.Key, StringComparer.OrdinalIgnoreCase);

    public override ApiClaudeModel Read(ref Utf8JsonReader reader, Type t, JsonSerializerOptions o)
    {
        var s = reader.GetString() ?? "";
        if (!Values.TryGetValue(s, out var v))
            throw new JsonException($"Unknown claudeModel '{s}'");
        return v;
    }
    public override void Write(Utf8JsonWriter writer, ApiClaudeModel value, JsonSerializerOptions o)
        => writer.WriteStringValue(Names[value]);
}

public sealed class ApiOutcomeConverter : JsonConverter<ApiOutcome>
{
    private static readonly Dictionary<ApiOutcome, string> Names = new()
    {
        { ApiOutcome.Decision,   "decision"   },
        { ApiOutcome.Rejection,  "rejection"  },
        { ApiOutcome.Escalation, "escalation" },
        { ApiOutcome.Running,    "running"    },
        { ApiOutcome.Cancelled,  "cancelled"  },
        { ApiOutcome.Completed,  "completed"  }
    };
    private static readonly Dictionary<string, ApiOutcome> Values =
        Names.ToDictionary(kv => kv.Value, kv => kv.Key, StringComparer.OrdinalIgnoreCase);

    public override ApiOutcome Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        var s = r.GetString() ?? "";
        if (!Values.TryGetValue(s, out var v)) throw new JsonException($"Unknown outcome '{s}'");
        return v;
    }
    public override void Write(Utf8JsonWriter w, ApiOutcome v, JsonSerializerOptions o)
        => w.WriteStringValue(Names[v]);
}

public sealed class ApiRoundStateConverter : JsonConverter<ApiRoundState>
{
    private static readonly Dictionary<ApiRoundState, string> Names = new()
    {
        { ApiRoundState.Pending, "pending" },
        { ApiRoundState.Active,  "active"  },
        { ApiRoundState.Done,    "done"    }
    };
    private static readonly Dictionary<string, ApiRoundState> Values =
        Names.ToDictionary(kv => kv.Value, kv => kv.Key, StringComparer.OrdinalIgnoreCase);

    public override ApiRoundState Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        var s = r.GetString() ?? "";
        if (!Values.TryGetValue(s, out var v)) throw new JsonException($"Unknown roundState '{s}'");
        return v;
    }
    public override void Write(Utf8JsonWriter w, ApiRoundState v, JsonSerializerOptions o)
        => w.WriteStringValue(Names[v]);
}

public sealed class ApiModelGroupConverter : JsonConverter<ApiModelGroup>
{
    private static readonly Dictionary<ApiModelGroup, string> Names = new()
    {
        { ApiModelGroup.Foundational, "Foundational" },
        { ApiModelGroup.Exploratory,  "Exploratory"  },
        { ApiModelGroup.Voting,       "Voting"       },
        { ApiModelGroup.Specialist,   "Specialist"   }
    };
    private static readonly Dictionary<string, ApiModelGroup> Values =
        Names.ToDictionary(kv => kv.Value, kv => kv.Key, StringComparer.OrdinalIgnoreCase);

    public override ApiModelGroup Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        var s = r.GetString() ?? "";
        if (!Values.TryGetValue(s, out var v)) throw new JsonException($"Unknown group '{s}'");
        return v;
    }
    public override void Write(Utf8JsonWriter w, ApiModelGroup v, JsonSerializerOptions o)
        => w.WriteStringValue(Names[v]);
}

public sealed class ApiToolKindConverter : JsonConverter<ApiToolKind>
{
    private static readonly Dictionary<ApiToolKind, string> Names = new()
    {
        { ApiToolKind.Read, "read" }, { ApiToolKind.Write, "write" }, { ApiToolKind.Exec, "exec" }
    };
    private static readonly Dictionary<string, ApiToolKind> Values =
        Names.ToDictionary(kv => kv.Value, kv => kv.Key, StringComparer.OrdinalIgnoreCase);
    public override ApiToolKind Read(ref Utf8JsonReader r, Type t, JsonSerializerOptions o)
    {
        var s = r.GetString() ?? "";
        if (!Values.TryGetValue(s, out var v)) throw new JsonException($"Unknown toolKind '{s}'");
        return v;
    }
    public override void Write(Utf8JsonWriter w, ApiToolKind v, JsonSerializerOptions o) => w.WriteStringValue(Names[v]);
}
