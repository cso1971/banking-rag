using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using CouncilConsoleServer.Models;

namespace CouncilConsoleServer.Services;

public static class CouncilRun
{
    private static readonly ConcurrentDictionary<int, Process> ActiveProcesses = new();

    /// <summary>
    /// Kills all active shim processes. Used during graceful shutdown.
    /// </summary>
    public static async Task KillAllAsync(CancellationToken cancellationToken = default)
    {
        var processes = ActiveProcesses.Values.ToList();
        ActiveProcesses.Clear();

        var killTasks = processes.Select(async p =>
        {
            try
            {
                if (!p.HasExited)
                {
                    p.Kill();
                    await p.WaitForExitAsync(cancellationToken);
                }
            }
            catch
            {
                // Ignore errors when killing processes
            }
            finally
            {
                p.Dispose();
            }
        });

        await Task.WhenAll(killTasks);
    }

    private record ShimInput(
        [property: JsonPropertyName("prompt")] string Prompt,
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("cwd")] string Cwd,
        [property: JsonPropertyName("additionalDirs")]
        [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        List<string>? AdditionalDirs,
        [property: JsonPropertyName("teammateNames")] string[] TeammateNames);

    private record ShimEvent(
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("speaker")] string? Speaker,
        [property: JsonPropertyName("text")] string? Text,
        [property: JsonPropertyName("exitCode")] int? ExitCode,
        [property: JsonPropertyName("stderr")] string? Stderr,
        [property: JsonPropertyName("message")] string? Message);

    private record ProcessResult(int ExitCode, string? Stderr);

    public static async Task StartCouncilRunAsync(
        Run run,
        string topic,
        CouncilConfig councilConfig,
        string basePath,
        string? consoleServerUrl = null)
    {
        var topicPreview = topic.Length > 80 ? topic[..80] + "…" : topic;
        run.AppendLine("Coordinator", $"[council] Composing prompt (topic: {topicPreview})");

        string prompt;
        string topicSlug;
        string logDirPath;
        try
        {
            var composed = await PromptComposer.ComposePromptAsync(new ComposeOptions(
                Config: councilConfig,
                Topic: topic,
                BasePath: basePath,
                RunId: run.RunId,
                ConsoleServerUrl: consoleServerUrl));
            prompt = composed.Prompt;
            topicSlug = composed.TopicSlug;
            logDirPath = Path.Combine(basePath, councilConfig.LogDir);
            run.SetCouncilLogInfo(topicSlug, logDirPath);
            
            var runLogDir = Path.Combine(logDirPath, topicSlug);
            Directory.CreateDirectory(runLogDir);
            run.AppendLine("Coordinator", $"[council] Log directory created: {councilConfig.LogDir}/{topicSlug}/ (absolute: {runLogDir})");
        }
        catch (Exception err)
        {
            var msg = err.Message;
            run.AppendLine("Coordinator", $"[error] Compose prompt: {msg}");
            run.Finish(RunStatus.Error);
            return;
        }

        var teammateNames = councilConfig.Agents.Teammates.Select(t => t.Name).ToArray();

        async Task<ProcessResult> RunClaudeAttempt(
            string attemptPrompt,
            CouncilConfig attemptConfig,
            string attemptLabel)
        {
            run.AppendLine("Coordinator", $"[council] Launching Claude ({attemptLabel}, model: {attemptConfig.Model})…");

            var shimPath = FindShimPath(basePath);
            if (shimPath == null)
            {
                throw new FileNotFoundException("claude-shim.js not found. Expected at src/shared/claude-shim.js relative to basePath or in PATH.");
            }

            var stdinJson = JsonSerializer.Serialize(new ShimInput(
                Prompt: attemptPrompt,
                Model: attemptConfig.Model,
                Cwd: basePath,
                AdditionalDirs: attemptConfig.AdditionalDirs,
                TeammateNames: teammateNames));

            // Determine if we need tsx (for .ts files) or plain node (for .js files)
            var needsTsx = shimPath.EndsWith(".ts", StringComparison.OrdinalIgnoreCase);
            var nodeArgs = needsTsx 
                ? $"--import tsx \"{shimPath}\""
                : $"\"{shimPath}\"";

            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "node",
                    Arguments = nodeArgs,
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    WorkingDirectory = basePath,
                    CreateNoWindow = true
                }
            };

            // Pass ANTHROPIC_API_KEY to child process
            var apiKey = Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY");
            if (!string.IsNullOrEmpty(apiKey))
            {
                process.StartInfo.Environment["ANTHROPIC_API_KEY"] = apiKey;
            }

            var stderrBuilder = new StringBuilder();
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                    stderrBuilder.AppendLine(e.Data);
            };

            process.Start();
            process.BeginErrorReadLine();

            // Track active process for graceful shutdown
            ActiveProcesses.TryAdd(process.Id, process);
            run.SetProcess(process);

            // Write stdin JSON
            await process.StandardInput.WriteAsync(stdinJson);
            process.StandardInput.Close();

            var lastSpeaker = "Coordinator";

            // Read stdout line-by-line
            while (await process.StandardOutput.ReadLineAsync() is { } line)
            {
                if (string.IsNullOrWhiteSpace(line))
                    continue;

                try
                {
                    var evt = JsonSerializer.Deserialize<ShimEvent>(line);
                    if (evt == null)
                        continue;

                    switch (evt.Type)
                    {
                        case "line":
                            if (!string.IsNullOrEmpty(evt.Speaker) && !string.IsNullOrEmpty(evt.Text))
                            {
                                lastSpeaker = evt.Speaker;
                                run.AppendLine(evt.Speaker, evt.Text);
                            }
                            break;

                        case "tool_result":
                            if (!string.IsNullOrEmpty(evt.Text))
                            {
                                run.AppendLine(lastSpeaker, $"[tool_result] {evt.Text}");
                            }
                            break;

                        case "result":
                            if (!string.IsNullOrEmpty(evt.Text))
                            {
                                var truncated = evt.Text.Length > 300
                                    ? evt.Text[..300] + "…"
                                    : evt.Text;
                                run.AppendLine(lastSpeaker, $"[result] {truncated}");
                            }
                            break;

                        case "error":
                            if (!string.IsNullOrEmpty(evt.Message))
                            {
                                run.AppendLine("Coordinator", $"[error] {evt.Message}");
                            }
                            break;

                        case "done":
                            // Process will exit after this, handled below
                            // If stderr is in the done event, log it
                            if (!string.IsNullOrEmpty(evt.Stderr))
                            {
                                run.AppendLine("Coordinator", $"[stderr-from-done] {evt.Stderr}");
                            }
                            break;
                    }
                }
                catch (JsonException)
                {
                    // Skip invalid JSON lines
                    continue;
                }
            }

            await process.WaitForExitAsync();
            var exitCode = process.ExitCode;
            // Give stderr a moment to flush
            await Task.Delay(100);
            var stderr = stderrBuilder.ToString();

            // Remove from active processes tracking
            ActiveProcesses.TryRemove(process.Id, out _);
            run.SetProcess(null);
            process.Dispose();

            run.AppendLine("Coordinator", $"[council] Process exited ({attemptLabel}, code {exitCode}, signal none)");
            if (!string.IsNullOrEmpty(stderr))
            {
                var tail = stderr.Length > 500 ? stderr[^500..] : stderr;
                run.AppendLine("Coordinator", $"[stderr{(exitCode == 0 ? "-tail" : "")}] {tail}");
            }
            else if (exitCode != 0)
            {
                run.AppendLine("Coordinator", "[stderr] (no stderr captured - process may have crashed before writing to stderr)");
            }

            return new ProcessResult(exitCode, stderr);
        }

        ProcessResult result;
        try
        {
            result = await RunClaudeAttempt(prompt, councilConfig, "primary");
        }
        catch (Exception err)
        {
            var msg = err.Message;
            run.AppendLine("Coordinator", $"[error] Primary attempt failed: {msg}");
            run.Finish(RunStatus.Error);
            return;
        }

        var logDir = Path.Combine(basePath, councilConfig.LogDir);
        var (_, status) = OutcomeDetector.DetectOutcome(logDir, topicSlug);

        // Retry with stronger model if exit 0 but no outcome
        if (result.ExitCode == 0 && status == RunStatus.Error)
        {
            run.AppendLine("Coordinator", "[council] No outcome files found after primary attempt. Retrying once with claude-sonnet-4-6…");
            var retryConfig = councilConfig with { Model = "claude-sonnet-4-6" };
            try
            {
                var retryComposed = await PromptComposer.ComposePromptAsync(new ComposeOptions(
                    Config: retryConfig,
                    Topic: topic,
                    BasePath: basePath,
                    RunId: run.RunId,
                    ConsoleServerUrl: consoleServerUrl));
                if (retryComposed.TopicSlug != topicSlug)
                {
                    run.AppendLine("Coordinator", $"[council] Warning: retry topic slug mismatch ({retryComposed.TopicSlug} vs {topicSlug}).");
                }
                result = await RunClaudeAttempt(retryComposed.Prompt, retryConfig, "retry");
                (_, status) = OutcomeDetector.DetectOutcome(logDir, topicSlug);
            }
            catch (Exception err)
            {
                var msg = err.Message;
                run.AppendLine("Coordinator", $"[error] Retry failed: {msg}");
                run.Finish(RunStatus.Error);
                return;
            }
        }

        // Write fallback findings if still no outcome
        if (result.ExitCode == 0 && status == RunStatus.Error && run.Lines.Count > 0)
        {
            try
            {
                var fallbackPath = OutcomeDetector.WriteFallbackFindings(
                    run, topic, run.RunId, logDir, topicSlug, teammateNames);
                run.AppendLine("Coordinator", $"[council] Fallback findings written to {fallbackPath}");
                (_, status) = OutcomeDetector.DetectOutcome(logDir, topicSlug);
            }
            catch (Exception err)
            {
                var msg = err.Message;
                run.AppendLine("Coordinator", $"[error] Failed to write fallback findings: {msg}");
            }
        }

        var finalStatus = result.ExitCode == 0 ? status : RunStatus.Error;

        // Process exited 0 but no outcome file found → show as "completed" and explain in log
        if (result.ExitCode == 0 && status == RunStatus.Error)
        {
            finalStatus = RunStatus.Completed;
            var expectedDir = $"{councilConfig.LogDir}/{topicSlug}";
            var absolutePath = Path.Combine(logDir, topicSlug);
            run.AppendLine("Coordinator", $"[council] No outcome file found in {expectedDir}/ (expected decision.md, rejection.md, escalation.md, recommendation.md, or findings.md). Absolute path: {absolutePath}. Run marked as completed.");
        }

        run.Finish(finalStatus);
    }

    private static string? FindShimPath(string basePath)
    {
        // Walk from basePath (e.g. stage-1-refinery/) up to filesystem root — council configs
        // often live deep under council-models/; shim lives at council-console/src/shared/.
        try
        {
            var dir = new DirectoryInfo(Path.GetFullPath(basePath));
            while (dir != null)
            {
                var candidate = Path.Combine(dir.FullName, "src", "shared", "claude-shim.js");
                if (File.Exists(candidate))
                    return candidate;
                dir = dir.Parent;
            }
        }
        catch (Exception)
        {
            // Invalid basePath — fall through to cwd heuristics
        }

        // Current directory (for tests / running from repo root)
        var currentDir = Directory.GetCurrentDirectory();
        var currentPath = Path.Combine(currentDir, "src", "shared", "claude-shim.js");
        if (File.Exists(currentPath))
            return currentPath;

        var currentParent = Directory.GetParent(currentDir);
        if (currentParent != null)
        {
            var currentParentPath = Path.Combine(currentParent.FullName, "src", "shared", "claude-shim.js");
            if (File.Exists(currentParentPath))
                return currentParentPath;
        }

        return null;
    }
}
