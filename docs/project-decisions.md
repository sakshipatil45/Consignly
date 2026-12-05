# Architecture decisions

Decisions below are accepted for the initial build. Each record states the context, the choice, the alternatives that were set aside, and the consequences.

Status labels mean:

- **Accepted** — this is the current decision.
- **Proposed** — the design is written, and the code does not exist yet.

## ADR-001: C# and .NET 10

**Status:** Accepted

**Context:** Consignly needs a typed language, a long-supported runtime, and a stack that a .NET interview can walk through from host to database.

**Decision:** Use C# on .NET 10 (SDK `10.0.302`, with `latestFeature` roll-forward inside the 10.0 band).

**Alternatives:**

- Java and Spring Boot. Comparable for a layered server, and a poor fit for a project that is meant to demonstrate ASP.NET Core.
- Node.js. Fast to prototype, and a weaker match for the requested Identity, EF Core, and SQL Server path.
- An older .NET LTS such as .NET 8. Still supported, and it would leave the solution one generation behind the installed SDK.

**Benefits:** One language across UI, API, domain, and tests. Nullable reference types and the current ASP.NET Core hosting model are available. The installed SDK already targets `net10.0`.

**Trade-offs:** The solution requires the .NET 10 SDK. Contributors on an older SDK cannot build it until they upgrade.

## ADR-002: ASP.NET Core as the server framework

**Status:** Accepted

**Context:** The system needs server-rendered pages, HTTP endpoints, cookie authentication, and dependency injection.

**Decision:** Use ASP.NET Core for the host, middleware pipeline, health checks, and later Minimal APIs or controllers.

**Alternatives:**

- A separate generic host plus a third-party web framework. More moving parts for the same pipeline.
- Minimal APIs only, with no Blazor. That would drop the requested UI stack.

**Benefits:** Middleware, configuration, logging, DI, and authorization are built in. Swagger and Serilog plug into the same host.

**Trade-offs:** The framework is larger than a micro-framework. That size is acceptable because the project will use Identity, Razor, and EF Core anyway.

## ADR-003: Blazor Web App with Interactive Server

**Status:** Accepted

**Context:** The UI must be C#, component-based, and suitable for forms, tables, and an investigation timeline.

**Decision:** Use the Blazor Web App template with Interactive Server render mode applied at the root, so pages are interactive without a WebAssembly client.

**Alternatives:**

- Blazor WebAssembly. Runs in the browser and adds a client hosting model, a larger download, and a separate API security story.
- MVC plus Razor Pages. Solid for forms, and weaker for a timeline and evidence viewer that update in place.
- React. Explicitly excluded. It would split the codebase into a second language and toolchain.

**Benefits:** UI code stays in C# and Razor. Interactive Server can call application services directly on the server. There is no separate frontend build.

**Trade-offs:** Interactivity requires a live circuit to the server. A disconnected mobile client is not a goal of this version. `HttpContext` is not a reliable source inside interactive components, so pages that need the request id must tolerate a null context.

## ADR-004: One ASP.NET Core host for UI and HTTP

**Status:** Accepted

**Context:** The brief asked whether Blazor and the API should start in one host or as two deployable applications.

**Decision:** Keep both in `Consignly.Web`. Do not add a second API project. Application and Infrastructure remain class libraries. The initial consignment registration and lookup endpoints are mapped in this host under `/api`; future endpoints stay in the same host unless a separate deployment boundary becomes necessary.

**Why this is enough:**

- There is one product and one team.
- Interactive Server already requires a server process. A second process would not isolate the domain, because the domain lives in the class libraries.
- Cookie authentication can cover the Blazor UI and same-site API calls without CORS.
- A later split is still possible: move endpoint mapping into a new host and keep the class libraries.

**Alternatives:**

- `Consignly.Api` plus `Consignly.Web`. Clear port boundaries, and two launch profiles, two deployments, and duplicated auth configuration on day one.
- Microservices per module. Rejected. The modules do not have independent scaling or team boundaries.

**Benefits:** One `dotnet run`, one set of settings, and a solution a reviewer can start quickly.

**Trade-offs:** UI and API scale together. A public third-party API would later justify a separate host. That need does not exist yet.

## ADR-005: SQL Server

**Status:** Accepted

**Context:** Consignments, assignments, evidence metadata, disputes, and the audit chain are relational. Integrity constraints matter more than flexible documents.

**Decision:** Use Microsoft SQL Server as the only application database. The initial Consignments table is accessed through EF Core. Local configuration uses Windows authentication through `ConnectionStrings:Consignly`; no password is committed.

**Alternatives:**

- SQLite. Easy to embed, and a weaker match for the SSMS workflow requested for this project.
- PostgreSQL. A strong relational option, and not the database the project is intended to demonstrate.
- MongoDB. Explicitly excluded. The audit chain and foreign keys are a poor fit for a document store.

**Benefits:** Transactions, unique tracking numbers, foreign keys, and indexes match the domain. SSMS is a practical way to inspect evidence and audit rows during development.

**Trade-offs:** Developers need a local SQL Server instance to exercise database-backed routes. The automated HTTP/relational tests use SQLite and do not replace SQL Server verification.

## ADR-006: EF Core Code-First

**Status:** Accepted. The initial consignment model, SQL Server provider, Fluent API mapping, and code-first migration are implemented.

**Context:** The schema should be reviewed in source control and created from the C# model.

**Decision:** Model entities in `Consignly.Core`, map them with EF Core configurations in `Consignly.Infrastructure`, and create the schema with migrations. The first migration contains only the initial consignment registration table; later features add their own model and migration changes. Do not design the database by editing tables only in SSMS.

**Alternatives:**

