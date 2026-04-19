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

# Restore. The PAT is mounted as a build secret and exported into the env so
# the %GITHUB_TOKEN% interpolation in nuget.config resolves. The secret never
# lands in an image layer.
RUN --mount=type=secret,id=github_token,required=true \
    GITHUB_TOKEN="$(cat /run/secrets/github_token)" \
    dotnet restore ImportService/ImportService.csproj

COPY ImportService/ ImportService/
RUN dotnet publish ImportService/ImportService.csproj \
        -c Release \
        -o /app/publish \
        --no-restore \
        /p:UseAppHost=false

# ─────────────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# gRPC's native library loader looks for libgssapi_krb5.so.2 (Kerberos/GSSAPI).
# We don't use Kerberos auth but installing the package silences the startup warning.
RUN apt-get update && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

USER $APP_UID

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

COPY --from=build /app/publish ./

ENTRYPOINT ["dotnet", "ImportService.dll"]
