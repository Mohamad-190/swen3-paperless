FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/DocVault.GenAiWorker/DocVault.GenAiWorker.csproj src/DocVault.GenAiWorker/
COPY src/DocVault.Core/DocVault.Core.csproj              src/DocVault.Core/
RUN dotnet restore src/DocVault.GenAiWorker/DocVault.GenAiWorker.csproj

COPY src/ src/
RUN dotnet publish src/DocVault.GenAiWorker/DocVault.GenAiWorker.csproj -c Release -o /app/publish --no-restore

# Worker hat keinen HTTP-Endpunkt -> schlankes Runtime-Image statt aspnet
FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app/publish .
USER $APP_UID
ENTRYPOINT ["dotnet", "DocVault.GenAiWorker.dll"]
