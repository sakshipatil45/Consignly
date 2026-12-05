# Consignly design

## Implementation status

This document describes the system Consignly is intended to become. It also states what exists today.

| Area | Status |
| --- | --- |
| Solution, host, logging, Swagger shell, health check, visual shell | Implemented in the initialization build |
| SQL Server schema, EF Core, migrations | Initial consignment registration schema and migration implemented; remaining schema is proposed |
| Identity, roles, and login | Designed only |
| Consignment registration and lookup | Implemented through the API; management UI and remaining commands are planned |
| Assignment, delivery tracking, evidence, confirmation, disputes, audit chain, dashboard | Designed only |

The implemented consignment API is limited to registration and lookup by ID or tracking number. No UI workflow or other planned business operation is implemented yet.

## Introduction

Consignly is a logistics application for consignment verification and delivery evidence. A consignment is a shipment accepted for delivery. The product records who registered it, who was assigned to carry it, what happened on each attempt, which images or documents were captured, whether the recipient confirmed receipt, and how a dispute was investigated.

The differentiator is the evidence and investigation workflow. A status such as "delivered" is not enough. The useful record is the proof attached to that status and the history of how the record changed.

## Problem statement

Delivery operations lose time and trust when a package is missing, left at the wrong place, or marked delivered without proof. Typical failures:

- The package was never registered clearly enough to investigate.
- The assigned agent and the attempt history are incomplete.
- Photos exist in a chat thread and cannot be tied to the consignment.
- The recipient and the sender disagree about whether delivery happened.
- Complaint handling has no structured case, so resolution depends on memory.
- Historical records can be edited without anyone being able to tell.

## Proposed solution

Consignly will keep one consignment record and attach the operational history to it:

1. A dispatcher registers the consignment.
2. A dispatcher assigns a delivery agent.
3. The agent records attempts and uploads proof of delivery.
4. The recipient confirms or disputes receipt through a confirmation step.
5. An investigator reviews the evidence, the attempts, and the audit timeline.
6. Each significant action appends a SHA-256 hash-chained audit event for that consignment.

The first release is a single ASP.NET Core application with a SQL Server database. It is not a multi-service platform.

## Objectives

- Give a dispatcher a single place to register and follow a consignment.
- Give an agent a clear assignment and a place to attach proof.
- Give an investigator a case view that shows attempts, files, confirmation, and history together.
- Make later edits to that history detectable with a hash chain.
- Keep the design small enough to implement in phases and explain in a .NET interview.

## Target users

- Logistics coordinators who register and assign work.
- Delivery agents who update attempts and capture proof.
- Investigators or team leads who handle complaints.
- Administrators who manage user accounts.
- Recipients who confirm a delivery. In the current plan they do not receive a full account.

## User roles

| Role | Responsibility |
| --- | --- |
| Admin | Manage users and roles. Read operational records. |
| Dispatcher | Register and update consignments. Assign agents. Read evidence and disputes. |
| DeliveryAgent | Read assigned work. Record attempts. Upload evidence for those assignments. |
| Investigator | Open and progress disputes. Read the audit timeline. Resolve or reject a dispute. |

A person may hold more than one role. Authorization will check the role required by the action, not a single hard-coded job title.

Recipient confirmation is planned as a one-time token linked to the consignment, not as a fifth Identity role. This is an open decision and is listed at the end of this document.

## Functional requirements

These requirements describe the target system. The first functional milestone partially satisfies FR-1 through FR-3 with API-only registration and direct lookup; it does not implement authentication, tracking-number generation, listing, management UI, or cancellation.

### Consignments

- FR-1. A dispatcher can register a consignment with sender, recipient, address, description, and declared value.
- FR-2. The system assigns a unique tracking number.
- FR-3. A dispatcher can search and open consignments.
- FR-4. A dispatcher can cancel a consignment that has not been confirmed as delivered.
- FR-5. Each consignment has one current status.

### Assignment and tracking

- FR-6. A dispatcher can assign an active delivery agent to a consignment.
- FR-7. An agent can see the assignments issued to them.
- FR-8. An agent can record a delivery attempt with an outcome and a note.
- FR-9. Status changes follow the allowed transitions in the workflow section. They are not free-text updates.

### Evidence and confirmation

- FR-10. An agent can upload one or more proof images for an attempt.
- FR-11. Authorized users can view evidence for a consignment. Anonymous users cannot.
- FR-12. A recipient can confirm delivery with a confirmation token.
- FR-13. Confirmation stores who confirmed, when, and the optional note. It does not overwrite the attempt history.

### Disputes and audit

- FR-14. An authorized user can open a dispute against a consignment with a reason.
- FR-15. An investigator can record actions and resolve or reject the dispute.
- FR-16. Significant actions append an audit event to that consignment's hash chain.
- FR-17. An investigator can verify the chain and see the first broken event if a stored hash does not match.

### Dashboard

- FR-18. A dispatcher or admin can see counts for open consignments, deliveries awaiting confirmation, and open disputes.
- FR-19. The dashboard reads the same records as the operational screens. It does not keep a second source of truth.

