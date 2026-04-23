using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Api.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests.Api;

public class SseBroadcasterTests
{
    [Fact]
    public async Task Subscribe_ReceivesSubsequentEvents()
    {
        var b = new SseBroadcaster();
        var sub = b.Subscribe("runA", lastEventId: null, bufferBacklog: false);

        b.Publish("runA", new MessageEvent("t1", "1", "arch", "hello"));

        var task = Task.Run(async () =>
        {
            await foreach (var ev in sub.Reader.ReadAllAsync())
                return ev;
            return null;
        });
        var got = await task;
        got.Should().BeOfType<MessageEvent>();
        ((MessageEvent)got!).Text.Should().Be("hello");
        sub.Dispose();
    }

    [Fact]
    public async Task LastEventId_ReplaysMissedEvents()
    {
        var b = new SseBroadcaster();
        b.Publish("runB", new MessageEvent("t1", "1", "a", "m1"));
        b.Publish("runB", new MessageEvent("t2", "2", "a", "m2"));
        b.Publish("runB", new MessageEvent("t3", "3", "a", "m3"));

        var sub = b.Subscribe("runB", lastEventId: "1", bufferBacklog: true);

        var got = new List<string>();
        var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));
        try
        {
            await foreach (var ev in sub.Reader.ReadAllAsync(cts.Token))
                got.Add(((MessageEvent)ev).Text);
        }
        catch (OperationCanceledException) { }

        got.Should().BeEquivalentTo(new[] { "m2", "m3" }, o => o.WithStrictOrdering());
        sub.Dispose();
    }

    [Fact]
    public void Publish_IsolatesRuns()
    {
        var b = new SseBroadcaster();
        var sub = b.Subscribe("runC", null, false);

        b.Publish("OTHER", new MessageEvent("t", "1", "a", "not-for-you"));
        sub.Reader.Count.Should().Be(0);
        sub.Dispose();
    }
}
