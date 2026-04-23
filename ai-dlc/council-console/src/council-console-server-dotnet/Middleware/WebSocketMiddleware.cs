using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using System.Threading.Channels;
using CouncilConsoleServer.Models;
using CouncilConsoleServer.Services;

namespace CouncilConsoleServer.Middleware;

public class WebSocketMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private static readonly Regex StreamPathRegex = new(@"^/council/stream/([^/]+)$", RegexOptions.Compiled);
    private static readonly Regex SessionStreamPathRegex = new(@"^/sessions/([^/]+)/stream$", RegexOptions.Compiled);

    private readonly RequestDelegate _next;
    private readonly ILogger<WebSocketMiddleware> _logger;
    private readonly SessionManager _sessionManager;

    public WebSocketMiddleware(RequestDelegate next, ILogger<WebSocketMiddleware> logger, SessionManager sessionManager)
    {
        _next = next;
        _logger = logger;
        _sessionManager = sessionManager;
    }

    public async Task InvokeAsync(HttpContext context, RunManager runManager)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        
        // Check for session stream first
        var sessionMatch = SessionStreamPathRegex.Match(path);
        if (sessionMatch.Success)
        {
            if (!context.WebSockets.IsWebSocketRequest)
            {
                context.Response.StatusCode = 400;
                await context.Response.WriteAsync("WebSocket request required");
                return;
            }

            var sessionId = sessionMatch.Groups[1].Value;
            var ws = await context.WebSockets.AcceptWebSocketAsync();
            await HandleSessionStreamAsync(ws, sessionId, runManager, context.RequestAborted);
            return;
        }

        // Check for council stream
        var match = StreamPathRegex.Match(path);

        if (!match.Success)
        {
            await _next(context);
            return;
        }

        if (!context.WebSockets.IsWebSocketRequest)
        {
            context.Response.StatusCode = 400;
            await context.Response.WriteAsync("WebSocket request required");
            return;
        }

        var runId = match.Groups[1].Value;
        var run = runManager.GetRun(runId);

        if (run == null)
        {
            var errorMessage = new { type = "error", message = "run not found" };
            var errorJson = JsonSerializer.Serialize(errorMessage, JsonOptions);
            
            var ws = await context.WebSockets.AcceptWebSocketAsync();
            try
            {
                await SendTextAsync(ws, errorJson);
                await ws.CloseAsync(WebSocketCloseStatus.NormalClosure, "run not found", CancellationToken.None);
            }
            catch (WebSocketException)
            {
                _logger.LogDebug("Client disconnected before close handshake for unknown run {RunId}", runId);
            }
            return;
        }

        var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        var reader = run.Subscribe();

        try
        {
            // Catch-up: send all existing lines
            foreach (var line in run.Lines)
            {
                var lineMessage = new RunMessage(
                    RunMessageType.Line,
                    Ts: line.Ts,
                    Speaker: line.Speaker,
                    Text: line.Text,
                    Intermediate: line.Intermediate
                );
                await SendJsonAsync(webSocket, lineMessage);
            }

            // If run already finished, send done and close
            if (run.Status != RunStatus.Running)
            {
                var doneMessage = new RunMessage(
                    RunMessageType.Done,
                    Status: run.Status,
                    FinishedAt: run.FinishedAt
                );
                await SendJsonAsync(webSocket, doneMessage);
                return;
            }

            // Live streaming: read from channel until done
            while (await reader.WaitToReadAsync(context.RequestAborted))
            {
                while (reader.TryRead(out var msg))
                {
                    await SendJsonAsync(webSocket, msg);
                    
                    if (msg.Type == RunMessageType.Done)
                    {
                        return;
                    }
                }
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected or request aborted
            _logger.LogDebug("WebSocket connection closed for run {RunId}", runId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in WebSocket stream for run {RunId}", runId);
        }
        finally
        {
            run.Unsubscribe(reader);
            
            if (webSocket.State == WebSocketState.Open)
            {
                await webSocket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "Stream complete",
                    CancellationToken.None);
            }
        }
    }

    private static async Task SendJsonAsync(WebSocket webSocket, object message)
    {
        var json = JsonSerializer.Serialize(message, JsonOptions);
        await SendTextAsync(webSocket, json);
    }

    private static async Task SendTextAsync(WebSocket webSocket, string text)
    {
        var bytes = Encoding.UTF8.GetBytes(text);
        await webSocket.SendAsync(
            new ArraySegment<byte>(bytes),
            WebSocketMessageType.Text,
            endOfMessage: true,
            cancellationToken: CancellationToken.None);
    }

    private async Task HandleSessionStreamAsync(WebSocket webSocket, string sessionId, RunManager runManager, CancellationToken cancellationToken)
    {
        ChannelReader<RunMessage>? reader = null;

        try
        {
            // Check if session is active (in-memory)
            var run = runManager.GetRun(sessionId);
            if (run is not null)
            {
                // Subscribe BEFORE sending catch-up to avoid missing messages
                reader = run.Subscribe();

                // Catch-up: send all existing lines
                foreach (var line in run.Lines)
                {
                    var formattedText = string.IsNullOrEmpty(line.Speaker) 
                        ? line.Text 
                        : $"[{line.Speaker}] {line.Text}";
                    
                    var lineMessage = new SessionLineMessage("line", line.Ts, formattedText);
                    await SendJsonAsync(webSocket, lineMessage);
                }

                // Race check: if run finished during catch-up, send done and close
                if (run.Status != RunStatus.Running)
                {
                    var doneMessage = new SessionDoneMessage("done", run.Status, run.FinishedAt);
                    await SendJsonAsync(webSocket, doneMessage);
                    return;
                }

                // Live streaming: read from channel until done
                while (await reader.WaitToReadAsync(cancellationToken))
                {
                    while (reader.TryRead(out var msg))
                    {
                        if (msg.Type == RunMessageType.Done)
                        {
                            var doneMessage = new SessionDoneMessage("done", msg.Status ?? RunStatus.Completed, msg.FinishedAt);
                            await SendJsonAsync(webSocket, doneMessage);
                            return;
                        }
                        else if (msg.Type == RunMessageType.Line)
                        {
                            var formattedText = string.IsNullOrEmpty(msg.Speaker) 
                                ? msg.Text ?? string.Empty 
                                : $"[{msg.Speaker}] {msg.Text ?? string.Empty}";
                            
                            var lineMessage = new SessionLineMessage("line", msg.Ts ?? string.Empty, formattedText);
                            await SendJsonAsync(webSocket, lineMessage);
                        }
                    }
                }
            }
            else
            {
                // Not in memory, check disk
                var sessionFull = _sessionManager.GetSessionFull(sessionId);
                if (sessionFull is null)
                {
                    var errorMessage = new SessionErrorMessage("error", "Session not found");
                    await SendJsonAsync(webSocket, errorMessage);
                    return;
                }

                // Replay disk session: send all lines, then done
                foreach (var line in sessionFull.Lines)
                {
                    var formattedText = string.IsNullOrEmpty(line.Speaker) 
                        ? line.Text 
                        : $"[{line.Speaker}] {line.Text}";
                    
                    var lineMessage = new SessionLineMessage("line", line.Ts, formattedText);
                    await SendJsonAsync(webSocket, lineMessage);
                }

                var doneMessage = new SessionDoneMessage("done", sessionFull.Status, sessionFull.FinishedAt);
                await SendJsonAsync(webSocket, doneMessage);
            }
        }
        catch (OperationCanceledException)
        {
            // Client disconnected or request aborted
            _logger.LogDebug("WebSocket connection closed for session {SessionId}", sessionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error in WebSocket stream for session {SessionId}", sessionId);
        }
        finally
        {
            // Unsubscribe if we subscribed
            if (reader is not null)
            {
                var run = runManager.GetRun(sessionId);
                run?.Unsubscribe(reader);
            }

            if (webSocket.State == WebSocketState.Open)
            {
                await webSocket.CloseAsync(
                    WebSocketCloseStatus.NormalClosure,
                    "Stream complete",
                    CancellationToken.None);
            }
        }
    }
}
