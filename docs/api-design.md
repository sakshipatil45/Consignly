# API design

This document records the implemented registration/lookup API and the planned future workflow routes. Authentication and authorization are not implemented; the three current business endpoints are anonymous.

## Implemented first milestone

| Method | Route | Response | Purpose |
| --- | --- | --- | --- |
| POST | `/api/consignments` | `201`, `400`, or `409` | Register a consignment |
| GET | `/api/consignments/{id}` | `200` or `404` | Retrieve by Guid ID |
| GET | `/api/consignments/tracking/{trackingNumber}` | `200` or `404` | Retrieve by tracking number |
| GET | `/health` | `200` | Process health; no business data |
| GET | `/swagger` | Development only | Swagger UI, including the implemented API |

`POST /api/consignments` accepts a JSON request with required `trackingNumber`, `senderName`, `senderContact`, `recipientName`, `recipientContact`, `pickupAddress`, `deliveryAddress`, and `packageDescription` fields. Maximum lengths are 64 for tracking number, 120 for each name/contact, 500 for each address, and 1000 for package description. Inputs are trimmed; tracking numbers are also uppercased. New records have status `Registered` and UTC timestamps. A repeated normalized tracking number returns `409 Conflict`; invalid fields return `400 ValidationProblemDetails`. Missing records return `404 ProblemDetails`. Unexpected `/api` failures return a generic safe problem response.

The success response is the consignment DTO, including the generated Guid `id`, normalized tracking number, supplied party/address/description fields, status, and timestamps. A successful POST includes a `Location` header pointing to `/api/consignments/{id}`.

The automated relational and HTTP integration tests use SQLite. They do not claim SQL Server provider-specific test coverage. Local SQL Server migration and API verification are described in [database design](database-design.md).

## Planned workflow API

Future routes live under `/api` and are not implemented unless listed in the first-milestone table above. Planned protected routes will use cookie authentication when Identity is added. Responses are JSON. Errors use Problem Details. List routes accept `page` (default 1) and `pageSize` (default 20, maximum 100).

Roles: Admin, Dispatcher, DeliveryAgent, Investigator.

## Authentication

### POST `/api/auth/login`

**Description:** Sign in with email and password and issue the Identity cookie.

**Request:** `{ "email": "string", "password": "string" }`

**Response:** `200` with `{ "userId": "string", "displayName": "string", "roles": ["string"] }`. `401` when the credentials are rejected.

**Authorization:** Anonymous.

### POST `/api/auth/logout`

**Description:** Clear the authentication cookie.

**Request:** Empty body.

**Response:** `204`.

**Authorization:** Any authenticated user.

### GET `/api/auth/me`

**Description:** Return the current user and roles.

**Request:** None.

**Response:** `200` with the same shape as login. `401` when anonymous.

**Authorization:** Any authenticated user.

## Planned consignment management

The full list/detail/update/cancel contract below is still planned. The existing GET-by-ID and POST routes currently use the first-milestone DTO and the anonymous behavior documented above; they do not yet provide the future authorization or expanded detail fields.

### GET `/api/consignments`

**Description:** List consignments, newest first.

**Parameters:** `page`, `pageSize`, optional `status`, optional `trackingNumber`.

**Response:** `200` with `{ "items": [ConsignmentSummary], "page": 1, "pageSize": 20, "total": 0 }`. A summary contains id, tracking number, recipient name, status, and created time.

**Authorization:** Admin, Dispatcher, Investigator. Agents use the assignment list instead of the full register.

### GET `/api/consignments/{id}`

**Description:** Return one consignment, including parties, value, status, and current assignment id when one is active.

**Response:** `200` with `ConsignmentDetail`. `404` when it does not exist or the caller cannot see it.

**Authorization:** Admin, Dispatcher, Investigator. DeliveryAgent only when the consignment is assigned to them.

### POST `/api/consignments`

**Description:** Register a consignment and create the genesis audit event once the audit phase exists.

**Request:** Sender name, phone, and address. Recipient name, phone, and address. Description. Declared value.

**Response:** `201` with `ConsignmentDetail` and a `Location` header. `400` when validation fails.

**Authorization:** Admin, Dispatcher.

### PUT `/api/consignments/{id}`

**Description:** Update party and description details. Status is not changed through this route.

**Request:** The same fields as create.

**Response:** `200` with `ConsignmentDetail`. `400` or `404`.

**Authorization:** Admin, Dispatcher. Rejected with `409` when status is Confirmed, Resolved, or Cancelled.

### POST `/api/consignments/{id}/cancel`

**Description:** Cancel a consignment that has not been confirmed.

**Request:** `{ "reason": "string" }`

**Response:** `200` with `ConsignmentDetail`. `409` when the status forbids cancellation.

**Authorization:** Admin, Dispatcher.

## Delivery assignments

### POST `/api/consignments/{id}/assignments`

**Description:** Assign an active agent. Releases the previous active assignment.

**Request:** `{ "agentUserId": "string", "note": "string" }`

**Response:** `201` with the assignment id, agent id, and assigned time. `409` when the consignment cannot be assigned.

**Authorization:** Admin, Dispatcher.

### GET `/api/consignments/{id}/assignments`

**Description:** List assignments for one consignment, newest first.

