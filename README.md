<div align="center">
  <img src="frontend/public/logo-mark.png" alt="FINORA logo" width="96" />
  <h1>FINORA</h1>
  <p><strong>Financial ERP platform for connected service operations</strong></p>
  <p>DEPI Graduation Project · Full Stack .NET</p>
</div>

<p align="center">
  <img src="Documentation/Presentation/Finora.png" alt="FINORA project cover" width="900" />
</p>

<h2 align="center" style="color: #fcfcffff;"> Project Infographics</h2>
<p align="center"><img src="Documentation/FINORA-Roadmap-Infographic.svg" alt="FINORA project roadmap" width="100%" /></p>

<h2 align="center" style="color: #fcfcffff;"> Dashboard</h2> 
<p align="center"><img src="Documentation/Presentation/Dashboard.png" alt="Dashboard" width="100%" /></p>

<h2 align="center" style="color: #fcfcffff;"> AI Analysis For FINORA</h2>
<p align="center"><img src="Documentation/Presentation/AI-Analysis-For-FINORA.png" alt="FINORA AI Analysis" width="100%" /></p>
FINORA brings customer management, service delivery, billing, accounting, and reporting into one connected workflow. The project is built as a Clean Architecture solution with an ASP.NET Core API, a React frontend, SQL Server persistence, real-time notifications, and advisory AI features powered by Google Gemini.

> FINORA is a working project implementation. Market demand, commercial viability, production readiness, and customer outcomes have not been validated through a customer pilot.

## Product workflow

```text
Lead → Opportunity → Client → Contract and Service
     → Assignment → Task / Timesheet / Document
     → Invoice → Payment or Credit Note
     → Journal Entry → Ledger and Reports → Advisory AI
```

The workflow connects records across modules so teams can follow customer work from the initial lead through delivery and financial reporting.

## Features

### CRM and customer lifecycle

- Manage leads, statuses, owners, and contact details.
- Track opportunities, stages, expected value, close dates, and service interests.
- Convert and link opportunities to client records.
- Record activities against CRM entities.

### Contracts and service delivery

- Maintain a service catalog and client contracts.
- Track contract services, lifecycle states, dates, owners, and agreed billing details.
- Organize delivery with assignments, tasks, task history, timesheets, and document metadata.

### Finance and accounting

- Record expenses and expense categories.
- Manage invoice headers and lines, payments, reversals, and credit notes.
- Maintain a chart of accounts, journal entries, and journal lines.
- Provide ledger, account balance, trial balance, reconciliation, dashboard, and report APIs.

### Identity and access control

- Authenticate users with JWT access tokens and refresh-token support.
- Manage users, roles, and permissions through permission-based authorization.
- Associate application users with employee records and departments.
- Apply account enforcement and rate limits to API requests.

### AI-assisted financial analysis

- Submit financial analysis, expense anomaly review, cash-flow forecasts, and report summaries as background jobs.
- Use Google Gemini `gemini-3.8-flash` to produce explanatory commentary from server-selected financial facts.
- Keep computed facts as the source of truth. AI output is advisory and may be incorrect.
- Configure the Gemini key on the API server only. Never place it in frontend code or commit it to the repository.

### Notifications and operational controls

- Persist notification records and deliver supported events through authenticated SignalR connections on a best-effort basis.
- Track background jobs and AI request status.
- Apply audit logging, timestamps, soft deletion, and optimistic concurrency in selected entities and operations.
- Use idempotency records on selected write operations.
- Expose health checks and a machine-readable OpenAPI document in Development.

## Technology stack

| Area | Technologies |
| --- | --- |
| Backend | C#, .NET 10, ASP.NET Core Web API |
| Application | MediatR, AutoMapper, FluentValidation, services, repositories, Result types |
| Data | Entity Framework Core 10, SQL Server |
| Identity | ASP.NET Core Identity, JWT, refresh tokens, permission-based authorization |
| Real-time and jobs | SignalR, hosted background worker |
| AI | Google Gemini `gemini-3.8-flash` |
| Frontend | React 19, Vite 8, React Router 7, Axios, SignalR client |
| Frontend tooling | Node.js, npm, Oxlint |
| Containers | Docker, Docker Compose |

## Architecture

```mermaid
flowchart LR
    WEB[React frontend] -->|HTTP / WebSocket| API[ERP.API]
    API --> APP[ERP.Application]
    API --> INFRA[ERP.Infrastructure]
    INFRA -. implements application abstractions .-> APP
    APP --> DOMAIN[ERP.Domain]
    INFRA --> DOMAIN
    INFRA --> DB[(SQL Server)]
    INFRA --> GEMINI[Google Gemini]
    API --> HUB[SignalR notifications hub]
```

- **ERP.Domain** contains entities, enums, and domain concepts without depending on infrastructure.
- **ERP.Application** coordinates use cases and defines service/repository abstractions, DTOs, validation, and result models.
- **ERP.Infrastructure** implements persistence, identity, file storage, background processing, notification delivery, and the Gemini adapter.
- **ERP.API** exposes HTTP endpoints, authentication and authorization, health checks, OpenAPI, and the SignalR hub.

The solution uses Clean Architecture boundaries and applies service, repository, Result, DTO/mapping, and interceptor patterns where they fit the feature. MediatR supports selected application workflows; the project does not claim that every module follows a single CQRS implementation pattern.

## Run with Docker Compose

Docker Compose starts SQL Server, the API, and the Vite development server. The frontend is configured for hot reload, and the API applies pending EF Core migrations and configured seed data during startup.

### Requirements

- Docker Desktop with Docker Compose
- Git, if you are cloning the repository

### Start the application

From the repository root, create a local environment file and replace the example database password with a strong local-only value:

```powershell
Copy-Item .env.example .env
```

