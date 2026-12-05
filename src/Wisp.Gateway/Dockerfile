FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:11.0@sha256:df45bb838cf806ad4436aac1bf2246187824dd6b87c7c6d08b35238a33a57112 AS build
ARG TARGETARCH
WORKDIR /src

COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/Wisp.Gateway/Wisp.Gateway.csproj src/Wisp.Gateway/
COPY src/libs/Wisp.Discord/Wisp.Discord.csproj src/libs/Wisp.Discord/
COPY src/libs/Wisp.Persistence/Wisp.Persistence.csproj src/libs/Wisp.Persistence/
COPY aspire/Wisp.ServiceDefaults/Wisp.ServiceDefaults.csproj aspire/Wisp.ServiceDefaults/
RUN dotnet restore src/Wisp.Gateway/Wisp.Gateway.csproj --arch $TARGETARCH

COPY src/Wisp.Gateway/ src/Wisp.Gateway/
COPY src/libs/ src/libs/
COPY aspire/Wisp.ServiceDefaults/ aspire/Wisp.ServiceDefaults/
RUN dotnet publish src/Wisp.Gateway/Wisp.Gateway.csproj \
    --configuration Release \
    --arch $TARGETARCH \
    --no-restore \
    --output /app \
    -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:11.0@sha256:529e320c926237e4e65460db697c580d8f83c0c573bb340e6846a7e8d46cb8bf AS final

RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

WORKDIR /app
USER $APP_UID
EXPOSE 8080
COPY --from=build /app .

HEALTHCHECK --interval=30s --timeout=5s --start-period=30s --retries=3 \
    CMD curl -fsS -o /dev/null http://localhost:8080/readyz || exit 1

ENTRYPOINT ["dotnet", "Wisp.Gateway.dll"]
