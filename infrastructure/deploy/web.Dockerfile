# admin-web: build the Vite SPA, serve it with nginx. Build context: Client/ (npm workspace root).
FROM node:20-alpine AS build
WORKDIR /client
COPY package.json package-lock.json ./
COPY apps/admin-web/package.json apps/admin-web/
RUN npm ci --no-audit --no-fund
COPY apps/admin-web apps/admin-web
# Same-origin API base: the edge nginx forwards /api/ to the YARP gateway (overrides the committed .env).
ARG VITE_API_URL=/api/v1
ENV VITE_API_URL=${VITE_API_URL}
RUN npm run build --workspace apps/admin-web

FROM nginx:1.27-alpine
COPY --from=build /client/apps/admin-web/dist /usr/share/nginx/html
EXPOSE 8080 8443
