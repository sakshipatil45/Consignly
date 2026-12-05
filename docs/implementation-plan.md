# Implementation plan

Each phase is independent enough to review on its own. Later phases assume the earlier ones are in place. Checkboxes are open until that work is actually merged into the solution.

**Current status: Project initialization – In progress.** Phase 1 setup is present in the workspace. Do not start Phase 2 until that start is explicitly requested.

## Phase 1: Project initialization and configuration

**Objective:** Create a solution that builds, documents the architecture, and contains no unfinished business features.

**Features:** None. This phase is the foundation.

**Technical implementation:**

- .NET 10 solution `Consignly.sln` with Web, Core, Application, Infrastructure, unit tests, and integration tests.
- Blazor Interactive Server host with Serilog, a Development Swagger UI, and `/health`.
- Nullable reference types and implicit usings.
- Placeholder SQL connection string using Windows authentication. No EF Core packages and no migrations.
- Design documents in `docs/`.

**Dependencies:** .NET SDK 10.

**Tasks:**

- [x] Inspect the workspace and confirm the .NET 10 SDK.
- [x] Create the solution and the six projects.
- [x] Set project references so Core does not depend on Infrastructure or Web.
- [x] Enable nullable reference types and implicit usings for `net10.0`.
- [x] Add `.gitignore`, `.editorconfig`, `global.json`, and `Directory.Build.props`.
- [x] Configure Serilog, Swagger in Development, the health check, and the credential-free connection string.
- [x] Replace the template sample page with an initialization shell.
- [x] Write the design, plan, database, API, UI, and decision documents.
- [x] Add reference tests and build the solution.

**Deliverables:** A building solution, the documentation set, and this README status.

**Acceptance criteria:**

- `dotnet build` succeeds.
- The home page states that initialization is in progress and does not present sample business data.
- No migration, Identity store, or consignment entity exists.

## Phase 2: Database design and EF Core configuration

**Objective:** Turn the proposed schema into EF Core mappings and the first migration, without building the workflows.

**Features:** Persistence model only.

**Technical implementation:**

- Add the EF Core SQL Server packages to Infrastructure.
- Add entities and enums in Core for the tables that the first migration will create.
- Add `IEntityTypeConfiguration` classes in Infrastructure.
- Add `ConsignlyDbContext` and register it from the connection string.
- Create the initial migration. Review the generated SQL before applying it to a local database.

**Dependencies:** Phase 1. A local SQL Server instance. The schema in `docs/database-design.md`.

**Tasks:**

- [ ] Add the EF Core packages required for SQL Server and the design-time tools.
- [ ] Add the first entities and enums, starting with user linkage, consignment, and status.
- [ ] Configure keys, required fields, unique tracking numbers, and relationships.
- [ ] Register the DbContext.
- [ ] Add the initial migration and apply it to the local `Consignly` database.
- [ ] Update the database document where the migration differs from the proposal.

**Deliverables:** A migration, a DbContext, and a local database that matches the model.

**Acceptance criteria:**

- The solution builds.
- `dotnet ef database update` creates the tables.
- Core still has no reference to EF Core.

## Phase 3: Authentication and authorization

**Objective:** Sign users in with Identity and enforce the four roles.

**Features:** Login, logout, user list for admins, and role checks.

**Technical implementation:**

- Add ASP.NET Core Identity with the existing SQL Server database.
- Seed the roles Admin, Dispatcher, DeliveryAgent, and Investigator.
- Seed one local admin account from configuration or user secrets, never from a committed password.
- Add a login page and an authorization policy set.
- Protect future pages by default and keep `/health` anonymous.

**Dependencies:** Phase 2.

**Tasks:**

- [ ] Add Identity and configure cookie authentication.
- [ ] Migrate the Identity schema.
- [ ] Seed roles and a development admin through a secret, not source control.
- [ ] Build the login screen from `docs/ui-design.md`.
- [ ] Add role-based access and tests for an anonymous and a forbidden caller.

**Deliverables:** Working local sign-in and role seed data.

**Acceptance criteria:**

- Anonymous users cannot open a protected page.
- A dispatcher cannot open user management.
- The committed configuration still contains no password.

