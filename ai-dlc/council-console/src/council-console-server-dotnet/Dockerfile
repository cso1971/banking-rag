# Multi-stage Dockerfile for .NET council-console-server
# Build context: monorepo root (ai-dlc)
# Requires: .NET 9 runtime + Node.js 22 for claude-shim subprocess

# Stage 0: Build React SPA (log-viewer)
FROM node:22-alpine AS spa-build
WORKDIR /spa
COPY council-console/src/log-viewer/package.json ./
RUN corepack enable && corepack prepare pnpm@latest --activate \
    && pnpm install --no-frozen-lockfile
COPY council-console/src/log-viewer/ ./
# Empty VITE_WEBHOOK_URL = same-origin (port 8002)
ENV VITE_WEBHOOK_URL=""
RUN pnpm build
# Produces /spa/dist/index.html and /spa/dist/assets/

# Stage 1: Build
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build

WORKDIR /src

# Copy project file and restore dependencies
COPY council-console/src/council-console-server-dotnet/CouncilConsoleServer.csproj .
RUN dotnet restore

# Copy source code and build
COPY council-console/src/council-console-server-dotnet/ .
RUN dotnet publish -c Release -o /app/publish

# Stage 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime

# Install system dependencies: git (Claude Code detection), curl (health checks), ca-certificates
RUN apt-get update && \
    apt-get install -y --no-install-recommends git curl ca-certificates && \
    apt-get clean && rm -rf /var/lib/apt/lists/*

# Install Node.js 22 via NodeSource
RUN curl -fsSL https://deb.nodesource.com/setup_22.x | bash - && \
    apt-get install -y --no-install-recommends nodejs && \
    apt-get clean && rm -rf /var/lib/apt/lists/*

# Install Claude Code CLI and tsx globally (tsx needed for claude-shim.js to import .ts files)
RUN npm install -g @anthropic-ai/claude-code tsx

# Create non-root user (Claude CLI requires non-root for --dangerously-skip-permissions)
RUN useradd -m claude

WORKDIR /app

# Copy published .NET application
COPY --from=build /app/publish .

# Copy built SPA from spa-build stage
COPY --from=spa-build /spa/dist ./wwwroot

# Copy claude-shim.js and shared modules (needed by claude-shim.js)
COPY council-console/src/shared ./src/shared/

# Copy council-models directory
COPY council-console/council-models ./council-models/

# Set COUNCIL_CONSOLE_ROOT environment variable
ENV COUNCIL_CONSOLE_ROOT=/app

# Change ownership to claude user
RUN chown -R claude:claude /app

# Switch to non-root user
USER claude

EXPOSE 8002

ENTRYPOINT ["dotnet", "CouncilConsoleServer.dll"]
