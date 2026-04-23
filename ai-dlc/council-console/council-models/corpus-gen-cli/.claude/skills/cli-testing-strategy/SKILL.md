---
name: CLI Testing Strategy
description: Testing patterns for .NET 9 CLI applications — xUnit, HTTP mocks, LLM response mocks, file system testing, CLI end-to-end, validation logic.
used_by: QA Strategist
---

# CLI Testing Strategy — Skill

This skill provides testing patterns and strategies for the corpus generation CLI, covering unit tests, integration tests with mocks, CLI end-to-end tests, and regression verification against the original PowerShell script.

---

## Test project structure

```
tests/
├── EpdKnowledge.CorpusGen.Tests/
│   ├── EpdKnowledge.CorpusGen.Tests.csproj
│   ├── Unit/
│   │   ├── CorpusValidatorTests.cs
│   │   ├── HtmlToTextConverterTests.cs
│   │   ├── ManifestTests.cs
│   │   ├── PromptAssemblyTests.cs
│   │   └── FileNamingTests.cs
│   ├── Integration/
│   │   ├── ScrapingTests.cs
│   │   ├── LlmEnrichmentTests.cs
│   │   └── PipelineTests.cs
│   ├── EndToEnd/
│   │   └── CliInvocationTests.cs
│   └── TestData/
│       ├── SampleHtml/
│       │   ├── ch-epr-fhir-iti71.html
│       │   └── minimal-page.html
│       ├── LlmResponses/
│       │   ├── valid-response.md
│       │   ├── invalid-missing-h2.md
│       │   ├── fenced-response.md
│       │   └── empty-response.txt
│       └── Corpus/
│           └── iti72-incorporate-authorization-token.md
```

### Project file

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <IsPackable>false</IsPackable>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\..\src\EpdKnowledge.CorpusGen\EpdKnowledge.CorpusGen.csproj" />
  </ItemGroup>
  <ItemGroup>
    <PackageReference Include="Microsoft.NET.Test.Sdk" Version="17.*" />
    <PackageReference Include="xunit" Version="2.*" />
    <PackageReference Include="xunit.runner.visualstudio" Version="2.*" />
    <PackageReference Include="NSubstitute" Version="5.*" />
  </ItemGroup>
  <ItemGroup>
    <Content Include="TestData\**\*" CopyToOutputDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
```

---

## Unit test patterns

### Validation logic

```csharp
public class CorpusValidatorTests
{
    private readonly ICorpusValidator _validator = new CorpusValidator();

    [Fact]
    public void Validate_ValidContent_ReturnsSuccess()
    {
        var content = """
            # IHE ITI-71 Get Access Token

            ## Section One
            Content here.
            Transaction: ITI-71
            Layer: multitenant
            ContentType: spec

            ## Section Two
            ...
            """; // 4+ H2 sections with metadata
        var result = _validator.Validate(content);
        Assert.True(result.IsValid);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void Validate_MissingH1_ReturnsFailure()
    {
        var content = "## Section\nTransaction: X\nLayer: standard\nContentType: spec";
        var result = _validator.Validate(content);
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Contains("H1"));
    }

    [Fact]
    public void Validate_TooFewH2_ReturnsFailure()
    {
        var content = "# Title\n\n## Only One\nTransaction: X\nLayer: standard\nContentType: spec";
        var result = _validator.Validate(content);
        Assert.False(result.IsValid);
        Assert.Contains(result.Issues, i => i.Contains("H2"));
    }
}
```

### HTML-to-text conversion

```csharp
public class HtmlToTextConverterTests
{
    private readonly IHtmlToTextConverter _converter = new HtmlAgilityPackConverter();

    [Fact]
    public void Convert_HeadingsPreserved()
    {
        var html = "<html><body><h1>Title</h1><h2>Section</h2><p>Text</p></body></html>";
        var result = _converter.Convert(html);
        Assert.Contains("# Title", result);
        Assert.Contains("## Section", result);
    }

    [Fact]
    public void Convert_ScriptTagsRemoved()
    {
        var html = "<html><body><script>alert('xss')</script><p>Clean</p></body></html>";
        var result = _converter.Convert(html);
        Assert.DoesNotContain("alert", result);
        Assert.Contains("Clean", result);
    }

    [Fact]
    public void Convert_HtmlEntitiesDecoded()
    {
        var html = "<html><body><p>&amp; &lt; &gt; &quot;</p></body></html>";
        var result = _converter.Convert(html);
        Assert.Contains("& < > \"", result);
    }
}
```

### Manifest tests

```csharp
public class ManifestTests
{
    [Fact]
    public void Manifest_Has22Entries()
    {
        var entries = TransactionManifest.All;
        Assert.Equal(22, entries.Count);
    }

