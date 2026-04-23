# Council Console

**Council Console** is a standalone stack: real-time launch UI, console API, and session log viewer. Everything lives under this **`council-console/`** tree.

## Apps

| App / package | Role |
|---------------|------|
| [`src/council-console-server/`](src/council-console-server/) | Fastify API + WebSocket for console runs (port 8002). |
| [`src/council-console-server-dotnet/`](src/council-console-server-dotnet/) | .NET 9 alternative console server (port 8002). |
| [`src/council-console-ui/`](src/council-console-ui/) | Vite/React UI (port 3003). |
| [`src/log-viewer/`](src/log-viewer/) | Session log viewer for council runs (port 3001; API served by the console server on 8002). |
| [`src/mcp-telegram-ask/`](src/mcp-telegram-ask/) | .NET 9 MCP server — `ask_operator` tool for Telegram clarification on REJECT. |

Each app has its own `package.json` under `src/<name>/`.

## Council models

Bundled **council definitions** (protocol, config, agents, skills, `council-log/`) live in [`council-models/`](council-models/README.md). **Policy:** add new models under `council-models/<name>/`, not under `src/` — see [Location policy](council-models/README.md#location-policy).

For console-scoped deliberation, see [`council-models/hub-and-spoke-console/`](council-models/hub-and-spoke-console/README.md). Point the UI **Config path** at e.g. `council-models/hub-and-spoke-console/council.config.json` when the runtime uses **`council-console/`** as the project root.

## Local development

Install dependencies and run each app from its package directory (example with `pnpm`):

```powershell
cd council-console/src/council-console-server
pnpm install
pnpm start
```

Repeat for `council-console-ui` and `log-viewer` as needed. Use the ports documented in each app’s config or README.

## Telegram Clarification (MCP tool for REJECT resolution)

When a council deliberation hits a **REJECT** (2+ teammates vote the topic is ambiguous), the Coordinator can ask the operator for clarification via Telegram instead of writing `rejection.md` immediately. This is powered by a .NET MCP server that Claude CLI loads automatically.

### How it works

```
Teammates vote REJECT (ambiguous topic)
       │
       ▼
Coordinator collects ambiguities
       │
       ▼
Calls `ask_operator` MCP tool ──→ Telegram message to operator
       │
       ▼
Blocks waiting for reply (up to 10 min)
       │
       ▼
Operator replies with clarification
       │
       ▼
Coordinator injects clarification into Revised Proposal → Round N+1
```

If the operator replies **"abort"** or the tool times out, the standard `rejection.md` is written.

### Architecture

| Component | Path | Role |
|-----------|------|------|
| MCP Server (.NET 9) | [`src/mcp-telegram-ask/`](src/mcp-telegram-ask/) | Exposes `ask_operator` tool via MCP stdio transport. Sends question to Telegram, long-polls for reply. |
| MCP registration | [`council-models/hub-and-spoke-console/.mcp.json`](council-models/hub-and-spoke-console/.mcp.json) | Registers `telegram-ask` MCP server. Claude CLI loads this automatically from the council model's working directory. |
| Coordinator prompt | [`council-models/hub-and-spoke-console/agents/coordinator.md`](council-models/hub-and-spoke-console/agents/coordinator.md) | Step 2b instructs the Coordinator to call `ask_operator` on REJECT. |
| Protocol rules | [`council-models/hub-and-spoke-console/CLAUDE.md`](council-models/hub-and-spoke-console/CLAUDE.md) | Consensus Rules, Escalation Rules, and Coordinator Responsibilities updated for Telegram flow. |

### Prerequisites

1. **.NET 9 SDK** — the MCP server is a .NET console app
2. **Telegram account** — you will create a bot and a private chat with it
3. **Environment variables** (set after completing the Telegram setup below):

| Variable | Description |
|----------|-------------|
| `TELEGRAM_BOT_TOKEN` | Bot token from BotFather (e.g. `7123456789:AAF1x...`) |
| `TELEGRAM_CHAT_ID` | Numeric ID of the chat where the bot sends messages |

### Telegram setup (step-by-step)

#### 1. Create the bot

1. Open Telegram and search for **@BotFather** (or open [t.me/BotFather](https://t.me/BotFather))
2. Send `/newbot`
3. Choose a **display name** (e.g. `Council Operator`)
4. Choose a **username** ending in `bot` (e.g. `council_operator_bot`)
5. BotFather replies with a token like `7123456789:AAF1xYz...` — this is your **`TELEGRAM_BOT_TOKEN`**

#### 2. Start a conversation with your bot

1. Open the link BotFather gave you (e.g. `t.me/council_operator_bot`) or search for your bot's username in Telegram
2. Press **Start** (or send `/start`) — this creates a private chat between you and the bot
3. Send any message (e.g. `hello`) — this is necessary so `getUpdates` returns your chat ID

#### 3. Get your Chat ID

Run this command (replace `<TOKEN>` with the bot token from step 1):

```powershell
curl "https://api.telegram.org/bot<TOKEN>/getUpdates"
```

In the JSON response, find:
```json
"chat": {
  "id": 123456789,
  "first_name": "Your Name",
  "type": "private"
}
```

The `id` value (e.g. `123456789`) is your **`TELEGRAM_CHAT_ID`**.

> **Tip:** If the response is `{"ok":true,"result":[]}`, send another message to the bot and retry.

#### 4. (Optional) Send a test message

Verify everything works:

```powershell
curl -X POST "https://api.telegram.org/bot<TOKEN>/sendMessage" `
  -H "Content-Type: application/json" `
  -d '{"chat_id": "<CHAT_ID>", "text": "Council bot connected!"}'
```

You should receive the message in Telegram.

### Project setup

```powershell
# 1. Set environment variables (add to your .env or shell profile)
$env:TELEGRAM_BOT_TOKEN = "7123456789:AAF1xYz..."
$env:TELEGRAM_CHAT_ID   = "123456789"

# 2. Verify the MCP server builds
cd council-console/src/mcp-telegram-ask
dotnet build

# 3. (Optional) Test standalone
dotnet run
# The server starts in stdio mode — it will wait for MCP JSON-RPC input.
# Press Ctrl+C to stop.
```

No changes to the .NET console server, the Node shim, or the Claude launcher are needed — Claude CLI discovers the MCP server from `.mcp.json` in the council model directory.

### What happens during a council run

1. You launch a council from the Console UI (port 3003) as usual
2. If 2+ teammates vote **REJECT**, you receive a Telegram message like:

   > ⚠️ Council REJECT — Round 1
   >
   > The council cannot proceed because the topic is ambiguous:
   >
   > 1. Data type not specified — What data type should the new field use?
   > 2. UI placement unclear — Should it appear in the form or the detail view?
   >
   > Please reply with the clarifications, or type "abort" to stop the council.

3. **Reply directly** in Telegram with your clarifications (e.g. `DateTime field, add it to both form and detail view`)
4. The Coordinator injects your reply into a Revised Proposal and the council continues to Round 2
5. If you reply **"abort"** (or don't reply within 10 minutes), the council writes `rejection.md` as usual

### Disabling

To run councils without Telegram clarification, either:
- Remove or rename `council-models/hub-and-spoke-console/.mcp.json`
- Or unset the `TELEGRAM_BOT_TOKEN` env var

The Coordinator prompt includes a fallback: if the `ask_operator` tool is unavailable, it writes `rejection.md` as in the standard protocol.

## Docker

A Dockerfile for the log viewer lives under [`src/log-viewer/`](src/log-viewer/). Build context and compose files depend on your deployment layout; keep **COPY**/mount paths inside `council-console/` unless your platform requires a parent context.
