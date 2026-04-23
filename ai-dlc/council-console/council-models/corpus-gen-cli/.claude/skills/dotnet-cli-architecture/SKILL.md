---
name: .NET CLI Architecture
description: Patterns and conventions for .NET 9 console applications, System.CommandLine, HttpClient, DI, and solution integration within the RAG-EPD repository.
used_by: Architect
---

# .NET CLI Architecture — Skill

This skill provides architectural patterns for building a .NET 9 console application that converts the PowerShell corpus generation script into a typed, testable CLI tool within the RAG-EPD solution.

---

## Solution integration

### Project naming and location

The new project should follow the `EpdKnowledge.*` naming convention:

```
src/
├── EpdKnowledge.CorpusGen/           ← new CLI project
│   ├── EpdKnowledge.CorpusGen.csproj
│   ├── Program.cs
│   ├── Commands/                     ← CLI command definitions
│   ├── Services/                     ← pipeline stage services
│   ├── Models/                       ← manifest, config, results
│   └── Prompts/                      ← system prompt embedded resources
├── EpdKnowledge.Core/                ← shared types (reference)
├── EpdKnowledge.Ingestion/           ← precedent CLI (study patterns)
├── EpdKnowledge.Service/
└── EpdKnowledge.sln                  ← add new project here
```

### Project file template

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>Exe</OutputType>
    <TargetFramework>net9.0</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <ProjectReference Include="..\EpdKnowledge.Core\EpdKnowledge.Core.csproj" />
  </ItemGroup>
  <ItemGroup>
    <!-- CLI framework -->
    <PackageReference Include="System.CommandLine" Version="2.*" />
    <!-- HTML processing -->
    <PackageReference Include="HtmlAgilityPack" Version="1.*" />
  </ItemGroup>
  <ItemGroup>
    <!-- Embedded system prompt -->
    <EmbeddedResource Include="Prompts\*.txt" />
  </ItemGroup>
</Project>
```

### Shared types from Core

Reuse these types — do NOT redefine them:

```csharp
// EpdKnowledge.Core/Models/Enums.cs
enum Layer { Multitenant, Shared, Community, Standard, Law }
enum ContentType { Spec, ReferenceImpl, EdgeCase, Decision, Config, Test }
```

---

## CLI framework: System.CommandLine

### Root command pattern

```csharp
var rootCommand = new RootCommand("Generate IHE transaction corpus markdown files")
{
    transactionOption,   // --transaction <id> (default: "all")
    forceOption,         // --force
    dryRunOption,        // --dry-run
    apiKeyOption,        // --api-key (fallback to ANTHROPIC_API_KEY env)
    modelOption,         // --model (default: "claude-opus-4-5")
    outputDirOption,     // --output-dir (default: corpus/standards)
    maxTokensOption      // --max-tokens (default: 4096)
};

rootCommand.SetHandler(async (context) => { ... }, ...);
return await rootCommand.InvokeAsync(args);
```

### Option definitions

Map each PowerShell parameter to a `System.CommandLine.Option<T>`:

| PS parameter | CLI option | Type | Default |
|-------------|-----------|------|---------|
| `-Transaction` | `--transaction`, `-t` | `string` | `"all"` |
| `-Force` | `--force`, `-f` | `bool` | `false` |
| `-DryRun` | `--dry-run`, `-n` | `bool` | `false` |
| `-ApiKey` | `--api-key` | `string?` | env `ANTHROPIC_API_KEY` |
| `-Model` | `--model`, `-m` | `string` | `"claude-opus-4-5"` |
| `-OutputDir` | `--output-dir`, `-o` | `DirectoryInfo` | `corpus/standards` |
| `-MaxTokens` | `--max-tokens` | `int` | `4096` |

### Exit codes

| Code | Meaning |
|------|---------|
| 0 | All transactions processed successfully |
| 1 | Some transactions had errors (partial success) |
| 2 | Fatal error (invalid args, no API key, no manifest) |

---

## Service architecture

### Interface-per-stage pattern

Each pipeline stage behind an interface for testability:

```csharp
interface IPageScraper
{
    Task<string> ScrapeAsync(string url, CancellationToken ct);
}

interface IHtmlToTextConverter
{
    string Convert(string html);
}

interface ILlmEnrichmentService
{
    Task<string> EnrichAsync(string rawContent, string fewShotContent,
        TransactionEntry entry, CancellationToken ct);
}

interface ICorpusValidator
{
    ValidationResult Validate(string content);
}

