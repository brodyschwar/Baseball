# syntax=docker/dockerfile:1.7
# ─────────────────────────────────────────────────────────────────────────────
# ImportService Dockerfile
#
# Multi-stage build:
#   1. `build`   — restores and publishes the service.
#   2. `runtime` — minimal ASP.NET runtime image, non-root user, HTTP on 8080.
#
# Build context MUST be the repo root.
# ─────────────────────────────────────────────────────────────────────────────

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY nuget.config ./
COPY ImportService/ImportService.csproj ImportService/
RUN dotnet restore ImportService/ImportService.csproj

COPY ImportService/ ImportService/
RUN dotnet publish ImportService/ImportService.csproj \
        -c Release \
        -o /app/publish \
        --no-restore \
        /p:UseAppHost=false

# ─────────────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

USER $APP_UID

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

COPY --from=build /app/publish ./

ENTRYPOINT ["dotnet", "ImportService.dll"]
