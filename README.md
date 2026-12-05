# Consignly

Consignly is a consignment verification and delivery-evidence system. It is being built to record what happened to a shipment, who handled it, and which proof exists when a delivery is disputed.

**Current status: First functional milestone – implemented**

The host and visual shell remain in place. The first business milestone registers consignments in SQL Server and retrieves them by ID or tracking number through the HTTP API. The broader delivery, evidence, authentication, and dispute workflows remain planned.

## Problem

Ordinary parcel tracking shows a status. It does not hold a reliable record when a package is missing, delivered to the wrong place, or later disputed. Teams then depend on inboxes, chat messages, and photos that cannot be tied back to a single shipment history.

Consignly is aimed at that gap: proof of delivery, recipient confirmation, dispute investigation, and a tamper-evident audit timeline.

## Planned features

These are the intended product capabilities. The first milestone implements only consignment registration and lookup through the API.

- Consignment management beyond registration and lookup
- Delivery agent assignment and status tracking
- Proof-of-delivery image uploads
- Recipient confirmation
- Dispute management and investigation
- SHA-256 hash-chained audit timeline
- Operational dashboard and reporting

## Technology stack

| Area | Choice |
| --- | --- |
| Language and runtime | C# on .NET 10 |
| Host | ASP.NET Core, with Blazor Interactive Server and HTTP endpoints in one project |
| UI | Razor components, HTML, CSS, Bootstrap 5 |
| Data | SQL Server, EF Core Code-First (initial consignment schema implemented) |
| Auth | ASP.NET Core Identity with cookie authentication and roles (planned) |
| Logging | Serilog |
| API docs | Swagger / OpenAPI in Development |
| Tests | xUnit |

React, Node.js, MongoDB, Redis, Docker, Kubernetes, and microservices are intentionally out of scope.

## Architecture

Consignly is a modular monolith. `Consignly.Web` is the only deployable host. Domain types, application services, and infrastructure stay in class libraries so the host does not own the business rules.

```text
Browser
  -> Consignly.Web          Blazor UI and HTTP endpoints
       -> Consignly.Application
            -> Consignly.Core
       -> Consignly.Infrastructure
            -> SQL Server (initial schema implemented) and local evidence files (planned)
```

`Consignly.Core` does not reference Infrastructure or Web. The dependency direction is documented in [docs/project-decisions.md](docs/project-decisions.md) and [docs/design.md](docs/design.md).

## Repository structure

```text
Consignly/
├── src/
│   ├── Consignly.Web/             ASP.NET Core host
│   ├── Consignly.Core/            Consignment entity and status
│   ├── Consignly.Application/     Registration DTO, validation, use case, and repository contract
│   └── Consignly.Infrastructure/  EF Core SQL Server persistence and migrations
├── tests/
│   ├── Consignly.UnitTests/
│   └── Consignly.IntegrationTests/
├── docs/
├── Consignly.sln
└── README.md
```

Blazor pages and layouts live under `src/Consignly.Web/Components/`, which is the .NET 10 Blazor Web App layout. Feature folders such as `Entities` or `Services` are created when the first file in that area is added.

## Prerequisites

- .NET SDK 10. The repository pins `10.0.302` and allows a later 10.0 feature band (`global.json`).
- Visual Studio 2026 or Cursor.
- Git, when you are ready to create a repository.
- SQL Server is required to run the API against its configured database; the automated integration tests use SQLite.

## Local setup

From the repository root:

```powershell
dotnet restore
dotnet tool restore
dotnet ef database update --project src/Consignly.Infrastructure --startup-project src/Consignly.Web
dotnet build Consignly.sln
dotnet test Consignly.sln
dotnet run --project src/Consignly.Web
```

The default connection string in `src/Consignly.Web/appsettings.json` uses `Server=localhost` and Windows authentication. Set `ConnectionStrings__Consignly` in the environment to use a different SQL Server; for example:

```powershell
$env:ConnectionStrings__Consignly = "Server=localhost;Database=Consignly;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
```

Keep credentials out of committed configuration. Use user secrets or a protected environment variable when a SQL login is required. The migration is applied explicitly with `dotnet ef database update`; the application does not create or migrate the database on startup.

The HTTP profile listens on `http://localhost:5000`. The HTTPS profile listens on `https://localhost:7259` and `http://localhost:5000`.

In Development, Swagger UI is at `/swagger` and includes the consignment API. A process health check is at `/health`. Neither endpoint exposes business data.

`src/Consignly.Web/appsettings.json` contains a credential-free SQL Server connection string using Windows authentication. The host reads `ConnectionStrings:Consignly` and Infrastructure registers the EF Core context.

Implemented API routes:

- `POST /api/consignments` — register and return a `201 Created` response.
- `GET /api/consignments/{id}` — retrieve by Guid ID.
- `GET /api/consignments/tracking/{trackingNumber}` — retrieve by tracking number.

The request contains a tracking number, sender/recipient names and contact details, pickup/delivery addresses, and package description. New records have status `Registered`, and tracking numbers are trimmed, uppercased, and unique. See [API design](docs/api-design.md) for field limits and error responses.

## Development roadmap

The phased plan is in [docs/implementation-plan.md](docs/implementation-plan.md).

1. Project initialization and configuration
2. Database design and EF Core configuration (initial consignment schema implemented; remaining schema planned)
3. Authentication and authorization
4. Consignment registration and management (registration/lookup API implemented; UI and other commands planned)
5. Delivery assignment and tracking
6. Proof-of-delivery evidence
7. Recipient confirmation
8. Dispute management
9. SHA-256 hash-chained audit timeline
10. Dashboard and reporting
11. Testing and validation
12. Deployment

## Documentation

- [docs/design.md](docs/design.md) — problem, requirements, architecture, and security design
- [docs/implementation-plan.md](docs/implementation-plan.md) — phased build plan
- [docs/database-design.md](docs/database-design.md) — implemented initial table and proposed full schema
- [docs/api-design.md](docs/api-design.md) — implemented API and proposed future routes
- [docs/ui-design.md](docs/ui-design.md) — visual system and screen plan
- [docs/project-decisions.md](docs/project-decisions.md) — architecture decision records

## Conventions

- C# naming follows the standard .NET conventions. New types use file-scoped namespaces.
- Application services are asynchronous when they perform I/O.
- Dependencies are registered in the composition root, not constructed inside Razor components.
- Razor components render and collect input. Business decisions stay in Application.
- HTTP endpoints validate input, call an application service, and return a DTO or a problem response.
- DTOs are the API contract. Entities are not serialized to clients.
- Add an abstraction when a second implementation or a test double needs it. Do not add one in advance.
