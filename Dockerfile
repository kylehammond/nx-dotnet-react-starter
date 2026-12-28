# The app image: the API, which also serves the built web app. With --target migrations: Flyway with our SQL files.
# Base images are pinned; Dependabot moves them forward.

FROM node:24-slim@sha256:57701ab7c5e907b8a28c043c4ae5dad66156fc2016bc05602f07d688cf2c0202 AS web
WORKDIR /src
ENV COREPACK_ENABLE_DOWNLOAD_PROMPT=0
RUN corepack enable
COPY package.json pnpm-lock.yaml pnpm-workspace.yaml .npmrc ./
COPY apps/web/package.json apps/web/
COPY libs/web/api-client/package.json libs/web/api-client/
RUN pnpm install --frozen-lockfile --filter "@starter/web..."
COPY apps/web apps/web
COPY libs/web/api-client libs/web/api-client
COPY tsconfig.base.json ./
RUN pnpm --filter @starter/web exec vite build

FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:20ea3ff66cb468380b277c332b64cf816a385e44179a11f43fbd9385de4b0f60 AS api
WORKDIR /src
COPY .editorconfig global.json Directory.Build.props Directory.Packages.props ./
COPY apps/api/src apps/api/src
COPY libs/api/connectors libs/api/connectors
RUN dotnet publish apps/api/src -c Release -o /out --nologo

# Run this once per release, before starting the new version.
FROM flyway/flyway:13.15.0-alpine@sha256:56ecd1448d433845255ef64c7f467bc549c6ede036dcdd25761e8b1f6598662d AS migrations
COPY libs/api/connectors/postgres/migrations /flyway/sql
ENV FLYWAY_VALIDATE_MIGRATION_NAMING=true
USER 1654
CMD ["migrate"]

# No shell or package manager, and it runs as a non-root user.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled@sha256:b0d2fb5222beaf8dd6501192a8cafbef42a04fcfcc72602ecd4c4e756aacc2fb
WORKDIR /app
COPY --from=api /out .
COPY --from=web /src/apps/web/dist wwwroot
EXPOSE 8080
ENTRYPOINT ["dotnet", "Api.dll"]