## Non-functional requirements

- NFR-1. The solution builds on .NET 10 with nullable reference types enabled.
- NFR-2. Business decisions do not live in Razor components or HTTP endpoints.
- NFR-3. Personal data and evidence are available only to authorized roles.
- NFR-4. Uploaded files are size-limited, type-limited, and stored outside `wwwroot`.
- NFR-5. Production error responses do not include stack traces.
- NFR-6. Audit rows are append-only in application behavior. Updates and deletes of audit events are not part of the design.
- NFR-7. The initial deployment is one web application and one SQL Server database.
- NFR-8. Pages remain usable on a desktop browser and a tablet-width browser.

Performance targets are modest and appropriate for a portfolio workload: list pages should page their results, and evidence downloads should stream the file rather than load it fully into a string.

## System architecture

Consignly is a modular monolith with four layers.

```mermaid
flowchart LR
    subgraph host [Consignly.Web]
        UI[Blazor Interactive Server]
        API[HTTP endpoints]
    end

    Browser[Browser] --> UI
    Browser --> API
    UI --> Application[Consignly.Application]
    API --> Application
    Application --> Core[Consignly.Core]
    Infrastructure[Consignly.Infrastructure] --> Application
    Infrastructure --> Core
    host --> Infrastructure
    Infrastructure --> Database[(SQL Server)]
    Infrastructure --> Files[Local evidence files]
```

`Consignly.Web` is the composition root. It registers services, renders the UI, and exposes the initial `/api/consignments` registration and lookup endpoints. It references Application and Infrastructure.

`Consignly.Application` coordinates use cases. It depends only on Core. It will define the interfaces that Infrastructure implements, such as a consignment repository or an evidence store.

`Consignly.Core` holds entities, enums, and domain rules that do not need a database or a web framework.

`Consignly.Infrastructure` implements persistence, Identity, file storage, and the audit-chain writer. It references Application and Core so it can implement application interfaces and map core entities. It is not referenced by Core.

The browser uses the Blazor circuit for the UI. Same-site HTTP calls, including Swagger during development, use the same host. There is no second service.

## Technology stack

| Technology | Role | Why it is here |
| --- | --- | --- |
| C# and .NET 10 | Language and runtime | Typed, supported, and already installed |
| ASP.NET Core | Host and pipeline | One pipeline for UI, HTTP, auth, and logging |
| Blazor Interactive Server | UI | C# components without a second frontend stack |
| Bootstrap 5.3.8 | Layout and controls | Requested UI toolkit, vendored under `wwwroot/lib` |
| EF Core Code-First | Data access | Initial consignment schema and migration are implemented; other models are planned |
| SQL Server | Database | Relational integrity for shipments and audit rows |
| ASP.NET Core Identity | Accounts and roles | Password hashing and cookies without a custom user store. Not installed yet |
| SHA-256 | Audit integrity | Built into `System.Security.Cryptography`. Not implemented yet |
| Serilog.AspNetCore 11.0.0 | Logging | Structured console logs from the host |
| Swashbuckle.AspNetCore 11.0.1 | API documentation | Swagger UI in Development |
| xUnit | Tests | Unit and integration projects are in the solution |

## Main modules

Modules are boundaries inside the monolith. They are not separate deployables. None of the module behavior is implemented.

| Module | Responsibility |
| --- | --- |
| Identity and access | Users, roles, sign-in, and authorization policies |
| Consignments | Registration, tracking numbers, status, cancellation |
| Delivery | Assignments and attempts |
| Evidence | File metadata, storage, and authorized download |
| Confirmation | Recipient token and confirmation record |
| Disputes | Case, actions, resolution |
| Audit | Append-only hash-chained events and verification |
| Dashboard | Read-only operational counts |

## Main workflows

### Register and assign

1. Dispatcher creates a consignment. Status becomes `Registered`.
2. Dispatcher assigns an agent. Status becomes `Assigned`.
3. The assignment stores the agent, the time, and the dispatcher who assigned it.

### Deliver

1. Agent records an attempt.
2. If the outcome is not a successful delivery, status becomes `AttemptFailed` and another attempt can be recorded.
3. If the agent marks the attempt delivered, they upload at least one evidence file. Status becomes `Delivered`.
4. Recipient confirmation moves status to `Confirmed`. Opening a dispute moves it to `Disputed`.

Allowed status values, planned:

`Registered`, `Assigned`, `AttemptFailed`, `Delivered`, `Confirmed`, `Disputed`, `Resolved`, `Cancelled`.

A cancelled consignment cannot accept new assignments. A confirmed consignment cannot be cancelled. Dispute resolution sets the consignment to `Resolved` and does not delete the earlier delivered or disputed events.

### Investigate

1. A dispatcher, investigator, or admin opens a dispute with a reason.
2. The investigator reviews attempts, evidence, confirmation, and the audit chain.
3. The investigator adds actions such as a note, a request for another attempt, or a decision.
4. The investigator resolves or rejects the dispute. The decision remains on the case.

