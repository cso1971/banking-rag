import { test, expect } from "@playwright/test";

test("dashboard loads with stats", async ({ page }) => {
  await page.goto("/");
  await expect(page.getByRole("heading", { name: /good morning/i })).toBeVisible();
  await expect(page.getByText("Active now")).toBeVisible();
});

test("nav: open new run composer", async ({ page }) => {
  await page.goto("/");
  await page.getByRole("link", { name: /new run/i }).first().click();
  await expect(page.getByRole("heading", { name: /what should the council decide/i })).toBeVisible();
});

test("new run disabled without topic, enabled with topic", async ({ page }) => {
  await page.goto("/new");
  const start = page.getByRole("button", { name: /start run/i });
  await expect(start).toBeDisabled();
  await page.getByPlaceholder(/migrate event bus/i).fill("Test topic for e2e");
  await expect(start).toBeEnabled();
});

test("history filters by outcome", async ({ page }) => {
  await page.goto("/history");
  await expect(page.getByRole("heading", { name: /run history/i })).toBeVisible();
  await page.getByRole("button", { name: /^decision/i }).click();
});

test("models screen lists groups", async ({ page }) => {
  await page.goto("/models");
  await expect(page.getByText("Foundational")).toBeVisible();
  await expect(page.getByText("Exploratory")).toBeVisible();
});

test("agents screen shows roster and detail", async ({ page }) => {
  await page.goto("/agents");
  await expect(page.getByText("Coordinator").first()).toBeVisible();
  await expect(page.getByText(/system prompt/i)).toBeVisible();
});

test("artifacts screen shows list and body", async ({ page }) => {
  await page.goto("/artifacts");
  await expect(page.getByRole("heading", { name: /artifacts/i })).toBeVisible();
  await expect(page.locator(".viewer-pre")).toBeVisible();
});

test("telegram screen shows connection status", async ({ page }) => {
  await page.goto("/telegram");
  await expect(page.getByText(/mcp-telegram/i)).toBeVisible();
});