Then build and start the containers:

```powershell
docker compose up -d --build
docker compose ps
```

Wait for the database and API health checks to pass before opening the frontend.

| Service | Address |
| --- | --- |
| Frontend | [http://localhost:5173](http://localhost:5173) |
| API | [http://localhost:8080](http://localhost:8080) |
| Swagger UI (Development) | [http://localhost:8080/swagger](http://localhost:8080/swagger) |
| OpenAPI JSON (Development) | [http://localhost:8080/openapi/v1.json](http://localhost:8080/openapi/v1.json) |
| Liveness | [http://localhost:8080/health/live](http://localhost:8080/health/live) |
| Readiness | [http://localhost:8080/health/ready](http://localhost:8080/health/ready) |
| Aggregate health | [http://localhost:8080/health](http://localhost:8080/health) |

The aggregate health endpoint requires the `System.Health.Read` permission. The current readiness registration checks the database.

### Useful Docker commands

```powershell
# Follow service logs
docker compose logs -f api
docker compose logs -f frontend
docker compose logs -f db

# Stop containers while keeping named-volume data
docker compose down

# Start again
docker compose up -d
```

SQL Server port `1433` is not published to the host by default. If you need to connect from a local database tool, enable the commented `1433` port mapping in `docker-compose.yml` first. Docker named volumes keep database and uploaded-file data across ordinary `docker compose down`; `docker compose down -v` removes that data.

## Run locally

### Backend

Requirements: .NET 10 SDK and a SQL Server instance reachable from your machine.

Configure the connection string and a private JWT signing key using .NET User Secrets or environment variables. For example, from PowerShell:

```powershell
dotnet user-secrets init --project src/ERP.API
dotnet user-secrets set "ConnectionStrings:FinoraConnection" "<your SQL Server connection string>" --project src/ERP.API
dotnet user-secrets set "Jwt:Key" "<your private signing key>" --project src/ERP.API
```

Restore, build, and run the API:

```powershell
dotnet restore Finora.sln
dotnet build Finora.sln
dotnet run --project src/ERP.API/ERP.API.csproj
```

The HTTP launch profile uses `http://localhost:5290`. On startup, the API applies pending database migrations and runs the configured database seeders. The `.env` file used by Docker Compose is not automatically loaded by `dotnet run`.

### Frontend

Requirements: Node.js 22 or later and npm. Start the API first, then run the frontend in a separate terminal:

```powershell
cd frontend
npm ci
npm run dev
```

Open [http://localhost:5173](http://localhost:5173). The Vite development server proxies `/api` and `/hubs` to `http://localhost:5290` by default. Set `VITE_API_PROXY` if your local API uses a different address.

The UI includes English and Arabic layouts (LTR/RTL) and light/dark themes. See the [frontend README](frontend/README.md) for frontend-specific configuration and build commands.

## Configuration and secrets

- `.env.example` provides the variable used by Docker Compose for the SQL Server `sa` password. Replace it for local use and never reuse it in a shared or production environment.
- `ConnectionStrings__FinoraConnection` configures the API database connection when running outside Compose.
- `Jwt__Key` should be a private signing key supplied through User Secrets or a secure environment/secret store. Do not rely on the sample key in application settings outside local development.
- `Gemini__ApiKey` is optional and required only for Gemini-backed analysis. It must be available to the API process; the current Compose file does not forward it from `.env` automatically.
- `VITE_API_PROXY` changes the frontend development proxy target. Do not put server-side secrets in `VITE_*` variables because Vite exposes those values to browser code.

## Tests

The solution contains unit and integration test projects for areas including accounting, reports, security/ownership, audit, expenses, invoices, payments, and background jobs. Run the tests with:

```powershell
dotnet test Finora.sln
```

This command runs the test projects included in the solution. Run it on the branch you plan to present to verify the current results.

## Repository layout

```text
FINORA/
├── src/
│   ├── ERP.API/             # HTTP API, middleware, authorization, SignalR hub
│   ├── ERP.Application/     # Use cases, services, DTOs, abstractions, validation
│   ├── ERP.Domain/          # Domain entities and shared business concepts
│   └── ERP.Infrastructure/  # EF Core, SQL Server, Identity, AI, jobs, storage
├── frontend/                # React/Vite application
├── tests/                   # Unit and integration test projects
├── Documentation/           # Requirements, architecture, API, database, diagrams
├── Dockerfile
├── docker-compose.yml
└── Finora.sln
```

## Documentation

- [FINORA Graduation Project — Notion Workspace](https://real-count-d9a.notion.site/FINORA-Graduation-Project-42ff4275510c800ebedfd56c39c7a7db)
- [Business Requirements Document](Documentation/01-Requirements/FINORA%20Business%20Requirements%20Document.md)
- [Software Requirements Specification](Documentation/01-Requirements/FINORA%20Software%20Requirements%20Specification%20%28SRS%29.md)
- [System Architecture](Documentation/02-Architecture/System-Architecture.md)
- [Database Requirements](Documentation/03-Database/FINORA%20Database%20Requirements%20Specification.md)
- [Database Mapping](Documentation/03-Database/Database-Mapping.md)
- [API Specification](Documentation/05-API/FINORA-API-Specification.md)
- [Backend Implementation Handover](Documentation/05-API/FINORA_Backend_Implementation_Handover.md)
- [Roadmap infographic](Documentation/FINORA-Roadmap-Infographic.svg)

## Project team

| Name | Role |
| --- | --- |
| Mohamed Mokhtar Ali | Team Leader |
| Maryam Sayed Ramadan | Team Member |
| Hend Mohamed Ahmed | Team Member |
| Mostafa Hassan Maghawry | Team Member |
| Maryam Mohamed Sabry | Team Member |
| Sohaib Mohamed Kotb | Team Member |


