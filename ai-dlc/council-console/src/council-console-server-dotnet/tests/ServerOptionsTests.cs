using CouncilConsoleServer.Configuration;
using FluentAssertions;
using Xunit;

namespace CouncilConsoleServer.Tests;

public class ServerOptionsTests : IDisposable
{
    private readonly Dictionary<string, string?> _originalEnv = new();

    public ServerOptionsTests()
    {
        // Save original environment variables
        SaveEnvVar("PORT");
        SaveEnvVar("CONSOLE_SERVER_URL");
        SaveEnvVar("COUNCIL_CONSOLE_ROOT");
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
    public void FromEnvironment_NoEnvVars_UsesDefaults()
    {
        // Arrange
        SetEnvVar("PORT", null);
        SetEnvVar("CONSOLE_SERVER_URL", null);
        SetEnvVar("COUNCIL_CONSOLE_ROOT", null);

        // Act
        var options = ServerOptions.FromEnvironment();

        // Assert
        options.Port.Should().Be(8002);
        options.ConsoleServerUrl.Should().Be("http://localhost:8002");
        var shim = Path.Combine(options.CouncilConsoleRoot, "src", "shared", "claude-shim.js");
        File.Exists(shim).Should().BeTrue(
            "CouncilConsoleRoot should be the repo folder containing src/shared/claude-shim.js (or cwd with .env)");
    }

    [Fact]
    public void FromEnvironment_CustomPort_ReturnsCustomPort()
    {
        // Arrange
        SetEnvVar("PORT", "9000");
        SetEnvVar("CONSOLE_SERVER_URL", null);
        SetEnvVar("COUNCIL_CONSOLE_ROOT", null);

        // Act
        var options = ServerOptions.FromEnvironment();

        // Assert
        options.Port.Should().Be(9000);
    }

    [Fact]
    public void FromEnvironment_InvalidPort_ThrowsException()
    {
        // Arrange
        SetEnvVar("PORT", "not-a-number");
        SetEnvVar("CONSOLE_SERVER_URL", null);
        SetEnvVar("COUNCIL_CONSOLE_ROOT", null);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() => ServerOptions.FromEnvironment());
        ex.Message.Should().Contain("PORT must be a positive integer");
        ex.Message.Should().Contain("not-a-number");
    }

    [Fact]
    public void FromEnvironment_ZeroPort_ThrowsException()
    {
        // Arrange
        SetEnvVar("PORT", "0");
        SetEnvVar("CONSOLE_SERVER_URL", null);
        SetEnvVar("COUNCIL_CONSOLE_ROOT", null);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() => ServerOptions.FromEnvironment());
        ex.Message.Should().Contain("PORT must be a positive integer");
        ex.Message.Should().Contain("0");
    }

    [Fact]
    public void FromEnvironment_NegativePort_ThrowsException()
    {
        // Arrange
        SetEnvVar("PORT", "-1");
        SetEnvVar("CONSOLE_SERVER_URL", null);
        SetEnvVar("COUNCIL_CONSOLE_ROOT", null);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() => ServerOptions.FromEnvironment());
        ex.Message.Should().Contain("PORT must be a positive integer");
        ex.Message.Should().Contain("-1");
    }

    [Fact]
    public void FromEnvironment_CustomConsoleServerUrl_ReturnsCustomUrl()
    {
        // Arrange
        SetEnvVar("PORT", null);
        SetEnvVar("CONSOLE_SERVER_URL", "https://example.com:8080");
        SetEnvVar("COUNCIL_CONSOLE_ROOT", null);

        // Act
        var options = ServerOptions.FromEnvironment();

        // Assert
        options.ConsoleServerUrl.Should().Be("https://example.com:8080");
    }

    [Fact]
    public void FromEnvironment_ConsoleServerUrlWithTrailingSlash_StripsTrailingSlash()
    {
        // Arrange
        SetEnvVar("PORT", null);
        SetEnvVar("CONSOLE_SERVER_URL", "http://localhost:8002/");
        SetEnvVar("COUNCIL_CONSOLE_ROOT", null);

        // Act
        var options = ServerOptions.FromEnvironment();

        // Assert
        options.ConsoleServerUrl.Should().Be("http://localhost:8002");
    }

    [Fact]
    public void FromEnvironment_ConsoleServerUrlWithMultipleTrailingSlashes_StripsAll()
    {
        // Arrange
        SetEnvVar("PORT", null);
        SetEnvVar("CONSOLE_SERVER_URL", "http://localhost:8002///");
        SetEnvVar("COUNCIL_CONSOLE_ROOT", null);

        // Act
        var options = ServerOptions.FromEnvironment();

        // Assert
        options.ConsoleServerUrl.Should().Be("http://localhost:8002");
    }

    [Fact]
    public void FromEnvironment_CustomCouncilConsoleRoot_ReturnsCustomRoot()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            SetEnvVar("PORT", null);
            SetEnvVar("CONSOLE_SERVER_URL", null);
            SetEnvVar("COUNCIL_CONSOLE_ROOT", tempDir);

            // Act
            var options = ServerOptions.FromEnvironment();

            // Assert
            options.CouncilConsoleRoot.Should().Be(tempDir);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public void FromEnvironment_NonExistentCouncilConsoleRoot_ThrowsException()
    {
        // Arrange
        var nonExistentDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        SetEnvVar("PORT", null);
        SetEnvVar("CONSOLE_SERVER_URL", null);
        SetEnvVar("COUNCIL_CONSOLE_ROOT", nonExistentDir);

        // Act & Assert
        var ex = Assert.Throws<InvalidOperationException>(() => ServerOptions.FromEnvironment());
        ex.Message.Should().Contain("COUNCIL_CONSOLE_ROOT directory does not exist");
        ex.Message.Should().Contain(nonExistentDir);
    }

    [Fact]
    public void FromEnvironment_AllCustomValues_ReturnsAllCustomValues()
    {
        // Arrange
        var tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(tempDir);
        try
        {
            SetEnvVar("PORT", "3000");
            SetEnvVar("CONSOLE_SERVER_URL", "https://custom.example.com/");
            SetEnvVar("COUNCIL_CONSOLE_ROOT", tempDir);

            // Act
            var options = ServerOptions.FromEnvironment();

            // Assert
            options.Port.Should().Be(3000);
            options.ConsoleServerUrl.Should().Be("https://custom.example.com");
            options.CouncilConsoleRoot.Should().Be(tempDir);
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