    [Fact]
    public void Manifest_AllEntriesHaveRequiredFields()
    {
        foreach (var entry in TransactionManifest.All)
        {
            Assert.False(string.IsNullOrEmpty(entry.Id));
            Assert.False(string.IsNullOrEmpty(entry.Name));
            Assert.False(string.IsNullOrEmpty(entry.OutputFile));
            Assert.False(string.IsNullOrEmpty(entry.DefaultLayer));
        }
    }

    [Fact]
    public void Manifest_FilterByTransactionId_ReturnsMatch()
    {
        var entry = TransactionManifest.All.Single(e => e.Id == "ITI-65");
        Assert.Equal("Provide Document Bundle (MHD)", entry.Name);
    }
}
```

---

## Integration test patterns (with mocks)

### HTTP scraping with mock handler

```csharp
public class ScrapingTests
{
    [Fact]
    public async Task Scrape_ReturnsHtml_OnSuccess()
    {
        var handler = new MockHttpMessageHandler(
            "<html><body><h1>Test</h1></body></html>",
            HttpStatusCode.OK);
        var client = new HttpClient(handler);
        var scraper = new PageScraper(client);

        var result = await scraper.ScrapeAsync("https://example.com/page");
        Assert.Contains("<h1>Test</h1>", result);
    }

    [Fact]
    public async Task Scrape_ReturnsEmpty_On404()
    {
        var handler = new MockHttpMessageHandler("", HttpStatusCode.NotFound);
        var client = new HttpClient(handler);
        var scraper = new PageScraper(client);

        var result = await scraper.ScrapeAsync("https://example.com/missing");
        Assert.Empty(result);
    }

    [Fact]
    public async Task Scrape_ReturnsEmpty_OnTimeout()
    {
        var handler = new TimeoutHttpMessageHandler();
        var client = new HttpClient(handler) { Timeout = TimeSpan.FromMilliseconds(100) };
        var scraper = new PageScraper(client);

        var result = await scraper.ScrapeAsync("https://example.com/slow");
        Assert.Empty(result);
    }
}
```

### LLM enrichment with mock

```csharp
public class LlmEnrichmentTests
{
    [Fact]
    public async Task Enrich_ReturnsParsedText_OnValidResponse()
    {
        var responseJson = """
        {
            "content": [{ "type": "text", "text": "# IHE ITI-71 ...\n\n## Section..." }],
            "model": "claude-opus-4-5",
            "stop_reason": "end_turn"
        }
        """;
        var handler = new MockHttpMessageHandler(responseJson, HttpStatusCode.OK);
        // ... setup service, call EnrichAsync, assert result contains expected text
    }

    [Fact]
    public async Task Enrich_StripsFences_WhenPresent()
    {
        var responseJson = """
        {
            "content": [{ "type": "text", "text": "```markdown\n# Title\n## Sec\n```" }]
        }
        """;
        // ... assert fences stripped from result
    }

    [Fact]
    public async Task Enrich_ThrowsOnApiError()
    {
        var handler = new MockHttpMessageHandler("", HttpStatusCode.Unauthorized);
        // ... assert throws with meaningful message
    }
}
```

---

## File system test patterns

### Temp directory approach

```csharp
public class FileWriterTests : IDisposable
{
    private readonly string _tempDir;
    private readonly ICorpusFileWriter _writer;

    public FileWriterTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        Directory.CreateDirectory(_tempDir);
        _writer = new CorpusFileWriter();
    }

    [Fact]
    public void Write_CreatesUtf8NoBomFile()
    {
        var path = Path.Combine(_tempDir, "test.md");
        _writer.Write(path, "# Test", isDryRun: false, isForce: false);

        var bytes = File.ReadAllBytes(path);
        Assert.NotEqual(0xEF, bytes[0]); // no BOM
        Assert.Equal("# Test", File.ReadAllText(path));
    }

    [Fact]
    public void Write_SkipsExistingWithoutForce()
    {
        var path = Path.Combine(_tempDir, "existing.md");
        File.WriteAllText(path, "old");

        var result = _writer.Write(path, "new", isDryRun: false, isForce: false);
        Assert.False(result.Written);
        Assert.Equal("old", File.ReadAllText(path));
    }

    [Fact]
    public void Write_OverwritesWithForce()
    {
        var path = Path.Combine(_tempDir, "existing.md");
        File.WriteAllText(path, "old");

        var result = _writer.Write(path, "new", isDryRun: false, isForce: true);
        Assert.True(result.Written);
        Assert.Equal("new", File.ReadAllText(path));
    }

    [Fact]
    public void Write_DryRun_DoesNotCreateFile()
    {
        var path = Path.Combine(_tempDir, "dryrun.md");
        var result = _writer.Write(path, "content", isDryRun: true, isForce: false);
        Assert.True(result.Written); // "written" in dry-run = preview shown
        Assert.False(File.Exists(path));
    }

    public void Dispose() => Directory.Delete(_tempDir, true);
}
```

---

## CLI end-to-end test pattern

### Process invocation

```csharp
public class CliInvocationTests
{
    [Fact]
    public async Task NoApiKey_ExitsWithCode2()
    {
        var result = await RunCli("--transaction", "ITI-71");
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("API key", result.StdErr);
    }

