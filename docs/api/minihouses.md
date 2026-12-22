# Mini-House API (FE-03)

Owner: HienNN · Use cases UC-11 … UC-15 (UC-MH-01 … UC-MH-05) · Base path `/api/v1/minihouses`

| Method | Path | Auth | Purpose |
|---|---|---|---|
| GET | `/` | – | UC-12 public catalogue of active houses; `?myHouses=true` (owner) lists the caller's houses. Filters: `search`, `city`, `district`, `status`, `ownerId` |
| GET | `/{id}` | – | UC-12 detail: address, coordinates, status, verification status, room counts |
| POST | `/` | Owner | UC-11 create (status `Active`, verification `Draft`), owned by the caller |
| PUT | `/{id}` | Owner | UC-13 update name, address, coordinates, description; `409 MINIHOUSE_UNDER_REVIEW` while verification is `Pending`; changing the address of a `Verified` house makes it `Draft` again (BR-11) |
| DELETE | `/{id}` | Owner | UC-14 deactivate (status `Inactive`, history kept) |
| POST | `/{id}/activate` | Owner | reactivate an inactive house |
| GET | `/{id}/documents` | Owner, Admin | UC-15 verification documents of the house |
| POST | `/{id}/documents` | Owner, Admin | UC-15 upload a document (multipart `kind`, `file`) |
| POST | `/{id}/documents/json` | Owner, Admin | UC-15 attach a document by URL (`kind`, `fileUrl`) |
| GET | `/{id}/documents/{documentId}/file` | Owner, Admin | the private file of a document |
| DELETE | `/{id}/documents/{documentId}` | Owner, Admin | remove a document while the house can still be edited |
| POST | `/{id}/submit-verification` | Owner, Admin | UC-15 send the house for review → verification `Pending` |
| POST | `/{id}/review` | Admin | UC-95 approve (`Verified`) or reject (`Rejected`, reason required) |

Success and error bodies follow [auth.md](auth.md). Records outside the caller's scope answer `403 MINIHOUSE_ACCESS_DENIED`
or `404 NOT_FOUND` (BR-05).

## Rules implemented

- BR-10 an owner manages any number of houses; every write checks that the caller owns the house (administrators may
  read documents and review).
- BR-11 a house becomes `Verified` only through the administrator review; submitting needs at least one document
  (`DOCUMENTS_REQUIRED`) and is refused while already `Pending` or `Verified`. Changing the address, ward or city of a
  `Verified` house returns it to `Draft` (audit `MINIHOUSE_VERIFICATION_RESET`): the owner adds documents for the new address
  and submits again. Name, description, coordinates, the old district and filling in an empty ward or city keep the approval.
- **BR-12 deactivation is refused while a room is occupied (`409 MINIHOUSE_HAS_OCCUPIED_ROOMS`) or a room has an
  Active contract (`409 MINIHOUSE_HAS_ACTIVE_CONTRACTS`)**, a signed contract blocks it even before the resident
  moves in. Deactivated houses leave the public catalogue; rooms, contracts, bills and history stay linked.
- BR-08 documents: PDF or JPEG / PNG / WEBP image, at most 10 MB (`FILE_TOO_LARGE`). The type is detected from the file
  content, not from its name or the client's content type (`400 INVALID_FILE_TYPE`). Files are stored privately and
  served only to the owner and administrators.
- BR-44 audit log: `MINIHOUSE_DEACTIVATED`, `MINIHOUSE_ACTIVATED`, `MINIHOUSE_VERIFICATION_APPROVED`,
  `MINIHOUSE_VERIFICATION_REJECTED`, saved in the same transaction as the change.

## Coverage of Report 3 (FE-03)

| Report 3 item | Status | Where |
|---|---|---|
| UC-11 Create Mini-House (Draft verification, owner scope, validation) | Done | `CreateMiniHouse/`, admin-web Nhà trọ → Thêm nhà trọ |
| UC-12 View list and details (search / filter, room counts, verification state, empty result message) | Done | `ListMiniHouses/`, `GetMiniHouseById/` |
| UC-13 Update Mini-House | Done | `UpdateMiniHouse/` |
| UC-14 Deactivate (BR-12 occupied rooms **and** active contracts, audit) | Done | `DeleteMiniHouse/`, `ActivateMiniHouse/` |
| UC-15 Submit verification documents (BR-08 type and size, Pending Review, admin decision) | Done | `UploadMiniHouseDocument/`, `SubmitMiniHouseVerification/`, `ReviewMiniHouseVerification/` |

Tests: `Server/tests/SmartLiving.Tests/MiniHouses` (`MiniHouseApiTests`, `MiniHouseDeactivationTests`) and
`Administration/VerificationReviewTests` for the review queue.
