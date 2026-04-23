using System.Text.Json;
using System.Text.Json.Serialization;
using CouncilConsoleServer.Api;
using CouncilConsoleServer.Configuration;
using CouncilConsoleServer.Middleware;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Console;

// Parse server options from environment variables
var serverOptions = ServerOptions.FromEnvironment();

// Load .env file from COUNCIL_CONSOLE_ROOT/.env
EnvLoader.LoadEnvFile(serverOptions.CouncilConsoleRoot);

var builder = WebApplication.CreateBuilder(args);

// Configure Kestrel to listen on 0.0.0.0:{PORT}
builder.WebHost.ConfigureKestrel(options =>
{
    options.Listen(System.Net.IPAddress.Any, serverOptions.Port);
});

// Configure structured logging: JSON in production, console in development
var isDevelopment = builder.Environment.IsDevelopment();
builder.Logging.ClearProviders();
if (isDevelopment)
{
    builder.Logging.AddConsole(options =>
    {
        options.FormatterName = ConsoleFormatterNames.Simple;
    });
}
else
{
    builder.Logging.AddConsole(options =>
    {
        options.FormatterName = ConsoleFormatterNames.Json;
    });
}

// Configure JSON serialization: camelCase property names
builder.Services.ConfigureHttpJsonOptions(options =>
{
    options.SerializerOptions.PropertyNamingPolicy = JsonNamingPolicy.CamelCase;
    // Typed Api/Dto/*Converter JsonConverter<T> subclasses must be registered BEFORE
    // the default JsonStringEnumConverter. System.Text.Json walks the converter list
    // in registration order and returns the first one whose CanConvert() is true;
    // JsonStringEnumConverter is a factory that CanConvert any enum, so if registered
    // first it would shadow the typed converters for enums with non-camelCase names
    // (e.g. ApiClaudeModel serialised as "sonnet-4.5").
    options.SerializerOptions.Converters.Add(new CouncilConsoleServer.Api.Dto.ApiClaudeModelConverter());
    options.SerializerOptions.Converters.Add(new CouncilConsoleServer.Api.Dto.ApiOutcomeConverter());
    options.SerializerOptions.Converters.Add(new CouncilConsoleServer.Api.Dto.ApiRoundStateConverter());
    options.SerializerOptions.Converters.Add(new CouncilConsoleServer.Api.Dto.ApiModelGroupConverter());
    options.SerializerOptions.Converters.Add(new CouncilConsoleServer.Api.Dto.ApiToolKindConverter());
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
});

// Configure CORS: AllowAnyOrigin, AllowAnyMethod, AllowAnyHeader
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

// Register services
builder.Services.AddSingleton(serverOptions);
builder.Services.AddSingleton<RunManager>();
builder.Services.AddSingleton<SessionManager>();

builder.Services.AddSingleton<CouncilConsoleServer.Api.Services.AgentBadgeService>();
builder.Services.AddSingleton(sp =>
    new CouncilConsoleServer.Api.Services.ModelCatalogService(
        serverOptions.CouncilConsoleRoot,
        configPathRel => sp.GetRequiredService<CouncilConsoleServer.Services.SessionManager>()
            .ListSessions()
            .Count(s => s.SessionId.Contains(configPathRel, StringComparison.OrdinalIgnoreCase))));
builder.Services.AddSingleton(sp =>
    new CouncilConsoleServer.Api.Services.AgentCatalogService(
        serverOptions.CouncilConsoleRoot,
        sp.GetRequiredService<CouncilConsoleServer.Api.Services.ModelCatalogService>(),
        sp.GetRequiredService<CouncilConsoleServer.Api.Services.AgentBadgeService>(),
        agentStats: (_, _) => new CouncilConsoleServer.Api.Dto.ApiAgentStats(0, 0, 0)));
builder.Services.AddSingleton<CouncilConsoleServer.Api.Services.RunQueryService>();
builder.Services.AddSingleton<CouncilConsoleServer.Api.Services.SseBroadcaster>();
builder.Services.AddSingleton<CouncilConsoleServer.Api.Services.RunEventBridge>();

var app = builder.Build();

// Use CORS
app.UseCors();

// Use WebSockets
app.UseWebSockets();

// Use WebSocket middleware (must be before MapGet/MapPost)
app.UseMiddleware<WebSocketMiddleware>();

// Use static files (serves wwwroot/index.html, wwwroot/assets/*, etc.)
app.UseStaticFiles();

