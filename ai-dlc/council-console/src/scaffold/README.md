# Council Console — Scaffold

Production-ready scaffold di Council Console: **React + Vite + TypeScript**, UI pronta con dati mock, contratti API validati con **zod**, adapter swappabile mock↔HTTP/SSE, Playwright per gli e2e. Il backend di riferimento è il tuo .NET attuale — vedi [`BACKEND.md`](./BACKEND.md) per la mappa degli endpoint nuovi da esporre.

## Quickstart

```bash
pnpm install         # o npm / yarn
pnpm dev             # http://localhost:5173
pnpm build           # dist/
pnpm test:e2e        # playwright
```

## Struttura

```
scaffold/
├─ package.json
├─ vite.config.ts
├─ tsconfig.json
├─ index.html
├─ playwright.config.ts
├─ BACKEND.md                    ← endpoint .NET da aggiungere
├─ public/
├─ e2e/
│  └─ smoke.spec.ts
└─ src/
   ├─ main.tsx
   ├─ App.tsx
   ├─ router.tsx
   ├─ styles/
   │  └─ globals.css
   ├─ lib/
   │  ├─ api/
   │  │  ├─ contracts.ts         ← zod schemas (Run, Agent, Model, Artifact, Channel, Event)
   │  │  ├─ types.ts             ← tipi inferiti da zod
   │  │  ├─ client.ts            ← fetch+sse client (HTTP real)
   │  │  ├─ mock.ts              ← adapter mock (quello che usa il prototipo)
   │  │  └─ index.ts             ← export `api` commutato da VITE_API_MODE
   │  ├─ hooks/
   │  │  ├─ useRuns.ts
   │  │  ├─ useLiveRun.ts        ← wrapper SSE riconnettibile
   │  │  └─ useArtifact.ts
   │  └─ utils/cx.ts
   ├─ features/
   │  ├─ layout/Sidebar.tsx
   │  ├─ layout/Topbar.tsx
   │  ├─ layout/TweaksPanel.tsx
   │  ├─ icons/Icon.tsx
   │  ├─ icons/AgentGlyph.tsx
   │  └─ icons/OutcomePill.tsx
   └─ screens/
      ├─ Dashboard.tsx
      ├─ NewRun.tsx
      ├─ Runs.tsx
      ├─ RunLive.tsx
      ├─ History.tsx
      ├─ Models.tsx
      ├─ Agents.tsx
      ├─ Artifacts.tsx
      ├─ Telegram.tsx
      └─ Settings.tsx
```

## Come commutare mock ↔ backend reale

Variabile d'ambiente letta da Vite:

```bash
# .env.local
VITE_API_MODE=mock                 # default — usa src/lib/api/mock.ts
VITE_API_MODE=http                 # usa src/lib/api/client.ts
VITE_API_BASE_URL=http://localhost:5080   # il tuo .NET
```

Tutti gli screen usano `api` da `src/lib/api/index.ts` — non toccano `fetch` direttamente. Quando accendi `VITE_API_MODE=http` la UI inizia a parlare col backend .NET.

## Contratti

`src/lib/api/contracts.ts` contiene le **zod schemas** single-source-of-truth: `Run`, `RunSummary`, `Agent`, `Model`, `Artifact`, `Channel`, `LiveEvent`. I tipi TS sono inferiti via `z.infer<typeof ...>` e esportati da `types.ts`. Stessi schemi usati per validare le risposte HTTP.

## Testing

```bash
pnpm test:e2e            # playwright con mock — 6 smoke test
pnpm test:e2e:headed     # headed per debug
```

Gli e2e girano sempre in modalità mock (deterministici).

## Cosa manca lato .NET

Vedi [`BACKEND.md`](./BACKEND.md). Riassunto:
- **GET** `/api/runs`, `/api/runs/{id}`, `/api/runs/active`
- **POST** `/api/runs` (avvio) + **POST** `/api/runs/{id}/cancel`
- **GET** `/api/runs/{id}/events` → **SSE** stream
- **GET** `/api/models`, `/api/agents`, `/api/artifacts`, `/api/artifacts/{id}`
- **GET/POST/PATCH** `/api/telegram/channels`
- **GET** `/api/workspace/settings`, **PATCH** `/api/workspace/settings`
- **GET** `/api/stats/overview` (card dashboard)
