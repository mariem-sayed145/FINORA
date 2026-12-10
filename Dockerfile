# syntax=docker/dockerfile:1
# FINORA API - multi-stage build.
# Build and run with docker compose (see DOCKER.md); a bare `docker build` only
# produces the image, it still needs a SQL Server reachable through the
# ConnectionStrings__FinoraConnection environment variable.

# ---------- frontend development ----------
# Compose selects this target for the hot-reloading Vite development server.
# The default image target remains the API runtime stage below.
FROM node:22-alpine AS frontend-development
WORKDIR /workspace/frontend
COPY frontend/package.json frontend/package-lock.json ./
RUN npm ci
COPY frontend/ ./
EXPOSE 5173
CMD ["npm", "run", "dev", "--", "--host", "0.0.0.0", "--port", "5173"]

# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore against the project files alone, so editing source code does not
# re-download NuGet packages on the next build.
COPY src/ERP.Domain/ERP.Domain.csproj src/ERP.Domain/
COPY src/ERP.Application/ERP.Application.csproj src/ERP.Application/
COPY src/ERP.Infrastructure/ERP.Infrastructure.csproj src/ERP.Infrastructure/
COPY src/ERP.API/ERP.API.csproj src/ERP.API/
RUN dotnet restore src/ERP.API/ERP.API.csproj

# Only the four projects the API needs. The test projects are not part of the image.
COPY src/ src/
RUN dotnet publish src/ERP.API/ERP.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    FileStorage__Path=/app/uploads

COPY --from=build /app/publish .
COPY healthcheck.sh /app/healthcheck.sh

# The ASP.NET image ships a non-root user called "app" (uid 1654). The uploads
# folder is created here so the named volume mounted on it takes this ownership.
RUN chmod +x /app/healthcheck.sh \
    && mkdir -p /app/uploads \
    && chown -R app:app /app/uploads

USER app
EXPOSE 8080

HEALTHCHECK --interval=15s --timeout=5s --start-period=60s --retries=5 \
    CMD ["bash", "/app/healthcheck.sh"]

ENTRYPOINT ["dotnet", "ERP.API.dll"]
