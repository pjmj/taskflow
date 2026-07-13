# syntax=docker/dockerfile:1

# ---- Build stage: compile the Vite SPA ----
FROM node:22-alpine AS build
WORKDIR /app

# Install deps from the lockfile first (cached until package files change).
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
# Production build. .env.production sets VITE_API_URL="" so the app uses relative API URLs,
# which nginx (below) reverse-proxies to the api container.
RUN npm run build

# ---- Runtime stage: nginx serves the static build + proxies the API ----
FROM nginx:alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist /usr/share/nginx/html
EXPOSE 80
