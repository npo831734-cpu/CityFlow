# ── ETAPA 1: Compilar la aplicación ──────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar solo el .csproj primero para aprovechar el caché de capas de Docker
COPY CityFlow/CityFlow.csproj CityFlow/
RUN dotnet restore CityFlow/CityFlow.csproj

# Copiar el resto del código y publicar en modo Release
COPY . .
RUN dotnet publish CityFlow/CityFlow.csproj -c Release -o /app/publish

# ── ETAPA 2: Imagen final (solo runtime, más liviana) ─────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

COPY --from=build /app/publish .

EXPOSE 8080

ENTRYPOINT ["dotnet", "CityFlow.dll"]