## Phase 4: Consignment registration and management

**Objective:** Let a dispatcher register, search, open, and cancel consignments.

**Features:** FR-1 through FR-5.

**Technical implementation:**

- Application use case and DTOs for create, list, get, and cancel.
- Validation for required parties, phone, address, and a non-negative declared value.
- Thin Blazor pages and matching `/api/consignments` endpoints.
- Unique tracking number generation.

**Dependencies:** Phase 3.

**Tasks:**

- [ ] Implement create, list, detail, and cancel use cases.
- [ ] Add the list, create, and detail screens.
- [ ] Add the consignment endpoints from `docs/api-design.md`.
- [ ] Test duplicate tracking numbers and cancellation of a confirmed consignment.

**Deliverables:** Dispatcher consignment management.

**Acceptance criteria:**

- A dispatcher can create a consignment and open it again after a refresh.
- Cancel is rejected when the status does not allow it.
- An agent cannot create a consignment.

## Phase 5: Delivery assignment and tracking

**Objective:** Assign an agent and record attempts.

**Features:** FR-6 through FR-9.

**Technical implementation:**

- Assignment and attempt entities are already mapped in Phase 2, or added in a follow-up migration if they were deferred.
- Status transitions enforced in Application, not only in the UI.
- Agent-facing list of their assignments.

**Dependencies:** Phase 4.

**Tasks:**

- [ ] Assign an agent and record the assigning user.
- [ ] Record attempt outcomes and notes.
- [ ] Update consignment status only through the allowed transitions.
- [ ] Add the assignment screen and tests for an agent updating someone else's assignment.

**Deliverables:** Assignment and attempt history on the consignment.

**Acceptance criteria:**

- An agent sees only their assignments.
- A second active assignment for the same consignment is rejected.
- Failed attempts remain in history when a later attempt succeeds.

## Phase 6: Proof-of-delivery evidence

**Objective:** Store proof files outside the database and outside `wwwroot`.

**Features:** FR-10 and FR-11.

**Technical implementation:**

- Local file store rooted at `EvidenceStorage:RootPath`.
- Allow-list of JPEG, PNG, and PDF. Reject other content even when the extension matches.
- Size limit in configuration. Planned default: 5 MB.
- Authorized download endpoint. Metadata row created in the same operation as a successful save.

**Dependencies:** Phase 5.

**Tasks:**

- [ ] Implement the file store and metadata persistence.
- [ ] Add the upload action on a delivered attempt.
- [ ] Add the evidence viewer.
- [ ] Test an oversized file, a disallowed type, and an anonymous download.

**Deliverables:** Evidence metadata in SQL Server and bytes under `App_Data/evidence`.

**Acceptance criteria:**

- A delivered attempt can store a PNG and show it to an authorized user.
- The file is not available as a static URL under `wwwroot`.
- A failed upload does not leave an evidence row.

## Phase 7: Recipient confirmation

**Objective:** Record that the recipient accepted the delivery without giving every recipient an account.

**Features:** FR-12 and FR-13.

**Technical implementation:**

- Issue a confirmation token when status becomes `Delivered`.
- Public confirmation page that accepts the token and a note.
- Store the confirmation time and move status to `Confirmed`.
- Expire or rotate the token. Store only a hash of the token.

**Dependencies:** Phase 6. This phase also needs the token decision in `docs/design.md` to stay accepted.

**Tasks:**

- [ ] Generate and store a hashed confirmation token.
- [ ] Add the confirmation page.
- [ ] Reject a reused or unknown token.
- [ ] Keep attempt and evidence rows unchanged by confirmation.

**Deliverables:** A confirmation record linked to the consignment.

**Acceptance criteria:**

- A valid token confirms the delivery once.
- A second submit does not create a second confirmation.
- The token value is not stored in plaintext.

## Phase 8: Dispute management

**Objective:** Open a case and record the investigation.

**Features:** FR-14 and FR-15.

**Technical implementation:**

- Dispute and dispute-action use cases.
- Status moves to `Disputed` when a case opens and to `Resolved` when the investigator decides.
- Investigation screen shows attempts, evidence, confirmation, and actions.