    [Fact]
    public async Task UnknownTransaction_ExitsWithCode2()
    {
        var result = await RunCli("--transaction", "UNKNOWN-99", "--api-key", "test");
        Assert.Equal(2, result.ExitCode);
        Assert.Contains("Unknown transaction", result.StdErr);
    }

    [Fact]
    public async Task Help_PrintsUsage()
    {
        var result = await RunCli("--help");
        Assert.Equal(0, result.ExitCode);
        Assert.Contains("--transaction", result.StdOut);
        Assert.Contains("--force", result.StdOut);
    }

    private static async Task<CliResult> RunCli(params string[] args)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "dotnet",
            Arguments = $"run --project src/EpdKnowledge.CorpusGen -- {string.Join(' ', args)}",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        using var process = Process.Start(startInfo)!;
        var stdout = await process.StandardOutput.ReadToEndAsync();
        var stderr = await process.StandardError.ReadToEndAsync();
        await process.WaitForExitAsync();
        return new CliResult(process.ExitCode, stdout, stderr);
    }
}

record CliResult(int ExitCode, string StdOut, string StdErr);
```

---

## Regression verification strategy

### Approach: golden-file comparison

1. Run the PowerShell script for 2–3 transactions with **canned HTML** (save HTML to fixtures)
2. Save the output markdown files as **golden files**
3. Run the .NET CLI with the same canned HTML (via HTTP mock)
4. Compare output: diff must be empty or contain only documented improvements

### What to compare

| Aspect | Exact match? | Notes |
|--------|-------------|-------|
| File encoding | Yes | Both must be UTF-8 no BOM |
| H1 title | Yes | Same format |
| H2 section names | No | LLM output varies; only metadata annotations are deterministic |
| Metadata annotations | Yes | Transaction, Layer, ContentType must be present and correct |
| File naming | Yes | Same output file names from manifest |
| REVIEW- prefix | Yes | Same validation logic, same prefix |

### Key caveat

LLM output is **non-deterministic** — the same prompt + input may produce different H2 sections. Regression tests should focus on:
- **Pipeline behavior** (scraping, assembly, validation, writing) not LLM content
- **Validation rules** producing the same pass/fail for the same content
- **File I/O** conventions (encoding, paths, skip/force/dry-run)

---

## Mock boundary summary

| Dependency | Test approach | Why |
|------------|--------------|-----|
| HTTP (scraping) | `HttpMessageHandler` mock with canned HTML | Avoid network dependency; deterministic |
| Anthropic API | `HttpMessageHandler` mock with canned JSON | Avoid API costs and rate limits; deterministic |
| File system | Temp directories per test | Isolation; cleanup via `IDisposable` |
| Console output | `IConsole` abstraction or `StringWriter` redirect | Assert messages without visual inspection |
| System prompt | Embedded resource (test verifies it loads) | No mock needed; test the real asset |

---

## Test fixture requirements

| Fixture | Location | Purpose |
|---------|----------|---------|
| Sample CH-EPR HTML | `TestData/SampleHtml/` | Scraping + conversion tests |
| Valid LLM response | `TestData/LlmResponses/valid-response.md` | Pipeline happy path |
| Invalid LLM response | `TestData/LlmResponses/invalid-*.md` | Validation failure tests |
| Fenced LLM response | `TestData/LlmResponses/fenced-response.md` | Fence stripping test |
| Few-shot corpus file | `TestData/Corpus/` | Few-shot loading test |

---

## Risk-based test prioritization

| Priority | Area | Risk if untested |
|----------|------|-----------------|
| **P1** | Validation logic | Invalid corpus enters RAG index, misleading developers |
| **P1** | File encoding (UTF-8 no BOM) | Git diffs break; ingestion encoding issues |
| **P1** | CLI argument parsing + exit codes | CI pipelines misinterpret results |
| **P2** | HTML-to-text conversion | Poor text quality → poor LLM output → poor corpus |
| **P2** | Error isolation (per-transaction) | One bad transaction kills entire batch |
| **P2** | Anthropic API error handling | Silent failures; no retry visibility |
| **P3** | Dry-run mode | Curator can't preview; minor workflow impact |
| **P3** | Progress reporting | UX concern; not a correctness issue |
