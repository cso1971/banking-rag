using CouncilConsoleServer.Api.Validation;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests.Api;

public class CursorEncoderTests
{
    [Fact]
    public void RoundTrip_PreservesStartedAtAndRunId()
    {
        var startedAt = "2026-04-20T14:03:12.0000000Z";
        var runId = "run_abc123";

        var cursor = CursorEncoder.Encode(startedAt, runId);
        var decoded = CursorEncoder.Decode(cursor);

        decoded.StartedAt.Should().Be(startedAt);
        decoded.RunId.Should().Be(runId);
    }

    [Fact]
    public void Decode_ReturnsNull_ForInvalidBase64()
    {
        CursorEncoder.TryDecode("not-base64!!", out var _).Should().BeFalse();
    }

    [Fact]
    public void Decode_ReturnsNull_ForMissingPipe()
    {
        var bad = Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes("no-pipe-here"));
        CursorEncoder.TryDecode(bad, out var _).Should().BeFalse();
    }

    [Fact]
    public void Encode_Null_ReturnsNull() =>
        CursorEncoder.Encode(null, null).Should().BeNull();
}
