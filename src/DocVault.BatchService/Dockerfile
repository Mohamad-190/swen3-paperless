FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/DocVault.BatchService/DocVault.BatchService.csproj src/DocVault.BatchService/
COPY src/DocVault.Core/DocVault.Core.csproj                 src/DocVault.Core/
RUN dotnet restore src/DocVault.BatchService/DocVault.BatchService.csproj

COPY src/ src/
RUN dotnet publish src/DocVault.BatchService/DocVault.BatchService.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /app/publish .
# Kein USER: der Container muss in die eingebundenen Host-Ordner batch/ schreiben koennen.
ENTRYPOINT ["dotnet", "DocVault.BatchService.dll"]
