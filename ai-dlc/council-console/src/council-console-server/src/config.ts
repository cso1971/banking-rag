const PORT = Number.parseInt(process.env.PORT ?? "8002", 10);
if (!Number.isFinite(PORT) || PORT < 1) {
  throw new Error(`PORT must be a positive integer, got: ${process.env.PORT}`);
}

const CONSOLE_SERVER_URL = (process.env.CONSOLE_SERVER_URL ?? "http://localhost:8002").replace(/\/$/, "");

export const config = {
  port: PORT,
  consoleServerUrl: CONSOLE_SERVER_URL,
};
