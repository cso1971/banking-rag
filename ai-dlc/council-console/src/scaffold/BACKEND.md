# Council Console — Backend API (per .NET)

Questo documento è la mappa degli **endpoint che la UI si aspetta dal backend .NET**. Tutti i contratti sono definiti e validati in `src/lib/api/contracts.ts` (zod) — usali come riferimento single-source-of-truth.

Le convenzioni:
- JSON REST, camelCase.
- Autenticazione: stesso meccanismo già in uso (non imposto nulla).
- Date: ISO 8601 UTC (string).
- Stream live: **SSE** (`Content-Type: text/event-stream`).
- Tutti gli `id` sono stringhe opache (`run_1024`, `agent_architect`, ecc.).

---

## 1 · Runs

### `POST /api/runs` — avvia un council
**Request**
```json
{
  "topic": "string (required, 1..4000)",
  "modelId": "hub-spoke",
  "claudeModel": "sonnet-4.5 | opus-4.1 | haiku-4.5",
  "maxRounds": 3
}
```
**Response 201** `Run` (stato `running`, `rounds[0].state=active`).

### `GET /api/runs` — lista paginata
Query: `?outcome=decision|rejection|escalation|running&modelId=&q=&limit=50&cursor=`
**Response** `{ items: RunSummary[], nextCursor?: string }`.

### `GET /api/runs/active` — scorciatoia per la Dashboard
**Response** `RunSummary[]` (solo `outcome=running`).

### `GET /api/runs/{id}` — dettaglio run
**Response** `Run` (include `rounds`, `artifacts`, `durationMs`, `startedAt`, `endedAt`).

### `POST /api/runs/{id}/cancel` — stop hard
**Response 200** `Run` con `outcome=cancelled`.

### `GET /api/runs/{id}/events` — **stream live (SSE)**
Header: `Accept: text/event-stream`.
Ogni evento è un `LiveEvent` serializzato. Tipi di evento (`event:` SSE):

| Evento SSE | Payload | Note |
|---|---|---|
| `status`   | `{ agentId, text, t }` | "Scoping the topic…", "Yielding to…" |
| `thought`  | `{ agentId, text, t }` | inner monologue |
| `message`  | `{ agentId, text, t }` | contributo pubblico |
| `tool`     | `{ agentId, toolKind: "read"\|"write"\|"exec", target, t }` | |
| `round`    | `{ n, state: "active"\|"done", label, outcome? }` | avanzamento rounds |
| `speaker`  | `{ agentId }` | cambio di turno |
| `outcome`  | `{ kind: "decision"\|"rejection"\|"escalation", summary, artifactId? }` | chiusura |
| `heartbeat`| `{}` | ogni 15s, tieni viva la connessione |
| `done`     | `{}` | il server chiude il flusso |

La UI (`src/lib/hooks/useLiveRun.ts`) si riconnette automaticamente con `Last-Event-ID`. **Fornisci un header `id:` su ogni evento e rispetta `Last-Event-ID`** per permettere resume senza duplicati.

---

## 2 · Models & Agents

### `GET /api/models`
**Response** `Model[]` — i tuoi pattern YAML esposti come risorse HTTP. Ogni `Model` include `pattern`, `agents: string[]`, `outcomes`, `configPath`, `runs` (count), `group`.

### `GET /api/models/{id}` — dettaglio
Utile per la schermata Models con la colonna di destra.

### `GET /api/agents`
**Response** `Agent[]` con `shape`, `color`, `role`, `skills`, `prompt`, `stats {runs, avgRounds, decisionRate}`.

### `GET /api/agents/{id}` — dettaglio + sparkline
Query opzionale `?history=12` → ritorna `Agent & { recent: number[] }` con gli ultimi N punti (decision rate normalizzato per run, 0..1).

---

## 3 · Artifacts

### `GET /api/artifacts` — lista
Query: `?runId=&kind=decision|rejection|escalation|round&q=`.
**Response** `Artifact[]` con `name`, `path`, `kind`, `runId`, `topic`, `size`, `time`.

### `GET /api/artifacts/{id}` — dettaglio con body
**Response** `Artifact & { body: string /* markdown */ }`.

### `GET /api/artifacts/{id}/raw` — stream markdown grezzo
`Content-Type: text/markdown`. Usato per il pulsante "Download".

---

## 4 · Telegram

### `GET /api/telegram/status`
**Response** `{ connected: boolean, botHandle?: string, deliveriesToday: number, activeChannels: number }`.

### `GET /api/telegram/channels`
**Response** `Channel[]` con `name`, `purpose`, `state: "live"|"paused"`, `triggers: string[]`, `subscribers`, `lastDelivery`.

### `POST /api/telegram/channels` — crea
Body: `{ name, purpose, triggers: string[] }`.

### `PATCH /api/telegram/channels/{name}` — update triggers/state
Body: `Partial<Channel>`.

### `GET /api/telegram/channels/{name}/deliveries`
**Response** `Delivery[]` con `when`, `what`, `outcome`.

---

## 5 · Workspace & Stats

### `GET /api/workspace/settings`
**Response** `WorkspaceSettings` — defaults composer (claudeModel, councilModel, maxRounds, autoPostTelegram), paths (councilsDir, artifactsDir), flags (redactSecrets, reduceMotion), theme/density.

### `PATCH /api/workspace/settings`
Body: `Partial<WorkspaceSettings>`.

### `GET /api/stats/overview`
Usato dalle 4 card della Dashboard.
**Response**
```json
{
  "runsThisWeek": { "value": 12, "delta": "+3" },
  "decisionRate": { "value": 0.71, "of": 34 },
  "avgRounds": { "value": 2.8, "p95": 4 },
  "medianTimeToOutcomeMs": { "value": 432000, "deltaMs": -40000 }
}
```

---

## 6 · Errori & Convenzioni

- 400 `{ code, message, field? }` su validazione.
- 404 `{ code: "not_found", message }`.
- 409 `{ code: "conflict", message }` se tenti di cancellare un run già chiuso.
- 429 con header `Retry-After`.
- 500 `{ code: "internal", correlationId }`.

---

## 7 · Priorità di implementazione suggerita

1. **`GET /api/runs`, `GET /api/runs/{id}`, `GET /api/runs/{id}/events`** — sbloccano Dashboard, History e Run Live.
2. **`GET /api/models`, `GET /api/agents`** — sbloccano New Run + Models + Agents.
3. **`POST /api/runs` + `POST /api/runs/{id}/cancel`** — sblocca il flusso di avvio.
4. **`GET /api/artifacts*`** — sblocca la schermata Artifacts.
5. **`GET /api/stats/overview`** — card dashboard.
6. **`/api/telegram/*`** — integrazione canali.
7. **`/api/workspace/*`** — settings.

Fino a che un endpoint non è pronto, la UI continua a funzionare via `VITE_API_MODE=mock` (dati di `src/lib/api/mock.ts`).