### Verify history

1. The audit writer loads the latest event for the consignment.
2. It writes a new event whose previous hash is that event's hash.
3. It computes the new hash and inserts the row in the same transaction as the business change.
4. Verification walks the rows in sequence order and recomputes each hash. The first mismatch is the broken link.

## Security design

Planned controls, except where a row says the control already exists:

- Cookie authentication with ASP.NET Core Identity. Passwords are hashed by Identity, not by application code.
- Role checks on pages and endpoints. Agents can upload evidence only for their own assignments.
- Antiforgery remains enabled for the Blazor UI. The current anonymous JSON registration/lookup endpoints do not use cookie authentication; future cookie-authenticated commands need an explicit antiforgery policy.
- Server-side validation on every command. Client validation is a convenience, not the control.
- Evidence is stored outside `wwwroot`. Download requires an authorized endpoint.
- Upload allow-list: JPEG, PNG, and PDF. Maximum size will be set in configuration before the upload feature is enabled. A starting limit of 5 MB per file is the planned default.
- Generated storage names. The original file name is metadata, not a path.
- Production UI exception handling still uses the `/Error` page and HSTS. API validation, conflict, not-found, and unexpected-error responses use safe Problem Details; unexpected API details are not returned.
- Secrets stay out of git. The committed SQL connection string uses `Trusted_Connection` and contains no password.
- Authorization failures and rejected uploads will be logged without the file bytes or the password.

The hash chain is an integrity control for stored history. It is not access control and it is not encryption.

## Evidence storage strategy

Planned behavior:

- Configuration key `EvidenceStorage:RootPath`, currently `App_Data/evidence`.
- The directory is gitignored. The application will create it when the first upload is saved, not during initialization.
- Each file is stored under a key of `{consignmentId}/{evidenceId}{extension}`.
- `DeliveryEvidence` stores the content type, original file name, size, storage key, uploader, and timestamp.
- The UI requests `/api/evidence/{id}`. The endpoint checks the caller, opens the file stream, and returns it with the stored content type.
- Replacing Infrastructure's file store with blob storage later must not change the use case or the table. The table stores a key, not a disk path rooted on a particular machine. The root path stays in configuration.

No upload code exists in this build.

## Audit integrity strategy

Planned behavior:

- One chain per consignment, ordered by `SequenceNumber`.
- `PreviousHash` on the first event is 64 zero characters.
- `Hash` is lowercase hex SHA-256 of `PreviousHash + "\n" + CanonicalPayload`.
- The canonical payload is a stable concatenation of event id, sequence, UTC timestamp in round-trip format, actor id, action, entity name, entity id, and the JSON payload with fixed property order.
- The business change and the audit insert commit in one transaction. A failed hash write rolls the business change back.
- The application does not offer an update or delete operation for `AuditEvent`.
- Verification is a read operation. It does not repair a chain.

Limitations, to be stated honestly in any demo:

- A database administrator can rewrite every row and recompute the hashes. The chain does not beat unrestricted database access.
- The hash does not prove the actor's identity by itself. Identity comes from the authenticated user id stored on the event.
- Clock changes affect the timestamp inside the payload. They do not, on their own, let someone splice an event into the middle without changing later hashes.

## Error handling approach

Implemented now:

- In Development, the developer-friendly hosting behavior remains available and Swagger is on.
- Outside Development, unhandled exceptions are redirected to `/Error`, and HSTS is enabled.
- Unknown routes render the not-found page.
- Serilog writes the startup failure and request logs to the console.
- The registration API returns validation, conflict, and not-found Problem Details. Unexpected API exceptions are handled separately so the API receives a generic safe 500 response while the Blazor `/Error` handling remains intact.

Planned for later phases:

- Authorization-aware routes will avoid revealing whether a hidden record exists to a caller who should not see it. A consignment the caller cannot access is treated as not found.
- Serilog records the exception and the trace identifier. It does not record file contents or passwords.

## Future enhancements

These are outside the twelve delivery phases until the core workflow is done:

- Blob storage instead of local disk.
- Email or SMS notifications.
- A separate API host if an external client appears.
- A downloadable evidence pack for a dispute.
- Organization or multi-tenant boundaries.
- A public tracking page that shows status without evidence or personal address details.

## Unresolved decisions

1. **Recipient identity.** The plan prefers a one-time confirmation token so recipients do not need accounts. A Recipient role is the alternative if the product later needs a recipient inbox.
2. **API antiforgery.** The UI pipeline already calls `UseAntiforgery`. When `/api` endpoints are added, browser calls and Postman need a defined rule so legitimate API calls are not rejected.
3. **Serilog package alignment.** `Serilog.AspNetCore` 11.0.0 is installed and brings Microsoft.Extensions 11 packages onto a .NET 10 host. If that pairing causes runtime warnings, pin Serilog to the 10.x line before building features on top of it.
4. **Git hosting.** The folder is not a Git repository yet. Creating the repository is a setup step, not a product feature.
