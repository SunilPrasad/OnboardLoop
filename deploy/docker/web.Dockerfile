FROM node:22-alpine AS build
WORKDIR /repo
COPY src/App.Web/package.json src/App.Web/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY src/App.Web/ ./
RUN npm run build

FROM nginxinc/nginx-unprivileged:1.30.6-alpine
COPY deploy/docker/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /repo/dist/app-web/browser/ /usr/share/nginx/html/
EXPOSE 8080
