using System.Text;

namespace CouncilConsoleServer.Api.Services;

public sealed class AgentBadgeService
{
    private static readonly string[] Palette =
    [
        "#60a5fa", "#f472b6", "#fbbf24", "#34d399",
        "#a78bfa", "#fb7185", "#22d3ee", "#facc15"
    ];

    private static readonly string[] Shapes =
    [
        "hexagon", "square", "triangle", "circle", "diamond", "plus"
    ];

    public (string Color, string Shape) Badge(string agentName)
    {
        var hash = Fnv1a32(agentName.ToLowerInvariant());
        var color = Palette[hash % (uint)Palette.Length];
        var shape = Shapes[(hash / (uint)Palette.Length) % (uint)Shapes.Length];
        return (color, shape);
    }

    private static uint Fnv1a32(string s)
    {
        const uint offset = 2166136261;
        const uint prime  = 16777619;
        uint hash = offset;
        foreach (var b in Encoding.UTF8.GetBytes(s))
        {
            hash ^= b;
            hash *= prime;
        }
        return hash;
    }
}
