# Instructions

- Following Playwright test failed.
- Explain why, be concise, respect Playwright best practices.
- Provide a snippet of code with the fix, if possible.

# Test info

- Name: smoke.spec.ts >> agents screen shows roster and detail
- Location: e2e\smoke.spec.ts:35:1

# Error details

```
Error: expect(locator).toBeVisible() failed

Locator: getByText(/system prompt/i)
Expected: visible
Error: strict mode violation: getByText(/system prompt/i) resolved to 2 elements:
    1) <p class="page-lede">Each agent is a specialist with its own system pr…</p> aka getByText('Each agent is a specialist')
    2) <div class="detail-label mono">System prompt</div> aka getByText('System prompt', { exact: true })

Call log:
  - Expect "toBeVisible" with timeout 5000ms
  - waiting for getByText(/system prompt/i)

```

# Page snapshot

```yaml
- generic [ref=e3]:
  - complementary [ref=e4]:
    - generic [ref=e5]:
      - img [ref=e7]
      - generic [ref=e13]:
        - generic [ref=e14]: Council
        - generic [ref=e15]: v2.4.0
    - link "New Run ⌘N" [ref=e16] [cursor=pointer]:
      - /url: /new
      - img [ref=e17]
      - text: New Run
      - generic [ref=e19]: ⌘N
    - navigation [ref=e20]:
      - link "Dashboard" [ref=e21] [cursor=pointer]:
        - /url: /dashboard
        - img [ref=e22]
        - generic [ref=e24]: Dashboard
      - link "New Run" [ref=e25] [cursor=pointer]:
        - /url: /new
        - img [ref=e26]
        - generic [ref=e28]: New Run
      - link "Active Runs 2" [ref=e29] [cursor=pointer]:
        - /url: /runs
        - img [ref=e30]
        - generic [ref=e32]: Active Runs
        - generic [ref=e33]: "2"
      - link "History" [ref=e34] [cursor=pointer]:
        - /url: /history
        - img [ref=e35]
        - generic [ref=e39]: History
      - link "Council Models" [ref=e40] [cursor=pointer]:
        - /url: /models
        - img [ref=e41]
        - generic [ref=e46]: Council Models
      - link "Agents" [ref=e47] [cursor=pointer]:
        - /url: /agents
        - img [ref=e48]
        - generic [ref=e53]: Agents
      - link "Artifacts" [ref=e54] [cursor=pointer]:
        - /url: /artifacts
        - img [ref=e55]
        - generic [ref=e58]: Artifacts
      - link "Telegram" [ref=e59] [cursor=pointer]:
        - /url: /telegram
        - img [ref=e60]
        - generic [ref=e63]: Telegram
      - link "Settings" [ref=e64] [cursor=pointer]:
        - /url: /settings
        - img [ref=e65]
        - generic [ref=e68]: Settings
    - generic [ref=e72]:
      - generic [ref=e73]: Acme · prod
      - generic [ref=e74]: 12 runs
  - generic [ref=e75]:
    - banner [ref=e76]:
      - generic [ref=e77]:
        - img [ref=e78]
        - textbox "Search runs, topics, agents, artifacts…" [ref=e81]
        - generic [ref=e82]: ⌘K
      - generic [ref=e83]:
        - button "Notifications" [ref=e84] [cursor=pointer]:
          - img [ref=e85]
        - button "Docs" [ref=e88] [cursor=pointer]:
          - img [ref=e89]
        - generic [ref=e92]:
          - generic [ref=e93]: SF
          - generic [ref=e94]: simone
    - generic [ref=e96]:
      - generic [ref=e97]:
        - generic [ref=e98]:
          - generic [ref=e99]: Roster
          - heading "Agents" [level=1] [ref=e100]
          - paragraph [ref=e101]: Each agent is a specialist with its own system prompt, skill profile, and history.
        - button "New agent" [ref=e103] [cursor=pointer]:
          - img [ref=e104]
          - text: New agent
      - generic [ref=e106]:
        - generic [ref=e107]:
          - button "Coordinator Orchestrates rounds, sets agenda, enforces decision protocol 127 runs 71% decision" [ref=e108] [cursor=pointer]:
            - img [ref=e110]
            - generic [ref=e112]: Coordinator
            - generic [ref=e113]: Orchestrates rounds, sets agenda, enforces decision protocol
            - generic [ref=e114]:
              - generic [ref=e115]: 127 runs
              - generic [ref=e116]: 71% decision
          - button "Product Analyst User impact, metrics, market framing and risk modeling 127 runs 64% decision" [ref=e117] [cursor=pointer]:
            - img [ref=e119]
            - generic [ref=e121]: Product Analyst
            - generic [ref=e122]: User impact, metrics, market framing and risk modeling
            - generic [ref=e123]:
              - generic [ref=e124]: 127 runs
              - generic [ref=e125]: 64% decision
          - button "Architect System design, tradeoffs, boundaries, failure modes 113 runs 58% decision" [ref=e126] [cursor=pointer]:
            - img [ref=e128]
            - generic [ref=e130]: Architect
            - generic [ref=e131]: System design, tradeoffs, boundaries, failure modes
            - generic [ref=e132]:
              - generic [ref=e133]: 113 runs
              - generic [ref=e134]: 58% decision
          - button "QA Strategist Testability, edge cases, verifiability, rollout safety 113 runs 52% decision" [ref=e135] [cursor=pointer]:
            - img [ref=e137]
            - generic [ref=e139]: QA Strategist
            - generic [ref=e140]: Testability, edge cases, verifiability, rollout safety
            - generic [ref=e141]:
              - generic [ref=e142]: 113 runs
              - generic [ref=e143]: 52% decision
          - button "Security Lead Threat modeling, auth, data handling, compliance 42 runs 48% decision" [ref=e144] [cursor=pointer]:
            - img [ref=e146]
            - generic [ref=e148]: Security Lead
            - generic [ref=e149]: Threat modeling, auth, data handling, compliance
            - generic [ref=e150]:
              - generic [ref=e151]: 42 runs
              - generic [ref=e152]: 48% decision
          - button "DX Engineer Developer experience, tooling surfaces, ergonomics 36 runs 66% decision" [ref=e153] [cursor=pointer]:
            - img [ref=e155]
            - generic [ref=e159]: DX Engineer
            - generic [ref=e160]: Developer experience, tooling surfaces, ergonomics
            - generic [ref=e161]:
              - generic [ref=e162]: 36 runs
              - generic [ref=e163]: 66% decision
        - generic [ref=e164]:
          - generic [ref=e165]:
            - img [ref=e167]
            - generic [ref=e169]:
              - generic [ref=e170]: Coordinator
              - generic [ref=e171]: CO · agent/coordinator
          - generic [ref=e172]:
            - generic [ref=e173]: Role
            - generic [ref=e174]: Orchestrates rounds, sets agenda, enforces decision protocol
          - generic [ref=e175]:
            - generic [ref=e176]: System prompt
            - generic [ref=e177]: You are the Coordinator of a technical council. Scope the topic, invite speakers, synthesize, drive to decision.
          - generic [ref=e178]:
            - generic [ref=e179]: Instances
            - group [ref=e180]:
              - generic "2 instances across council models" [ref=e181] [cursor=pointer]
          - generic [ref=e182]:
            - generic [ref=e183]: Skills
            - generic [ref=e184]:
              - generic [ref=e185]: orchestration
              - generic [ref=e186]: synthesis
              - generic [ref=e187]: agenda-setting
              - generic [ref=e188]: consensus
          - generic [ref=e190]: Last 12 runs
          - generic [ref=e204]:
            - generic [ref=e205]: Statistics
            - generic [ref=e206]:
              - generic [ref=e207]:
                - generic [ref=e208]: RUNS
                - generic [ref=e209]: "127"
              - generic [ref=e210]:
                - generic [ref=e211]: AVG ROUNDS
                - generic [ref=e212]: "2.8"
              - generic [ref=e213]:
                - generic [ref=e214]: DECISION
                - generic [ref=e215]: 71%
```

