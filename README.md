# Finora

**Finora** is an enterprise-grade Financial ERP (Enterprise Resource Planning) platform built with ASP.NET Core Web API following Clean Architecture and CQRS principles.

---
<img src="Documentation/FINORA-Roadmap-Infographic.svg"/>
## Architecture Overview

Finora is structured around strict Clean Architecture boundaries:

```text
                    ERP.API
                   /       \
                  ↓         ↓
      ERP.Application    ERP.Infrastructure
              ↓                ↓
          ERP.Domain ←─────────
```

### Dependency Rules

- **ERP.Domain**: Independent core layer (no external project dependencies).
- **ERP.Application**: Orchestrates use cases; references `ERP.Domain`.
- **ERP.Infrastructure**: External implementations (Persistence, Caching, SignalR, Identity, AI); references `ERP.Application` and `ERP.Domain`.
- **ERP.API**: Presentation and HTTP entry point; references `ERP.Application` and `ERP.Infrastructure`.

---

## Solution Structure

```text
Finora/
│
├── src/
│   ├── ERP.API/
│   │   ├── Configurations/
│   │   ├── Controllers/
│   │   ├── Extensions/
│   │   ├── Hubs/
│   │   ├── Middleware/
│   │   └── Program.cs
│   │
│   ├── ERP.Application/
│   │   ├── Abstractions/
│   │   │   ├── AI/
│   │   │   ├── Caching/
│   │   │   ├── Communication/
│   │   │   ├── Identity/
│   │   │   ├── Persistence/
│   │   │   └── Services/
│   │   ├── Behaviors/
│   │   ├── Common/
│   │   ├── Exceptions/
│   │   ├── Features/
│   │   │   ├── Accounts/
│   │   │   ├── AI/
│   │   │   ├── Authentication/
│   │   │   ├── Departments/
│   │   │   ├── Employees/
│   │   │   ├── Meetings/
│   │   │   ├── Messages/
│   │   │   ├── Notifications/
│   │   │   ├── Reports/
│   │   │   └── Tasks/
│   │   └── DependencyInjection.cs
│   │
│   ├── ERP.Domain/
│   │   ├── Common/
│   │   ├── Entities/
│   │   ├── Enums/
│   │   ├── Events/
│   │   ├── Exceptions/
│   │   └── ValueObjects/
│   │
│   └── ERP.Infrastructure/
│       ├── AI/
│       ├── Caching/
│       ├── Communication/
│       ├── Email/
│       ├── Identity/
│       ├── Persistence/
│       │   ├── Configurations/
│       │   ├── Context/
│       │   ├── Migrations/
│       │   └── Repositories/
│       ├── Services/
│       └── DependencyInjection.cs
│
├── tests/
│   ├── ERP.UnitTests/
│   └── ERP.IntegrationTests/
│
├── Finora.sln
└── README.md
```

---

## Getting Started

### Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download) or higher

## Run with Docker (Recommended)

Docker Compose starts the React/Vite frontend, ASP.NET Core API, and SQL Server database in separate containers and configures their communication automatically. The frontend runs in development mode with hot reload.

### Prerequisites

- [Docker Desktop](https://www.docker.com/products/docker-desktop/)
- Git

### Steps

1. Clone the repository:

```bash
git clone https://github.com/USERNAME/FINORA.git
cd FINORA
```

2. Create your environment file:

```powershell
copy .env.example .env
```

3. Build and start the containers:

```bash
docker compose up -d --build
```

4. Check the container status:

```bash
docker compose ps
```

Wait until the database and API are healthy and the frontend container is running.

### Access the application

- Frontend: `http://localhost:5173`
- API Base URL: `http://localhost:8080`
- Swagger UI: `http://localhost:8080/swagger` (if enabled in the current environment)

### Useful Docker Commands

Stop the containers:

```bash
docker compose down
```

View API logs:

```bash
docker compose logs api
```

View frontend logs:

```bash
docker compose logs -f frontend
```

View database logs:

```bash
docker compose logs db
```

Restart the services:

```bash
docker compose restart
```

Rebuild and restart:

```bash
docker compose up -d --build
```

> **Note:** Database data may be persisted using Docker volumes. Running `docker compose down` does not normally delete named volumes. Avoid `docker compose down -v` unless you intentionally want to delete the persisted database data.

---

## Environment Configuration

Finora uses environment variables to configure database connectivity and other application settings.

- Copy `.env.example` to `.env`.
- Configure the required values before starting the application.
- Never commit `.env` or expose production credentials, API keys, or secrets.
- Keep `.env.example` updated with placeholder values for all required variables.

---

## Database & Migrations

Finora uses Entity Framework Core with SQL Server.

When running through Docker:

- SQL Server starts as a separate container.
- The API connects to the database through the Docker Compose service name.
- Database migrations are applied during API startup.
- Initial seed data is created when configured by the application.



### Build

```powershell
dotnet restore
dotnet build
```

### Run Tests

```powershell
dotnet test
```

### Run API

```powershell
dotnet run --project src/ERP.API
```


## Run Frontend

The React frontend is a separate project in `frontend/`. To run it outside Docker, start the API first, then run:

```powershell
cd frontend
npm install
npm run dev
```

The frontend runs at `http://localhost:5173` and proxies API calls to `http://localhost:5290` by default. See [frontend/README.md](frontend/README.md) for configuration and build details.