**Response:** `200` with assignment id, agent display name, assigned time, and released time.

**Authorization:** Admin, Dispatcher, Investigator. DeliveryAgent only for their own consignment.

### GET `/api/assignments/mine`

**Description:** List the caller's active assignments.

**Parameters:** `page`, `pageSize`.

**Response:** `200` with assignment id, consignment id, tracking number, recipient name, and status.

**Authorization:** DeliveryAgent. Admin may call it and receives their own assignments, which may be empty.

## Delivery attempts

### POST `/api/assignments/{id}/attempts`

**Description:** Record an attempt against an active assignment.

**Request:** `{ "outcome": "Delivered|RecipientUnavailable|AddressIssue|Refused|Rescheduled", "notes": "string" }`

**Response:** `201` with attempt id, attempt number, outcome, and time. `409` when the assignment is not active.

**Authorization:** DeliveryAgent assigned to that assignment. Admin.

### GET `/api/consignments/{id}/attempts`

**Description:** List attempts for a consignment across assignments.

**Response:** `200` with attempt id, assignment id, number, outcome, notes, and time.

**Authorization:** Same visibility as `GET /api/consignments/{id}`.

## Evidence

### POST `/api/attempts/{id}/evidence`

**Description:** Upload one proof file for an attempt.

**Request:** `multipart/form-data` with a single `file` field.

**Response:** `201` with evidence id, content type, size, and original file name. `400` when the type or size is rejected.

**Authorization:** The assigned DeliveryAgent or Admin.

### GET `/api/evidence/{id}`

**Description:** Stream one evidence file.

**Response:** `200` with the stored content type and a file stream. `404` when the caller cannot see the parent consignment.

**Authorization:** Same visibility as the parent consignment.

### GET `/api/consignments/{id}/evidence`

**Description:** List evidence metadata for a consignment. This route does not return file bytes.

**Response:** `200` with evidence id, attempt id, file name, content type, size, and uploaded time.

**Authorization:** Same visibility as the parent consignment.

## Recipient confirmation

### POST `/api/confirmations`

**Description:** Accept a delivery with a one-time token. This route does not use a recipient account.

**Request:** `{ "token": "string", "recipientName": "string", "note": "string" }`

**Response:** `200` with confirmation id and confirmed time. `400` when the token is unknown, expired, or already used.

**Authorization:** Anonymous. The token is the credential. The response does not include sender address or evidence.

### GET `/api/consignments/{id}/confirmation`

**Description:** Read the confirmation record for a consignment.

**Response:** `200` with name, note, and time, or `204` when the delivery is not confirmed.

**Authorization:** Admin, Dispatcher, Investigator, and the assigned DeliveryAgent.

## Disputes

### GET `/api/disputes`

**Description:** List disputes, newest first.

**Parameters:** `page`, `pageSize`, optional `status`.

**Response:** `200` with dispute id, consignment id, tracking number, status, and opened time.

**Authorization:** Admin, Investigator, Dispatcher.

### POST `/api/disputes`

**Description:** Open a dispute.

**Request:** `{ "consignmentId": "string", "reason": "string" }`

**Response:** `201` with `DisputeDetail`. `409` when the consignment is cancelled.

**Authorization:** Admin, Investigator, Dispatcher.

### GET `/api/disputes/{id}`

**Description:** Return the dispute, its actions, and the related consignment id.

**Response:** `200` with `DisputeDetail`. `404` when it does not exist.

**Authorization:** Admin, Investigator, Dispatcher.

### POST `/api/disputes/{id}/actions`

**Description:** Add a note or a request for another attempt.

**Request:** `{ "actionType": "Note|RequestAttempt", "notes": "string" }`

**Response:** `201` with the action. `409` when the dispute is already closed.

**Authorization:** Admin, Investigator.

### POST `/api/disputes/{id}/resolve`

**Description:** Resolve or reject a dispute.

**Request:** `{ "decision": "Resolve|Reject", "resolutionNote": "string" }`

**Response:** `200` with `DisputeDetail`. `409` when the dispute is already closed.

**Authorization:** Admin, Investigator.

## Audit events

### GET `/api/consignments/{id}/audit`

**Description:** Return the consignment audit chain in sequence order, including previous hash and hash.

**Response:** `200` with the event list. The payload is included so an investigator can see what was hashed.

**Authorization:** Admin, Investigator, Dispatcher.

### POST `/api/audit/verify`

**Description:** Recompute one consignment chain.

**Request:** `{ "consignmentId": "string" }`

**Response:** `200` with `{ "isValid": true, "checkedCount": 0, "brokenSequenceNumber": null }`.

**Authorization:** Admin, Investigator.

## Dashboard

### GET `/api/dashboard/summary`

**Description:** Return operational counts.

**Response:** `200` with `{ "registered": 0, "assigned": 0, "awaitingConfirmation": 0, "openDisputes": 0 }`.

**Authorization:** Admin, Dispatcher.

## Shared error responses

| Status | When |
| --- | --- |
| 400 | The body failed validation |
| 401 | The caller is anonymous on a protected route |
| 403 | The caller is authenticated and not in a permitted role |
| 404 | The record does not exist, or the caller must not learn that it exists |
| 409 | The current status conflicts with the command |
| 500 | An unexpected failure. Production responses omit exception details |
