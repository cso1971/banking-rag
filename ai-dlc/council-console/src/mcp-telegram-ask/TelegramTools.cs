using System.ComponentModel;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Server;

namespace McpTelegramAsk;

[McpServerToolType]
public sealed class TelegramTools
{
    private static readonly HttpClient Http = new();
    private static readonly TimeSpan Timeout = TimeSpan.FromMinutes(10);

    private static string BotToken =>
        Environment.GetEnvironmentVariable("TELEGRAM_BOT_TOKEN")
        ?? throw new InvalidOperationException("TELEGRAM_BOT_TOKEN environment variable is not set.");

    private static string ChatId =>
        Environment.GetEnvironmentVariable("TELEGRAM_CHAT_ID")
        ?? throw new InvalidOperationException("TELEGRAM_CHAT_ID environment variable is not set.");

    private static string ApiBase => $"https://api.telegram.org/bot{BotToken}";

    [McpServerTool(Name = "ask_operator")]
    [Description(
        "Send a question to the council operator on Telegram and wait for their reply. " +
        "Use when the council needs human clarification (e.g., ambiguous topic, missing details). " +
        "The tool blocks until the operator replies (timeout: 10 min).")]
    public static async Task<string> AskOperator(
        [Description("The question to send to the operator")] string question)
    {
        // 1. Get current update_id baseline to ignore old messages
        var baselineResponse = await Http.GetFromJsonAsync<TelegramUpdatesResponse>(
            $"{ApiBase}/getUpdates?limit=1&offset=-1");
        var lastUpdateId = baselineResponse?.Result?.LastOrDefault()?.UpdateId ?? 0;

        // 2. Send the question
        var sendPayload = new { chat_id = ChatId, text = question, parse_mode = "Markdown" };
        var sendResponse = await Http.PostAsJsonAsync($"{ApiBase}/sendMessage", sendPayload);

        if (!sendResponse.IsSuccessStatusCode)
        {
            var error = await sendResponse.Content.ReadAsStringAsync();
            return $"[ERROR] Failed to send Telegram message: {sendResponse.StatusCode} — {error}";
        }

        // 3. Long-poll for the operator's reply
        var deadline = DateTimeOffset.UtcNow.Add(Timeout);

        while (DateTimeOffset.UtcNow < deadline)
        {
            var pollUrl = $"{ApiBase}/getUpdates?offset={lastUpdateId + 1}&timeout=30";
            var updatesResponse = await Http.GetFromJsonAsync<TelegramUpdatesResponse>(pollUrl);

            if (updatesResponse?.Result is { } updates)
            {
                foreach (var update in updates)
                {
                    if (update.Message?.Chat?.Id.ToString() == ChatId
                        && !string.IsNullOrEmpty(update.Message.Text))
                    {
                        // Acknowledge update so it's not returned again
                        await Http.GetAsync($"{ApiBase}/getUpdates?offset={update.UpdateId + 1}");
                        return update.Message.Text;
                    }

                    // Move past non-matching updates
                    lastUpdateId = update.UpdateId;
                }
            }
        }

        return "[TIMEOUT] No reply received within 10 minutes.";
    }
}

// --- Telegram Bot API response models ---

internal sealed class TelegramUpdatesResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("result")]
    public List<TelegramUpdate>? Result { get; set; }
}

internal sealed class TelegramUpdate
{
    [JsonPropertyName("update_id")]
    public long UpdateId { get; set; }

    [JsonPropertyName("message")]
    public TelegramMessage? Message { get; set; }
}

internal sealed class TelegramMessage
{
    [JsonPropertyName("chat")]
    public TelegramChat? Chat { get; set; }

    [JsonPropertyName("text")]
    public string? Text { get; set; }
}

internal sealed class TelegramChat
{
    [JsonPropertyName("id")]
    public long Id { get; set; }
}