// Health endpoint
app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// POST /council/start
app.MapPost("/council/start", async (HttpContext context, RunManager runManager) =>
{
    var requestBody = await context.Request.ReadFromJsonAsync<StartCouncilRequest>();
    var topic = requestBody?.Topic?.Trim();
    
    if (string.IsNullOrWhiteSpace(topic))
    {
        return Results.BadRequest(new { error = "topic is required and non-empty" });
    }

    var configPath = requestBody?.ConfigPath?.Trim() ?? "./council.config.json";
    // Resolve config path relative to COUNCIL_CONSOLE_ROOT (like TypeScript server does with PROJECT_ROOT)
    var resolvedConfigPath = Path.IsPathRooted(configPath) 
        ? configPath 
        : Path.Combine(serverOptions.CouncilConsoleRoot, configPath);
    resolvedConfigPath = Path.GetFullPath(resolvedConfigPath);
    var basePath = Path.GetDirectoryName(resolvedConfigPath) ?? serverOptions.CouncilConsoleRoot;

    CouncilConfig councilConfig;
    try
    {
        councilConfig = await ConfigLoader.LoadConfigAsync(resolvedConfigPath);
    }
    catch (ConfigException ex)
    {
        return Results.BadRequest(new { error = $"Config: {ex.Message}" });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = $"Config: {ex.Message}" });
    }

    var modelOverride = requestBody?.Model?.Trim();
    if (!string.IsNullOrEmpty(modelOverride))
    {
        var allowedModels = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "opus", "sonnet", "haiku" };
        if (!allowedModels.Contains(modelOverride))
        {
            return Results.BadRequest(new { error = "model must be one of: opus, sonnet, haiku" });
        }

        // Mappa nomi corti a ID completi del modello per il CLI Claude
        var modelId = modelOverride.ToLowerInvariant() switch
        {
            "opus" => "claude-opus-4-6",
            "sonnet" => "claude-sonnet-4-6",
            "haiku" => "claude-haiku-4-5-20251001",
            _ => modelOverride.ToLowerInvariant()
        };
        councilConfig = councilConfig with { Model = modelId };
    }
    else
    {
        // Mappa anche il modello dal config se è un nome corto
        var modelFromConfig = councilConfig.Model.ToLowerInvariant();
        var mappedModel = modelFromConfig switch
        {
            "opus" => "claude-opus-4-6",
            "sonnet" => "claude-sonnet-4-6",
            "haiku" => "claude-haiku-4-5-20251001",
            _ => councilConfig.Model
        };
        if (mappedModel != councilConfig.Model)
        {
            councilConfig = councilConfig with { Model = mappedModel };
        }
    }

    var speakers = new[] { "Coordinator" }
        .Concat(councilConfig.Agents.Teammates.Select(t => t.Name))
        .ToArray();
    
    var run = runManager.CreateRun(topic, speakers);

    // Fire-and-forget: start council run asynchronously
    _ = Task.Run(async () =>
    {
        try
        {
            await CouncilRun.StartCouncilRunAsync(run, topic, councilConfig, basePath, serverOptions.ConsoleServerUrl);
        }
        catch (Exception err)
        {
            if (run.Status == RunStatus.Running)
            {
                run.AppendLine("Coordinator", $"[error] {err.Message}");
                run.Finish(RunStatus.Error);
            }
        }
    });

    return Results.Created($"/council/run/{run.RunId}", new
    {
        runId = run.RunId,
        streamUrl = $"/council/stream/{run.RunId}",
        speakers
    });
});

// GET /council/runs
app.MapGet("/council/runs", (RunManager runManager) =>
{
    return Results.Ok(runManager.ListRuns());
});

// GET /sessions
app.MapGet("/sessions", (SessionManager sessionManager) =>
{
    return Results.Ok(sessionManager.ListSessions());
});

// GET /sessions/{id}
app.MapGet("/sessions/{id}", (string id, SessionManager sessionManager) =>
{
    var session = sessionManager.GetSessionFull(id);
    if (session is null)
        return Results.NotFound(new { error = "Session not found" });
    return Results.Ok(session);
});

// POST /sessions/{id}/stop
app.MapPost("/sessions/{id}/stop", (string id, RunManager runManager) =>
{
    var run = runManager.GetRun(id);
    if (run is null)
        return Results.NotFound(new { error = "Session not found" });
    if (run.Status != RunStatus.Running)
        return Results.Conflict(new { error = "Session is not running" });
    var killed = run.KillProcess();
    if (!killed)
        return Results.Conflict(new { error = "Session is not running" });
    return Results.Ok(new { status = "stopped", sessionId = id });
});

