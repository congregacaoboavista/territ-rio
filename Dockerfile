# syntax=docker/dockerfile:1
# Imagem "congregacao-boa-vista": front React compilado + API .NET num único processo.

# ---------- 1. Front (React + Vite) ----------
FROM node:24-alpine AS front
WORKDIR /front
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY frontend/ ./
RUN npm run build

# ---------- 2. Back-end (.NET 10) ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Restaura primeiro só com os .csproj, para o Docker reaproveitar o cache.
COPY backend/Territorios.slnx ./
COPY backend/src/Territorios.Api/Territorios.Api.csproj src/Territorios.Api/
COPY backend/src/Territorios.Application/Territorios.Application.csproj src/Territorios.Application/
COPY backend/src/Territorios.Core/Territorios.Core.csproj src/Territorios.Core/
COPY backend/src/Territorios.Infrastructure/Territorios.Infrastructure.csproj src/Territorios.Infrastructure/
COPY backend/src/Territorios.Shared/Territorios.Shared.csproj src/Territorios.Shared/
COPY backend/tools/Territorios.Importador/Territorios.Importador.csproj tools/Territorios.Importador/
RUN dotnet restore src/Territorios.Api/Territorios.Api.csproj \
 && dotnet restore tools/Territorios.Importador/Territorios.Importador.csproj
COPY backend/src/ src/
COPY backend/tools/ tools/
RUN dotnet publish src/Territorios.Api/Territorios.Api.csproj -c Release --no-restore -o /publicado/api \
 && dotnet publish tools/Territorios.Importador/Territorios.Importador.csproj -c Release --no-restore -o /publicado/importador

# ---------- 3. Importador (uso único: docker compose --profile importar) ----------
# Mesma base do site: as camadas são compartilhadas e não ocupam espaço extra.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS importador
WORKDIR /app
COPY --from=build /publicado/importador ./
USER app
ENTRYPOINT ["dotnet", "Territorios.Importador.dll"]

# ---------- 4. Site (padrão) ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS app
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    DataProtection__Diretorio=/dados/chaves
COPY --from=build /publicado/api ./
COPY --from=front /front/dist ./wwwroot
# Pasta das chaves do cookie de sessão (volume), gravável pelo usuário sem privilégios.
RUN mkdir -p /dados/chaves && chown -R app:app /dados
USER app
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s --start-period=20s --retries=3 \
  CMD ["dotnet", "Territorios.Api.dll", "--verificar-saude"]
ENTRYPOINT ["dotnet", "Territorios.Api.dll"]