interface ICorpusFileWriter
{
    WriteResult Write(string path, string content, bool isDryRun, bool isForce);
}
```

### Dependency injection

Use `Microsoft.Extensions.DependencyInjection` (same as Ingestion project):

```csharp
var services = new ServiceCollection();
services.AddHttpClient<IPageScraper, PageScraper>(client =>
{
    client.Timeout = TimeSpan.FromSeconds(30);
    client.DefaultRequestHeaders.UserAgent.ParseAdd("EPD-CorpusGen/1.0");
});
services.AddHttpClient<ILlmEnrichmentService, AnthropicEnrichmentService>();
services.AddSingleton<IHtmlToTextConverter, HtmlAgilityPackConverter>();
services.AddSingleton<ICorpusValidator, CorpusValidator>();
services.AddSingleton<ICorpusFileWriter, CorpusFileWriter>();
services.AddSingleton<IManifestProvider, EmbeddedManifestProvider>();
services.AddSingleton<IPromptProvider, EmbeddedPromptProvider>();
services.AddSingleton<CorpusGenerationPipeline>();
```

---

## HTTP client patterns

### Scraping

```csharp
class PageScraper : IPageScraper
{
    private readonly HttpClient _client;

    public async Task<string> ScrapeAsync(string url, CancellationToken ct)
    {
        var response = await _client.GetAsync(url, ct);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(ct);
    }
}
```

### Anthropic API

Direct `HttpClient` approach (no SDK dependency):

```csharp
class AnthropicEnrichmentService : ILlmEnrichmentService
{
    private readonly HttpClient _client;
    private readonly string _apiKey;
    private readonly IPromptProvider _prompts;

    public async Task<string> EnrichAsync(...)
    {
        var body = new { model, max_tokens, system = _prompts.GetSystemPrompt(), messages = [...] };
        var request = new HttpRequestMessage(HttpMethod.Post, "https://api.anthropic.com/v1/messages");
        request.Headers.Add("x-api-key", _apiKey);
        request.Headers.Add("anthropic-version", "2023-06-01");
        request.Content = JsonContent.Create(body);
        // ... send, parse response.content[0].text, strip fences
    }
}
```

---

## HTML-to-text conversion

### HtmlAgilityPack approach (recommended over regex)

```csharp
class HtmlAgilityPackConverter : IHtmlToTextConverter
{
    public string Convert(string html)
    {
        var doc = new HtmlDocument();
        doc.LoadHtml(html);
        // Remove boilerplate nodes
        RemoveNodes(doc, "//nav", "//header", "//footer", "//script", "//style", "//aside", "//noscript", "//svg");
        // Convert headings, code, tables, lists to markdown-style text
        // Decode entities via WebUtility.HtmlDecode
        // Normalize whitespace
    }
}
```

Key difference from script: DOM-based processing is more robust than regex for nested/malformed HTML.

---

## Manifest management

### Option A: Embedded C# records (simple, compile-time safe)

```csharp
record TransactionEntry(
    string Id, string Name, string OutputFile,
    string? ChEprUrl, string? IheBaseUrl, string? FewShotFile,
    string DefaultLayer, bool CrossBoundaryDefault);

static class TransactionManifest
{
    public static IReadOnlyList<TransactionEntry> All { get; } = [ ... ];
}
```

### Option B: External JSON file (runtime-configurable)

```json
[
  {
    "id": "ITI-71",
    "name": "Get Access Token",
    "outputFile": "iti71-get-access-token.md",
    "chEprUrl": "https://fhir.ch/ig/ch-epr-fhir/iti-71.html",
    "iheBaseUrl": null,
    "fewShotFile": "iti72-incorporate-authorization-token.md",
    "defaultLayer": "multitenant",
    "crossBoundaryDefault": true
  }
]
```

**Recommendation**: Start with Option A (embedded records) for v1 — compile-time safety, no file dependency. Migrate to JSON in a future story if runtime configurability is needed.

---

## System prompt management

The system prompt (~100 lines) is a critical asset. Options:

1. **Embedded resource** (`.txt` file in `Prompts/` folder, read via `Assembly.GetManifestResourceStream`) — versioned with code, no external dependency
2. **External file** (`--prompt-file` CLI option) — flexible but adds a runtime dependency

**Recommendation**: Embedded resource for v1, with an optional `--prompt-file` override for experimentation.

---

## Cross-platform considerations

- File paths: always use `Path.Combine()`, never `\` literals
- Encoding: `new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)` for no-BOM UTF-8
- Line endings: write `\n` (Unix-style) for git consistency, matching the script's behavior
- Environment variables: `Environment.GetEnvironmentVariable("ANTHROPIC_API_KEY")` works cross-platform
- Console colors: use `IConsole` abstraction or `Spectre.Console` for structured output; fall back gracefully in non-color terminals