- Database-first scaffolding. Useful when a schema already exists. This project does not have one.
- Hand-written SQL scripts without a model. Easy to drift from the C# types.

**Benefits:** The entity classes, relationships, and migration history stay in the repository. A reviewer can read the model without opening SSMS.

**Trade-offs:** EF Core migrations need discipline. Changing a relationship later requires a migration, not a silent edit in the database.

## ADR-007: Modular monolith and layered projects

**Status:** Accepted

**Context:** The system has several modules (consignments, delivery, evidence, disputes, audit) that share one database and one user directory. They are not independent services.

**Decision:** Use four projects:

| Project | Responsibility | References |
| --- | --- | --- |
| `Consignly.Core` | Entities, enums, and domain contracts | None of the other Consignly projects |
| `Consignly.Application` | Use cases, DTOs, validators, application interfaces | Core |
| `Consignly.Infrastructure` | EF Core, Identity, file storage, audit persistence | Application and Core |
| `Consignly.Web` | Blazor UI, HTTP endpoints, composition root | Application and Infrastructure |

Tests reference the projects they exercise. Unit tests reference Core and Application. Integration tests reference Web and Infrastructure.

**Folder adjustment:** The requested tree showed `Pages/` and `Layout/` beside `Components/`. The .NET 10 Blazor Web App template places both under `Components/`, and the router is generated for that layout. Consignly follows the template. Empty folders for entities, DTOs, repositories, and services are not created until a file needs them.

**Alternatives:**

- A single web project with folders only. Faster to start, and the domain becomes hard to test without pulling in the host.
- Clean Architecture with a project per use case. More ceremony than this portfolio needs.
- Vertical slices as the only structure. Attractive later. The current layers are enough until the first use cases exist.

**Benefits:** Core stays free of EF Core and ASP.NET Core. A use case can be tested without the database. The host stays thin.

**Trade-offs:** Infrastructure referencing Application couples persistence to application interfaces. That is deliberate: repositories and Identity adapters will implement those interfaces. It must not be used as a path for UI types to leak downward.

## ADR-008: SHA-256 hash chaining for the audit timeline

**Status:** Proposed. No hash code is implemented.

**Context:** A delivery dispute is only useful if an investigator can see whether the history was edited after the fact. Application logs can be deleted or updated. A hash chain makes that visible.

**Decision:** When the audit feature is built, each consignment will have its own chain of `AuditEvent` rows. Each row stores the previous event's hash and its own SHA-256 hash over a canonical representation of the previous hash plus the event payload. The first event uses 64 zero hex characters as the previous hash. Verification recomputes the chain in sequence order. `System.Security.Cryptography.SHA256` will be the implementation. There will be no custom hash algorithm.

**Alternatives:**

- A database audit table without hashes. Simple, and a user with write access can rewrite history without detection.
- One global chain for the whole database. Easy to explain, and it serializes unrelated consignments through a single tail row.
- A blockchain or an external timestamp service. Disproportionate for a final-year project and for the trust boundary of one SQL Server database.

**Benefits:** An investigator can detect a broken chain for one shipment without trusting that nobody updated an old row. The chain is ordinary SQL plus a well-known hash.

**Trade-offs:** The chain detects tampering. It does not prevent a privileged person from rewriting the whole chain and every previous hash. Protection against that requires database permissions, backups, and restricted production access. Those controls are operational, not a second algorithm. The hash is also not a digital signature: it does not prove which person produced an event beyond the user id stored in the row.

## ADR-009: Local evidence storage for initial development

**Status:** Proposed. No upload pipeline is implemented.

**Context:** Proof of delivery is an image or a small document. The bytes should not live in the SQL Server database, and they must not be served as anonymous static files.

**Decision:** Store bytes on the local file system during development. The configured root is `EvidenceStorage:RootPath` (`App_Data/evidence`). That folder is gitignored. The database will store metadata and a relative storage key. Downloads will go through an authorized endpoint. Files will be renamed to a generated key, content type will be checked against an allow-list, and size will be limited. The application will not execute uploaded content.

**Alternatives:**

- Store blobs in SQL Server. Transactionally simple, and it inflates backups and makes large images expensive to move.
- Azure Blob Storage or S3. A better production target, and extra accounts and SDKs before the upload rules exist.
- `wwwroot` uploads. Easy to display, and public to anyone who can guess the URL.

**Benefits:** The development machine needs no cloud account. The storage boundary is still explicit, so a later blob store can replace the file adapter without changing the use case.

**Trade-offs:** Local disk is single-machine storage. It is not durable across machines and is not the production choice. The path is configuration only until Phase 6.

## ADR-010: Cookie authentication and roles

**Status:** Proposed. Identity is not installed yet.

**Context:** Dispatchers, agents, investigators, and administrators share one host. The Blazor UI is server-rendered.

**Decision:** Use ASP.NET Core Identity with cookie authentication. Authorize with roles: Admin, Dispatcher, DeliveryAgent, and Investigator. Policies will be added when a rule is more specific than a single role. Recipient confirmation is planned as a one-time token flow rather than an account for every recipient. That token choice is still open; see the unresolved decisions in the design document.

**Alternatives:**

- JWT bearer tokens as the primary scheme. Useful for a separate mobile client. This version's client is the Blazor circuit, where a cookie is the direct fit.
- Custom user tables. More code, and a worse security baseline than Identity.

**Benefits:** Login, password hashing, lockout, and roles are provided by the framework. The same cookie can authorize UI pages and same-site API calls.

**Trade-offs:** Cookies require CSRF protection on browser form posts. The current anonymous JSON endpoints do not use cookie authentication; future cookie-authenticated commands need an explicit antiforgery policy so legitimate API calls are not blocked by the UI middleware.
