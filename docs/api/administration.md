# System Administration API (FE-20)

Owners: HienNN (UC-92 … UC-94), PhucNV (UC-95, UC-96) · Base path `/api/v1/admin` · every endpoint requires role `ADMIN`
(other roles get `403 MSG10`, no token `401 UNAUTHORIZED`).

| Method | Path | Purpose |
|---|---|---|
| GET | `/users?search=&role=&status=` | UC-92 list users, newest first; `search` matches email or name, `role` / `status` exact (case-insensitive) |
| GET | `/users/{id}` | UC-92 one user |
| POST | `/users/{id}/lock` | UC-93 lock with `{ "reason": "…" }` (required, ≤ 300 characters) |
| POST | `/users/{id}/unlock` | UC-93 unlock; status returns to `ACTIVE` (or `UNVERIFIED` if the email was never verified) |
| PUT | `/users/{id}/role` | UC-94 move to another built-in role `{ "role": "OWNER" }` |
| GET | `/audit-logs?action=&entityName=&actorId=&search=&from=&to=&page=&pageSize=` | UC-96 audit log, newest first |
| GET | `/audit-logs/{id}` | UC-96 one entry with the actor's role and the correlation id |
| GET | `/audit-logs/actions` | UC-96 action codes present in the log, with their entity and count (filter options) |
| GET | `/verifications?type=&page=&pageSize=` | UC-95 review queue: Mini-Houses and provider profiles waiting for a decision, oldest first |

User body: `id, email, displayName, phone, role, status, lastLoginAt, createdAt, lockedAt, lockReason`.

## Rules

- **Always one active administrator.** Locking the last `ACTIVE` admin, or giving it another role, answers
  `409 LAST_ACTIVE_ADMIN`.
- Lock and role change **sign the account out everywhere**: every refresh token is revoked in the same transaction, so
  no new access token can be issued (an access token already issued stays valid until it expires, at most 30 minutes).
  A locked account gets `403 ACCOUNT_LOCKED` at login.
- Errors: `400 MSG02` reason missing, `400 MSG03` reason too long / unknown role / bad paging or date range,
  `404 NOT_FOUND` unknown user, `409 USER_ALREADY_LOCKED`, `409 USER_NOT_LOCKED`, `409 ROLE_UNCHANGED`.
- UC-94 in Sprint 2 covers the five built-in roles (`RESIDENT`, `OWNER`, `TECHNICIAN`, `PROVIDER`, `ADMIN`); custom
  roles and per-role permission editing are not part of this sprint.

## Audit log (BR-44)

Each lock, unlock and role change writes `USER_LOCKED` (detail = reason), `USER_UNLOCKED` or `USER_ROLE_CHANGED`
(detail = `OLD -> NEW`) with entity `User`, entity id = the target account, actor = the administrator, IP and
request id, in the same transaction as the change. The application only reads the log: there is no endpoint to edit or
delete entries.

`/audit-logs` returns `{ items, page, pageSize, total }`. Filters: `action` (exact code, any letter case: features
spell codes differently, e.g. `USER_LOCKED`, `ConfirmPayment`), `entityName`, `actorId`, `search` (contained in entity id
or detail), `from` / `to` (inclusive Vietnam dates, `yyyy-MM-dd`). `page` starts at 1, `pageSize` 1–100 (default 20). Each
item carries the actor's email and name, or `null` for anonymous events. `/audit-logs/{id}` adds `actorRole` and
`correlationId` (`404 NOT_FOUND` for an unknown id).

## Verification review (UC-95)

`GET /verifications` returns `{ items, page, pageSize, total }` with items
`type (MiniHouse | ServiceProvider), id, name, address, ownerUserId, ownerName, ownerEmail, submittedAt, waitingDays,
documentCount`, oldest first; `type` must be one of the two kinds (`400 MSG03`, field `type`).

The decision stays with the owning feature: `GET /minihouses/{id}/documents`,
`GET /minihouses/{id}/documents/{documentId}/file` (uploaded private file, owner or admin) and
`POST /minihouses/{id}/review` (FE-03); `POST /providers/{id}/review` (FE-17). Both review bodies are
`{ "approved": bool, "reason": "…" }`, reason required (≤ 300) when rejecting; both notify the owner and write
`MINIHOUSE_VERIFICATION_APPROVED` / `MINIHOUSE_VERIFICATION_REJECTED` or `PROVIDER_APPROVED` / `PROVIDER_REJECTED`
(detail = name or reason) to the audit log in the same transaction. The verification status is a concurrency token: when
two administrators decide on the same file at once, the second gets `409 CONCURRENCY_CONFLICT` instead of overwriting.

While a Mini-House is `Pending` its details and documents cannot be edited (`409 MINIHOUSE_UNDER_REVIEW`), so the
administrator approves exactly what was submitted and the file keeps its place in the queue. Suspending a provider and
lifting the suspension write `PROVIDER_SUSPENDED` (detail = reason) and `PROVIDER_REINSTATED`.
