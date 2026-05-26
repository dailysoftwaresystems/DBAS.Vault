# PR test-runner image for DBAS.Vault.
# Built by the DSS.DevOps dotnet-app-pr.yml reusable (tagged dbas-pr-image),
# then run as the `dbas.vault.pr-test` compose service. Unlike a build-time
# `RUN dotnet test`, tests run at *container start* so the PR pipeline can
# capture the result via `docker compose up --exit-code-from`.
# Build context is the repository root (docker-context: .).
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /app
COPY . ./src
RUN dotnet restore /app/src/DBAS.Vault.Test/DBAS.Vault.Test.csproj
RUN dotnet build /app/src/DBAS.Vault.Test/DBAS.Vault.Test.csproj --configuration Release --no-restore

# Test connection settings come from the compose `environment:` block at
# runtime and override the defaults baked into testsettings.json.
ENTRYPOINT ["dotnet", "test", "/app/src/DBAS.Vault.Test/DBAS.Vault.Test.csproj", "--configuration", "Release", "--no-build"]
