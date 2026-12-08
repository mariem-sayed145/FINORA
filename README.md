# Finora

**Finora** is an enterprise-grade Financial ERP (Enterprise Resource Planning) platform built with ASP.NET Core Web API following Clean Architecture and CQRS principles.

---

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

The React frontend is a separate project in `frontend/`. Start the API first, then run:

```powershell
cd frontend
npm install
npm run dev
```

The frontend runs at `http://localhost:5173` and proxies API calls to `http://localhost:5290` by default. See [frontend/README.md](frontend/README.md) for configuration and build details.
