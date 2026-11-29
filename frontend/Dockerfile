# Multi-stage build: Node builds the Angular app, nginx serves the static files and proxies /api.

FROM node:26-alpine AS build
WORKDIR /app

# Install dependencies first, from the lock file only, so this layer is cached until a dependency changes.
COPY package.json package-lock.json ./
RUN npm ci

COPY . .
RUN npx ng build --configuration production

FROM nginx:stable-alpine AS runtime
COPY nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/dist/expense-tracker-web/browser /usr/share/nginx/html
EXPOSE 80
