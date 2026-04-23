using System.Diagnostics;
using System.Reflection;
using CouncilConsoleServer.Configuration;
using CouncilConsoleServer.Services;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class ConfigurationTests : IDisposable
{
    private readonly Dictionary<string, string?> _originalEnv = new();

    public ConfigurationTests()
    {
        // Save original environment variables
        SaveEnvVar("COUNCIL_CONSOLE_ROOT");
        SaveEnvVar("ANTHROPIC_API_KEY");
        SaveEnvVar("TEST_ENV_VAR");
    }

    public void Dispose()
    {
        // Restore original environment variables
        foreach (var (key, value) in _originalEnv)
        {
            if (value == null)
            {
                Environment.SetEnvironmentVariable(key, null);
            }
            else
            {
                Environment.SetEnvironmentVariable(key, value);
            }
        }
    }

    private void SaveEnvVar(string key)
    {
        _originalEnv[key] = Environment.GetEnvironmentVariable(key);
    }

    private void SetEnvVar(string key, string? value)
    {
        Environment.SetEnvironmentVariable(key, value);
    }

    [Fact]
    public void LoadEnvFile_WithValidEnvFile_LoadsVariables()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var envPath = Path.Combine(tempDir, ".env");
            File.WriteAllText(envPath, "ANTHROPIC_API_KEY=test-api-key-from-env-file\nTEST_ENV_VAR=loaded-from-env-file");

            // Clear the env vars first
            SetEnvVar("ANTHROPIC_API_KEY", null);
            SetEnvVar("TEST_ENV_VAR", null);

            // Act
            EnvLoader.LoadEnvFile(tempDir);

            // Assert
            Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY").Should().Be("test-api-key-from-env-file");
            Environment.GetEnvironmentVariable("TEST_ENV_VAR").Should().Be("loaded-from-env-file");
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void LoadEnvFile_WithEnvVarOverride_EnvVarTakesPrecedence()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var envPath = Path.Combine(tempDir, ".env");
            File.WriteAllText(envPath, "ANTHROPIC_API_KEY=from-env-file\nTEST_ENV_VAR=from-env-file");

            // Set env var BEFORE loading .env file
            SetEnvVar("ANTHROPIC_API_KEY", "from-env-var");
            SetEnvVar("TEST_ENV_VAR", null);

            // Act
            EnvLoader.LoadEnvFile(tempDir);

            // Assert
            // Env var should take precedence
            Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY").Should().Be("from-env-var");
            // .env value should be loaded for TEST_ENV_VAR since it wasn't set
            Environment.GetEnvironmentVariable("TEST_ENV_VAR").Should().Be("from-env-file");
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void LoadEnvFile_WithMissingEnvFile_DoesNotCrash()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            // No .env file created

            // Act & Assert - should not throw
            var act = () => EnvLoader.LoadEnvFile(tempDir);
            act.Should().NotThrow();
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void LoadEnvFile_WithCommentsAndEmptyLines_IgnoresThem()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            var envPath = Path.Combine(tempDir, ".env");
            File.WriteAllText(envPath, "# This is a comment\n\nANTHROPIC_API_KEY=test-key\n# Another comment\nTEST_ENV_VAR=test-value\n");

            SetEnvVar("ANTHROPIC_API_KEY", null);
            SetEnvVar("TEST_ENV_VAR", null);

            // Act
            EnvLoader.LoadEnvFile(tempDir);

            // Assert
            Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY").Should().Be("test-key");
            Environment.GetEnvironmentVariable("TEST_ENV_VAR").Should().Be("test-value");
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task GracefulShutdown_KillsActiveProcesses()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            SetEnvVar("COUNCIL_CONSOLE_ROOT", tempDir);

            // Create a mock process script that runs indefinitely
            var mockProcessScript = Path.Combine(tempDir, "mock-process.js");
            File.WriteAllText(mockProcessScript, @"
// Keep running indefinitely until killed
setInterval(() => {}, 1000);
");

            // Start a mock process
            var process = new Process
            {
                StartInfo = new ProcessStartInfo
                {
                    FileName = "node",
                    Arguments = $"\"{mockProcessScript}\"",
                    UseShellExecute = false,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    CreateNoWindow = true,
                    WorkingDirectory = tempDir
                }
            };

            process.Start();
            process.StandardInput.Close();

            // Wait a bit to ensure process is running
            await Task.Delay(100);
            process.HasExited.Should().BeFalse("Process should be running");

            // Use reflection to access the private ActiveProcesses field and add our mock process
            var councilRunType = typeof(CouncilRun);
            var activeProcessesField = councilRunType.GetField("ActiveProcesses", BindingFlags.NonPublic | BindingFlags.Static);
            activeProcessesField.Should().NotBeNull("ActiveProcesses field should exist");

            var activeProcesses = activeProcessesField!.GetValue(null);
            activeProcesses.Should().NotBeNull();

            // Add process to the collection using reflection
            var addMethod = activeProcesses!.GetType().GetMethod("TryAdd");
            addMethod.Should().NotBeNull();
            addMethod!.Invoke(activeProcesses, new object[] { process.Id, process });

            // Act - call KillAllAsync which should kill the tracked process
            await CouncilRun.KillAllAsync(CancellationToken.None);

            // Assert - process should be killed
            process.HasExited.Should().BeTrue("Process should be killed by KillAllAsync");
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task GracefulShutdown_WithNoActiveProcesses_CompletesSuccessfully()
    {
        // Act & Assert - should not throw
        var act = async () => await CouncilRun.KillAllAsync(CancellationToken.None);
        await act.Should().NotThrowAsync();
    }
}
