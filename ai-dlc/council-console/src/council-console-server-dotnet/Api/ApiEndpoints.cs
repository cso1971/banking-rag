using System.Text;
using System.Text.Json;
using CouncilConsoleServer.Api.Dto;
using CouncilConsoleServer.Api.Mapping;
using CouncilConsoleServer.Api.Services;
using CouncilConsoleServer.Configuration;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;

namespace CouncilConsoleServer.Api;

public static class ApiEndpoints
{
    public static IEndpointRouteBuilder MapApiEndpoints(this IEndpointRouteBuilder app)
    {
        // Phase 1 — Runs
        app.MapGet("/api/runs", (RunQueryService q, string? outcome, string? modelId, string? qText,
                                 int? limit, string? cursor) =>
        {
            var filter = new RunQueryService.ListFilter(outcome, modelId, qText);
            var page = q.List(filter, limit ?? 50, cursor);
            return Results.Ok(page);
        });

        app.MapGet("/api/runs/active", (RunQueryService q) => Results.Ok(q.ListActive()));

        app.MapGet("/api/runs/{id}", (string id, RunQueryService q) =>
        {
            var run = q.Get(id);
            return run is null
                ? Results.NotFound(new ApiError(ApiErrorCodes.NotFound, $"run '{id}' not found"))
                : Results.Ok(run);
        });

        app.MapPost("/api/runs", async (HttpContext ctx, RunQueryService q, RunManager runs,
                                        ModelCatalogService models, ServerOptions so,
                                        RunEventBridge bridge) =>
        {
            var req = await JsonSerializer.DeserializeAsync<ApiStartRunRequest>(
                ctx.Request.Body, ctx.RequestServices
                    .GetRequiredService<Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>()
                    .Value.SerializerOptions);
            if (req is null || string.IsNullOrWhiteSpace(req.Topic))
                return Results.BadRequest(new ApiError(ApiErrorCodes.Validation, "topic is required", "topic"));
            if (req.Topic.Length > 4000)
                return Results.BadRequest(new ApiError(ApiErrorCodes.Validation, "topic too long", "topic"));
            if (req.MaxRounds < 1 || req.MaxRounds > 8)
                return Results.BadRequest(new ApiError(ApiErrorCodes.Validation, "maxRounds out of range", "maxRounds"));

            var model = models.GetById(req.ModelId);
            if (model is null)
                return Results.BadRequest(new ApiError(ApiErrorCodes.Validation, "unknown modelId", "modelId"));

            var configPath = Path.Combine(so.CouncilConsoleRoot, model.ConfigPath);
            CouncilConfig cfg;
            try { cfg = await ConfigLoader.LoadConfigAsync(configPath); }
            catch (Exception ex) { return Results.BadRequest(new ApiError(ApiErrorCodes.Validation, ex.Message)); }

            var internalModel = req.ClaudeModel switch
            {
                ApiClaudeModel.SonnetFour5 => "sonnet",
                ApiClaudeModel.OpusFour1   => "opus",
                ApiClaudeModel.HaikuFour5  => "haiku",
                _ => "sonnet"
            };
            cfg = cfg with { Model = internalModel, MaxRounds = req.MaxRounds };

            var speakers = new[] { "Coordinator" }
                .Concat(cfg.Agents.Teammates.Select(t => t.Name))
                .ToArray();
            var run = runs.CreateRun(req.Topic, speakers);
            bridge.Attach(run.RunId);

            var basePath = Path.GetDirectoryName(configPath) ?? so.CouncilConsoleRoot;

            _ = Task.Run(async () =>
            {
                try { await CouncilRun.StartCouncilRunAsync(run, req.Topic, cfg, basePath, so.ConsoleServerUrl); }
                catch (Exception ex)
                {
                    if (run.Status == RunStatus.Running)
                    {
                        run.AppendLine("Coordinator", $"[error] {ex.Message}");
                        run.Finish(RunStatus.Error);
                    }
                }
            });

            var detail = q.Get(run.RunId)!;
            return Results.Created($"/api/runs/{run.RunId}", detail);
        });

        app.MapPost("/api/runs/{id}/cancel", (string id, RunQueryService q) =>
        {
            var existing = q.Get(id);
            if (existing is null)
                return Results.NotFound(new ApiError(ApiErrorCodes.NotFound, $"run '{id}' not found"));
            if (existing.Outcome != ApiOutcome.Running)
                return Results.Conflict(new ApiError(ApiErrorCodes.Conflict, "run already ended"));
            var ok = q.Cancel(id);
            if (!ok) return Results.Conflict(new ApiError(ApiErrorCodes.Conflict, "cannot cancel"));
            var detail = q.Get(id)!;
            return Results.Ok(detail);
        });

        app.MapGet("/api/runs/{id}/events", async (HttpContext ctx, string id,
                                                   SseBroadcaster sse, RunQueryService q,
                                                   RunEventBridge bridge) =>
        {
            if (q.Get(id) is null)
            {
                await Results.NotFound(new ApiError(ApiErrorCodes.NotFound, $"run '{id}' not found"))
                             .ExecuteAsync(ctx);
                return;
            }

            bridge.Attach(id);

            ctx.Response.Headers["Content-Type"]     = "text/event-stream";
            ctx.Response.Headers["Cache-Control"]    = "no-cache";
            ctx.Response.Headers["Connection"]       = "keep-alive";
            ctx.Response.Headers["X-Accel-Buffering"] = "no";

            var lastEventId = ctx.Request.Headers["Last-Event-ID"].ToString();
            var sub = sse.Subscribe(id, string.IsNullOrEmpty(lastEventId) ? null : lastEventId,
                                    bufferBacklog: !string.IsNullOrEmpty(lastEventId));

            var heartbeat = Task.Run(async () =>
            {
                while (!ctx.RequestAborted.IsCancellationRequested)
                {
                    await Task.Delay(TimeSpan.FromSeconds(15), ctx.RequestAborted);
                    sse.Publish(id, new HeartbeatEvent(DateTimeOffset.UtcNow.ToString("O"),
                        NextHeartbeatId()));
                }
            });

            var opts = ctx.RequestServices
                .GetRequiredService<Microsoft.Extensions.Options.IOptions<Microsoft.AspNetCore.Http.Json.JsonOptions>>()
                .Value.SerializerOptions;

            try
            {
                await foreach (var ev in sub.Reader.ReadAllAsync(ctx.RequestAborted))
                {
                    var kind = ev switch
                    {
                        StatusEvent _    => "status",
                        ThoughtEvent _   => "thought",
                        MessageEvent _   => "message",
                        ToolEvent _      => "tool",
                        RoundEvent _     => "round",
                        SpeakerEvent _   => "speaker",
                        OutcomeEvent _   => "outcome",
                        HeartbeatEvent _ => "heartbeat",
                        DoneEvent _      => "done",
                        _ => "message"
                    };
                    // Serialize via the ApiLiveEvent base type so [JsonPolymorphic]
                    // injects the "kind" discriminator field — required by the scaffold's
                    // zod discriminatedUnion("kind", ...). Using ev.GetType() serialises
                    // the concrete type and skips the discriminator.
                    var json = JsonSerializer.Serialize<ApiLiveEvent>(ev, opts);
                    var frame = $"id: {ev.Id}\nevent: {kind}\ndata: {json}\n\n";
                    await ctx.Response.WriteAsync(frame, Encoding.UTF8, ctx.RequestAborted);
                    await ctx.Response.Body.FlushAsync(ctx.RequestAborted);
                    if (ev is DoneEvent) break;
                }
            }
            catch (OperationCanceledException) { /* client closed */ }
            finally
            {
                sub.Dispose();
            }
        });

        // Phase 2 — Catalogue
        app.MapGet("/api/models", (ModelCatalogService m) => Results.Ok(m.List()));
        app.MapGet("/api/models/{id}", (string id, ModelCatalogService m) =>
            m.GetById(id) is { } model
                ? Results.Ok(model)
                : Results.NotFound(new ApiError(ApiErrorCodes.NotFound, $"model '{id}' not found")));

        app.MapGet("/api/agents", (AgentCatalogService a) => Results.Ok(a.List()));
        app.MapGet("/api/agents/{id}", (string id, AgentCatalogService a) =>
            a.GetById(id) is { } agent
                ? Results.Ok(agent)
                : Results.NotFound(new ApiError(ApiErrorCodes.NotFound, $"agent '{id}' not found")));

        return app;
    }

    private static long _hbId;
    private static string NextHeartbeatId() => Interlocked.Increment(ref _hbId).ToString();
}
