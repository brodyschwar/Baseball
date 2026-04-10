# syntax=docker/dockerfile:1.7
# ─────────────────────────────────────────────────────────────────────────────
# SeasonService Dockerfile
#
# Multi-stage build:
#   1. `build`     — restores against the private GitHub Packages NuGet feed
#                    (Baseball.Contracts.Season, Baseball.Messaging) and
#                    publishes a self-contained framework-dependent app.
#   2. `runtime`   — minimal ASP.NET runtime image, non-root user, gRPC over
#                    HTTP/2 cleartext on port 8080.
#
# Build context MUST be the repo root (so the build can see nuget.config and
# the .csproj). docker-compose.yml at the repo root sets this correctly.
#
# Required build secret:
#   GITHUB_TOKEN — read:packages PAT for nuget.pkg.github.com.
#                  Pass via:  --secret id=github_token,env=GITHUB_TOKEN
# ─────────────────────────────────────────────────────────────────────────────

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy nuget.config first so the restore layer can see the GitHub feed.
COPY nuget.config ./

# Project file alone — restore layer is cached unless dependencies change.
COPY SeasonService/SeasonService.csproj SeasonService/

# Restore. The PAT is mounted as a build secret and exported into the env so
# the %GITHUB_TOKEN% interpolation in nuget.config resolves. The secret never
# lands in an image layer.
RUN --mount=type=secret,id=github_token,required=true \
    GITHUB_TOKEN="$(cat /run/secrets/github_token)" \
    dotnet restore SeasonService/SeasonService.csproj

# Now copy the rest of the project and publish.
COPY SeasonService/ SeasonService/
RUN dotnet publish SeasonService/SeasonService.csproj \
        -c Release \
        -o /app/publish \
        --no-restore \
        /p:UseAppHost=false

# ─────────────────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Npgsql probes for libgssapi_krb5.so.2 at startup; install it so the warning
# (and potential load failure) does not appear in logs.
RUN apt-get update \
 && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
 && rm -rf /var/lib/apt/lists/*

# Run as the built-in non-root user shipped with the aspnet image.
USER $APP_UID

# Kestrel listens on 8080 inside the container; gRPC requires HTTP/2.
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DOTNET_RUNNING_IN_CONTAINER=true

EXPOSE 8080

COPY --from=build /app/publish ./

ENTRYPOINT ["dotnet", "SeasonService.dll"]