// POST /council/run/{runId}/agent-log
app.MapPost("/council/run/{runId}/agent-log", async (string runId, HttpContext context, RunManager runManager) =>
{
    var run = runManager.GetRun(runId);
    if (run == null)
    {
        return Results.NotFound(new { error = "run not found" });
    }

    if (run.Status != RunStatus.Running)
    {
        return Results.Conflict(new { error = "run is not running" });
    }

    var requestBody = await context.Request.ReadFromJsonAsync<AgentLogRequest>();
    var agent = requestBody?.Agent?.Trim();
    var text = requestBody?.Text;

    if (string.IsNullOrWhiteSpace(agent) || text == null)
    {
        return Results.BadRequest(new { error = "agent and text are required" });
    }

    var textStr = text ?? string.Empty;
    var allowed = run.GetSpeakers();
    if (!allowed.Contains(agent))
    {
        return Results.BadRequest(new { error = "agent not in whitelist" });
    }

    run.AppendLine(agent, textStr, requestBody?.Intermediate);
    return Results.Json(new { status = "accepted" }, statusCode: 202);
});

// GET /council/run/{runId}/result
app.MapGet("/council/run/{runId}/result", (string runId, RunManager runManager) =>
{
    var run = runManager.GetRun(runId);
    if (run == null)
    {
        return Results.NotFound(new { error = "run not found" });
    }

    if (run.TopicSlug == null || run.LogDirPath == null)
    {
        return Results.NotFound(new { error = "run has no council log info" });
    }

    if (run.Status == RunStatus.Running)
    {
        return Results.Conflict(new { error = "run still running" });
    }

    var dir = Path.Combine(run.LogDirPath, run.TopicSlug);
    if (!Directory.Exists(dir))
    {
        return Results.NotFound(new { error = "council log directory not found" });
    }

    var files = Directory.GetFiles(dir).Select(Path.GetFileName).ToHashSet();
    var mainNames = new[] { "decision.md", "rejection.md", "escalation.md", "recommendation.md", "findings.md" };
    
    (string Name, string Content)? mainFile = null;
    foreach (var name in mainNames)
    {
        if (files.Contains(name))
        {
            var filePath = Path.Combine(dir, name);
            mainFile = (name, File.ReadAllText(filePath));
            break;
        }
    }

    if (mainFile == null)
    {
        return Results.NotFound(new { error = "no main result file found" });
    }

    var roundFiles = files
        .Where(f => System.Text.RegularExpressions.Regex.IsMatch(f ?? "", @"^round-\d+\.md$"))
        .OrderBy(f =>
        {
            var match = System.Text.RegularExpressions.Regex.Match(f ?? "", @"^round-(\d+)\.md$");
            return match.Success ? int.Parse(match.Groups[1].Value) : int.MaxValue;
        })
        .Select(name => new
        {
            name,
            content = File.ReadAllText(Path.Combine(dir, name!))
        })
        .ToArray();

    var outcome = mainFile.Value.Name.Replace(".md", "");
    return Results.Ok(new
    {
        outcome,
        mainFile = new { name = mainFile.Value.Name, content = mainFile.Value.Content },
        rounds = roundFiles
    });
});

// GET /council/logs/{logDirPath}
app.MapGet("/council/logs/{*logDirPath}", (string logDirPath) =>
{
    // Resolve log directory path relative to COUNCIL_CONSOLE_ROOT
    var resolvedPath = Path.IsPathRooted(logDirPath)
        ? logDirPath
        : Path.Combine(serverOptions.CouncilConsoleRoot, logDirPath);
    resolvedPath = Path.GetFullPath(resolvedPath);

    if (!Directory.Exists(resolvedPath))
    {
        return Results.NotFound(new { error = "log directory not found" });
    }

    var logFiles = Directory.GetFiles(resolvedPath, "*.log")
        .Select(Path.GetFileName)
        .Where(f => f != null)
        .ToList();

    var messages = new List<object>();

    foreach (var logFile in logFiles)
    {
        var filePath = Path.Combine(resolvedPath, logFile!);
        var content = File.ReadAllText(filePath);
        var agentName = Program.AgentNameFromFileName(logFile!);
        
        var parsedMessages = Program.ParseLogContent(content, agentName);
        messages.AddRange(parsedMessages);
    }

    // Sort by timestamp
    messages = messages.OrderBy(m => ((dynamic)m).timestamp).ToList();

    return Results.Ok(new { messages });
});

// Map /api/* endpoints (must be before SPA fallback)
app.MapApiEndpoints();

// SPA fallback: unknown routes → index.html (must be last route)
app.MapFallbackToFile("index.html");

// Register graceful shutdown hook
var lifetime = app.Services.GetRequiredService<IHostApplicationLifetime>();
lifetime.ApplicationStopping.Register(async () =>
{
    var logger = app.Services.GetRequiredService<ILogger<Program>>();
    logger.LogInformation("Graceful shutdown initiated, killing active shim processes...");
    
    var cts = new CancellationTokenSource(TimeSpan.FromSeconds(5));
    try
    {
        await CouncilRun.KillAllAsync(cts.Token);
        logger.LogInformation("All shim processes terminated");
    }
    catch (OperationCanceledException)
    {
        logger.LogWarning("Shutdown timeout reached, forcing process termination");
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Error during graceful shutdown");
    }
});

