FROM node:22-alpine AS build

# Empty = same-origin (e.g. log viewer bundled with or proxied to the console API). For standalone nginx, set to your console server URL (e.g. http://host.docker.internal:8002).
ARG VITE_WEBHOOK_URL=

WORKDIR /app

COPY package.json ./
RUN corepack enable && corepack prepare pnpm@latest --activate \
    && pnpm install --no-frozen-lockfile

COPY . .

ENV VITE_WEBHOOK_URL=$VITE_WEBHOOK_URL
RUN pnpm build

# ── serve ──
FROM nginx:alpine

COPY --from=build /app/dist /usr/share/nginx/html
COPY nginx.conf /etc/nginx/conf.d/default.conf

EXPOSE 3001
CMD ["nginx", "-g", "daemon off;"]
