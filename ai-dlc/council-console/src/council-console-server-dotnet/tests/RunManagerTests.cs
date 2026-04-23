using System.Text.Json;
using System.Text.Json.Serialization;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class RunManagerTests
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        Converters = { new JsonStringEnumConverter() },
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    [Fact]
    public void CreateRun_SetsFieldsAndDefaultSpeakers()
    {
        var mgr = new RunManager();
        var run = mgr.CreateRun("My topic");

        run.Topic.Should().Be("My topic");
        run.Status.Should().Be(RunStatus.Running);
        run.FinishedAt.Should().BeNull();
        run.GetSpeakers().Should().Equal(
            "Coordinator",
            "Product Analyst",
            "Architect",
            "QA Strategist");
        run.RunId.Should().NotBeNullOrEmpty();
        run.StartedAt.Should().NotBeNullOrEmpty();
    }

    [Fact]
    public void CreateRun_WithSpeakers_UsesProvidedList()
    {
        var mgr = new RunManager();
        var run = mgr.CreateRun("T", ["A", "B"]);

        run.GetSpeakers().Should().Equal("A", "B");
    }

    [Fact]
    public void GetRun_ReturnsRunOrNull()
    {
        var mgr = new RunManager();
        var created = mgr.CreateRun("x");

        mgr.GetRun(created.RunId).Should().BeSameAs(created);
        mgr.GetRun("nonexistent").Should().BeNull();
    }

    [Fact]
    public async Task Subscribe_AppendLine_ReceivesLineMessage()
    {
        var run = new Run(Guid.NewGuid().ToString(), "t");
        var reader = run.Subscribe();

        run.AppendLine("Coordinator", "hello");

        var msg = await reader.ReadAsync();
        msg.Type.Should().Be(RunMessageType.Line);
        msg.Speaker.Should().Be("Coordinator");
        msg.Text.Should().Be("hello");
        msg.Ts.Should().NotBeNullOrEmpty();

        run.Unsubscribe(reader);
    }

    [Fact]
    public async Task Finish_WritesDone_And_IsIdempotent()
    {
        var run = new Run(Guid.NewGuid().ToString(), "t");
        var reader = run.Subscribe();

        run.Finish(RunStatus.Decision);

        var done = await reader.ReadAsync();
        done.Type.Should().Be(RunMessageType.Done);
        done.Status.Should().Be(RunStatus.Decision);
        done.FinishedAt.Should().NotBeNullOrEmpty();
        run.Status.Should().Be(RunStatus.Decision);
        run.FinishedAt.Should().NotBeNull();

        run.Finish(RunStatus.Error);
        run.Status.Should().Be(RunStatus.Decision);

        run.Unsubscribe(reader);
    }

    [Fact]
    public void Eviction_RemovesOldestWhenOver50()
    {
        var mgr = new RunManager();
        Run? first = null;
        for (var i = 0; i < 51; i++)
        {
            var r = mgr.CreateRun($"topic-{i}");
            if (i == 0)
                first = r;
        }

        mgr.GetRun(first!.RunId).Should().BeNull();
        mgr.ListRuns().Should().HaveCount(50);
    }

    [Fact]
    public void ListRuns_IsSortedByStartedAtDescending()
    {
        var mgr = new RunManager();
        var a = mgr.CreateRun("a");
        var b = mgr.CreateRun("b");

        var list = mgr.ListRuns();
        list.Should().HaveCount(2);
        list[0].RunId.Should().Be(b.RunId);
        list[1].RunId.Should().Be(a.RunId);
    }

    [Fact]
    public void RunStatus_SerializesAsLowercaseString()
    {
        var json = JsonSerializer.Serialize(RunStatus.Running, JsonOptions);
        json.Should().Be("\"running\"");
    }

    [Fact]
    public void RunMessage_TypeSerializesAsLowercase()
    {
        var msg = new RunMessage(RunMessageType.Line, Ts: "t", Speaker: "s", Text: "x");
        var json = JsonSerializer.Serialize(msg, JsonOptions);
        json.Should().Contain("\"type\":\"line\"");
    }
}
