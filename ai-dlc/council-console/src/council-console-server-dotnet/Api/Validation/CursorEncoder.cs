using System.Text;

namespace CouncilConsoleServer.Api.Validation;

public static class CursorEncoder
{
    public static string? Encode(string? startedAt, string? runId)
    {
        if (string.IsNullOrEmpty(startedAt) || string.IsNullOrEmpty(runId)) return null;
        var payload = $"{startedAt}|{runId}";
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload));
    }

    public static (string StartedAt, string RunId) Decode(string cursor)
    {
        if (!TryDecode(cursor, out var parts))
            throw new FormatException("Invalid cursor");
        return parts;
    }

    public static bool TryDecode(string cursor, out (string StartedAt, string RunId) parts)
    {
        parts = default;
        try
        {
            var bytes = Convert.FromBase64String(cursor);
            var text = Encoding.UTF8.GetString(bytes);
            var idx = text.IndexOf('|');
            if (idx <= 0 || idx == text.Length - 1) return false;
            parts = (text[..idx], text[(idx + 1)..]);
            return true;
        }
        catch
        {
            return false;
        }
    }
}