**Dependencies:** Phase 7, so a dispute can be compared with confirmation. Opening a dispute before confirmation can be allowed for a delivery the recipient rejects.

**Tasks:**

- [ ] Open a dispute with a required reason.
- [ ] Add investigator actions and a resolve or reject decision.
- [ ] Build the dispute list and investigation screen.
- [ ] Test that a delivery agent cannot resolve a dispute.

**Deliverables:** Dispute cases linked to consignments.

**Acceptance criteria:**

- A consignment can have its dispute history read after resolution.
- Resolution does not delete evidence or attempts.
- Only an investigator or admin can close the case.

## Phase 9: SHA-256 hash-chained audit timeline

**Objective:** Append a verifiable history to each consignment change from Phases 4 through 8.

**Features:** FR-16 and FR-17.

**Technical implementation:**

- Audit writer inside the same transaction as the business change.
- SHA-256 over the canonical payload defined in `docs/design.md`.
- Verification use case that reports the first broken sequence.
- Timeline screen for investigators and read access for dispatchers and admins.

**Dependencies:** Phases 4 through 8, so there are real actions to record. Earlier phases can write events as soon as the writer exists; this phase completes verification and the timeline.

**Tasks:**

- [ ] Implement the canonical payload and hash writer.
- [ ] Write an event for create, assign, attempt, evidence, confirmation, and dispute actions.
- [ ] Add chain verification and the timeline screen.
- [ ] Test that editing a stored payload in the database makes verification fail.

**Deliverables:** An audit chain per consignment and a verification result.

**Acceptance criteria:**

- A new consignment has a genesis event.
- Changing an old payload without recomputing later hashes fails verification.
- The application has no update or delete path for audit events.

## Phase 10: Dashboard and reporting

**Objective:** Show operational counts from the same tables the workflows use.

**Features:** FR-18 and FR-19.

**Technical implementation:**

- One summary query for open consignments, deliveries awaiting confirmation, and open disputes.
- Dashboard page for Dispatcher and Admin.
- No chart library until a table or simple count is insufficient.

**Dependencies:** Phases 4 through 8. Audit verification is not required for the counts.

**Tasks:**

- [ ] Add the summary query and DTO.
- [ ] Build the dashboard screen.
- [ ] Confirm the counts match the list pages.

**Deliverables:** A dashboard of current operational counts.

**Acceptance criteria:**

- Creating a consignment changes the open count.
- Resolving a dispute changes the open-dispute count.
- An agent does not see the admin dashboard unless they also hold a permitted role.

## Phase 11: Testing and validation

**Objective:** Cover the rules that protect evidence and history.

**Features:** No new product feature.

**Technical implementation:**

- Unit tests for status transitions, validation, token reuse, and hash verification.
- Integration tests with a local or test SQL Server database for create-through-dispute.
- A short manual script for the UI paths in `docs/ui-design.md`.

**Dependencies:** Phases 2 through 10.

**Tasks:**

- [ ] Add unit tests for transitions and the hash chain.
- [ ] Add integration tests for the main API paths and authorization.
- [ ] Run the manual UI script and record gaps.

**Deliverables:** A test set that fails when status rules, auth, or the hash chain regress.

**Acceptance criteria:**

- `dotnet test` passes on a machine with the test database available.
- Authorization tests cover anonymous, wrong role, and permitted role.

## Phase 12: Deployment

**Objective:** Publish the single host with production-safe configuration.

**Features:** No new product feature.

**Technical implementation:**

- `dotnet publish` for `Consignly.Web`.
- Production connection string and evidence path supplied by the host environment, not by a committed file.
- HTTPS, HSTS, and Swagger disabled outside Development. Swagger is already registered only in Development.
- A SQL Server backup note and a restricted database account for the application.

**Dependencies:** Phase 11.

**Tasks:**

- [ ] Document the production settings and the publish command.
- [ ] Publish the host and run it against a non-development database.
- [ ] Confirm `/swagger` is absent and `/health` is present.
- [ ] Confirm evidence files survive an application restart.

**Deliverables:** A published build and deployment notes.

**Acceptance criteria:**

- The published app starts without a Development secret in the repository.
- A consignment created in that environment is still present after a restart.
