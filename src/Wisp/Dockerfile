# syntax=docker/dockerfile:1
ARG DOTNET_VERSION=11.0
ARG NODE_VERSION=26

FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_VERSION} AS base
RUN apt-get update \
    && apt-get install --yes --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM --platform=$BUILDPLATFORM node:${NODE_VERSION}-slim AS dashboard
WORKDIR /src
COPY src/Wisp.Dashboard/package.json src/Wisp.Dashboard/pnpm-lock.yaml src/Wisp.Dashboard/pnpm-workspace.yaml ./
RUN --mount=type=cache,id=npm,target=/root/.npm \
    npm install --global "$(node -p "require('./package.json').packageManager.split('+')[0]")"
RUN --mount=type=cache,id=pnpm-store,target=/pnpm/store \
    pnpm install --frozen-lockfile --store-dir /pnpm/store
COPY src/Wisp.Dashboard/ ./
RUN pnpm build

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:${DOTNET_VERSION} AS build
ARG TARGETARCH
ENV DOTNET_NOLOGO=1 \
    DOTNET_CLI_TELEMETRY_OPTOUT=1
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY --parents src/*/*.csproj src/libs/*/*.csproj ./

RUN dotnet restore src/Wisp/Wisp.csproj -a $TARGETARCH

COPY .editorconfig ./
COPY --exclude=Wisp.Dashboard src/ src/
ARG BUILD_CONFIGURATION=Release
ARG VERSION=0.0.0-dev
RUN dotnet publish src/Wisp/Wisp.csproj -c $BUILD_CONFIGURATION -a $TARGETARCH --no-restore \
    -o /app/publish -p:UseAppHost=false -p:Version=$VERSION


FROM base AS final
COPY --link --from=build /app/publish ./
COPY --link --from=dashboard /src/build ./wwwroot

HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --start-interval=5s --retries=3 \
    CMD curl --fail --silent --show-error --output /dev/null \
        "http://localhost:${ASPNETCORE_HTTP_PORTS:-8080}/readyz" || exit 1

ENTRYPOINT ["dotnet", "Wisp.dll"]