# Test source

```ts
  1  | import { test, expect } from "@playwright/test";
  2  | 
  3  | test("dashboard loads with stats", async ({ page }) => {
  4  |   await page.goto("/");
  5  |   await expect(page.getByRole("heading", { name: /good morning/i })).toBeVisible();
  6  |   await expect(page.getByText("Active now")).toBeVisible();
  7  | });
  8  | 
  9  | test("nav: open new run composer", async ({ page }) => {
  10 |   await page.goto("/");
  11 |   await page.getByRole("link", { name: /new run/i }).first().click();
  12 |   await expect(page.getByRole("heading", { name: /what should the council decide/i })).toBeVisible();
  13 | });
  14 | 
  15 | test("new run disabled without topic, enabled with topic", async ({ page }) => {
  16 |   await page.goto("/new");
  17 |   const start = page.getByRole("button", { name: /start run/i });
  18 |   await expect(start).toBeDisabled();
  19 |   await page.getByPlaceholder(/migrate event bus/i).fill("Test topic for e2e");
  20 |   await expect(start).toBeEnabled();
  21 | });
  22 | 
  23 | test("history filters by outcome", async ({ page }) => {
  24 |   await page.goto("/history");
  25 |   await expect(page.getByRole("heading", { name: /run history/i })).toBeVisible();
  26 |   await page.getByRole("button", { name: /^decision/i }).click();
  27 | });
  28 | 
  29 | test("models screen lists groups", async ({ page }) => {
  30 |   await page.goto("/models");
  31 |   await expect(page.getByText("Foundational")).toBeVisible();
  32 |   await expect(page.getByText("Exploratory")).toBeVisible();
  33 | });
  34 | 
  35 | test("agents screen shows roster and detail", async ({ page }) => {
  36 |   await page.goto("/agents");
  37 |   await expect(page.getByText("Coordinator").first()).toBeVisible();
> 38 |   await expect(page.getByText(/system prompt/i)).toBeVisible();
     |                                                  ^ Error: expect(locator).toBeVisible() failed
  39 | });
  40 | 
  41 | test("artifacts screen shows list and body", async ({ page }) => {
  42 |   await page.goto("/artifacts");
  43 |   await expect(page.getByRole("heading", { name: /artifacts/i })).toBeVisible();
  44 |   await expect(page.locator(".viewer-pre")).toBeVisible();
  45 | });
  46 | 
  47 | test("telegram screen shows connection status", async ({ page }) => {
  48 |   await page.goto("/telegram");
  49 |   await expect(page.getByText(/mcp-telegram/i)).toBeVisible();
  50 | });
  51 | 
```