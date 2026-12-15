# syntax=docker/dockerfile:1
# One multi-stage Dockerfile for every TravelHub API and the Gateway.
# Build from the repository root:
#   docker build -f deploy/docker/Dockerfile \
#     --build-arg PROJECT=src/Services/Organization/Organization.Api/Organization.Api.csproj \
#     --build-arg ASSEMBLY=Organization.Api.dll -t travelhub/organization .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG PROJECT
ARG ASSEMBLY
WORKDIR /src

# Restore only needs project files and the central package versions.
COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/ ./src/
RUN dotnet restore "$PROJECT"

COPY . .
RUN dotnet publish "$PROJECT" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
ARG ASSEMBLY
WORKDIR /app

# curl is only for the container health check; remove the apt lists afterwards.
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    ASSEMBLY=${ASSEMBLY}

COPY --from=build /app/publish .

# The aspnet image ships a non-root user with a fixed UID.
USER $APP_UID

EXPOSE 8080

ENTRYPOINT ["sh", "-c", "exec dotnet \"$ASSEMBLY\""]