app.Run();

// Request/Response DTOs
internal record StartCouncilRequest(
    [property: JsonPropertyName("topic")] string? Topic,
    [property: JsonPropertyName("configPath")] string? ConfigPath,
    [property: JsonPropertyName("model")] string? Model);
internal record AgentLogRequest([property: JsonPropertyName("agent")] string? Agent, [property: JsonPropertyName("text")] string? Text, [property: JsonPropertyName("intermediate")] bool? Intermediate);

public partial class Program 
{
    // Helper functions for log parsing
    public static string AgentNameFromFileName(string fileName)
    {
        var baseName = Path.GetFileNameWithoutExtension(fileName).ToLowerInvariant();
        return baseName switch
        {
            "coordinator" => "Coordinator",
            "produce" => "Product Analyst",
            "product" => "Product Analyst", // log file name (e.g. product.log) vs legacy "produce"
            "architect" => "Architect",
            "qa" => "QA Strategist",
            _ => baseName
        };
    }

    public static List<object> ParseLogContent(string content, string fallbackAgent)
    {
        var lines = content.Split('\n');
        var messages = new List<object>();
        var timestampRegex = new System.Text.RegularExpressions.Regex(@"^(\d{2}:\d{2}:\d{2})");
        var agentPatterns = new[]
        {
            (new System.Text.RegularExpressions.Regex(@"- \*\*Product Analyst\*\*\s*—"), "Product Analyst"),
            (new System.Text.RegularExpressions.Regex(@"- \*\*Architect\*\*\s*—"), "Architect"),
            (new System.Text.RegularExpressions.Regex(@"- \*\*QA Strategist\*\*\s*—"), "QA Strategist"),
            (new System.Text.RegularExpressions.Regex(@"\[council\]"), "Coordinator"),
        };
        var prefixRegex = new System.Text.RegularExpressions.Regex(@"^(?:\[step\])?(?:\[council\]\s?|\[tool_call\]\s?|\[step\]\s?|\[result\]\s?)");

        string? curTimestamp = null;
        var curBodyLines = new List<string>();
        var curRawLines = new List<string>();

        void Flush()
        {
            if (curTimestamp == null || curBodyLines.Count == 0) return;

            var raw = string.Join("\n", curRawLines);
            var firstLine = curBodyLines[0];
            var lineType = Program.DetectLineType(firstLine);
            var cleanedFirst = prefixRegex.Replace(firstLine, "").TrimStart();
            var bodyParts = curBodyLines.Count > 1
                ? new[] { cleanedFirst }.Concat(curBodyLines.Skip(1)).ToList()
                : new List<string> { cleanedFirst };
            var messageContent = string.Join("\n", bodyParts);

            if (string.IsNullOrWhiteSpace(messageContent)) return;

            var agent = Program.IdentifyAgent(raw, fallbackAgent, agentPatterns);

            messages.Add(new
            {
                timestamp = curTimestamp,
                agent = agent,
                content = messageContent,
                lineType = lineType
            });
        }

        foreach (var line in lines)
        {
            var tsMatch = timestampRegex.Match(line);
            if (tsMatch.Success)
            {
                Flush();
                curTimestamp = tsMatch.Groups[1].Value;
                var remaining = line.Substring(tsMatch.Length).TrimStart('-', ' ');
                curBodyLines = new List<string> { remaining };
                curRawLines = new List<string> { line };
            }
            else if (!string.IsNullOrWhiteSpace(line))
            {
                curBodyLines.Add(line);
                curRawLines.Add(line);
            }
            else if (curBodyLines.Count > 0)
            {
                curBodyLines.Add("");
                curRawLines.Add("");
            }
        }
        Flush();

        return messages;
    }

    public static string IdentifyAgent(string line, string fallbackAgent, (System.Text.RegularExpressions.Regex pattern, string agent)[] patterns)
    {
        foreach (var (pattern, agent) in patterns)
        {
            if (pattern.IsMatch(line)) return agent;
        }
        return fallbackAgent;
    }

    public static string DetectLineType(string firstLine)
    {
        if (firstLine.StartsWith("[tool_call]")) return "tool_call";
        if (firstLine.StartsWith("[result]")) return "result";
        if (firstLine.StartsWith("[step][council]")) return "council";
        if (firstLine.StartsWith("[step]")) return "step";
        if (firstLine.StartsWith("[council]")) return "council";
        return "message";
    }
}

