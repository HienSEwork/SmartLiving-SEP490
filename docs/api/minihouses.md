# Mini-House API (FE-03)

Owner: HienNN · Use cases UC-11 … UC-15 (UC-MH-01 … UC-MH-05) · Base path `/api/v1/minihouses`

| Method | Path | Auth | Purpose |
|---|---|---|---|
| GET | `/` | Owner, Admin | UC-12 an owner's own houses, every house for an administrator. Filters: `search`, `city`, `district`, `status`, `ownerId` (administrator) |
| GET | `/{id}` | Owner, Admin | UC-12 detail: address, coordinates, status, verification status, room counts |
| POST | `/` | Owner | UC-11 create (status `Active`, verification `Draft`), owned by the caller |
| PUT | `/{id}` | Owner | UC-13 update name, address, coordinates, description; refused while `Pending`; a new address resets `Verified` to `Draft` |
| DELETE | `/{id}` | Owner | UC-14 deactivate (status `Inactive`, history kept) |
| POST | `/{id}/activate` | Owner | reactivate an inactive house |
| GET | `/{id}/documents` | Owner, Admin | UC-15 verification documents of the house |
| POST | `/{id}/documents` | Owner | UC-15 upload a document (multipart `kind`, `file`) |
| POST | `/{id}/documents/json` | Owner | UC-15 attach a document by web address (`kind`, `fileUrl` starting with `https://` or `http://`) |
| GET | `/{id}/documents/{documentId}/file` | Owner, Admin | the private file of a document |
| DELETE | `/{id}/documents/{documentId}` | Owner | remove a document while the house is `Draft` or `Rejected` |
| POST | `/{id}/submit-verification` | Owner | UC-15 send the house for review → verification `Pending` |
| POST | `/{id}/review` | Admin | UC-95 approve (`Verified`) or reject (`Rejected`, reason required) |

Success and error bodies follow [auth.md](auth.md). Records outside the caller's scope answer `403 MINIHOUSE_ACCESS_DENIED`
or `404 NOT_FOUND` (BR-05).

## Rules implemented

- BR-10 an owner manages any number of houses; every write checks that the caller owns the house (administrators only
  read documents and review, they never file documents for an owner).
- BR-11 a house becomes `Verified` only through the administrator review; submitting needs at least one
  `Ownership`, `BusinessLicense` or `FireSafety` document (`DOCUMENTS_REQUIRED`; `Other` alone is not enough) and is
  refused while already `Pending` or `Verified`, or while the house is inactive (`MINIHOUSE_INACTIVE`).
- BR-11 what was reviewed stays what was reviewed: details and documents are frozen while `Pending`
  (`409 MINIHOUSE_UNDER_REVIEW`), documents of a `Verified` house are kept as evidence (`409 MINIHOUSE_ALREADY_VERIFIED`),
  and changing the address, ward or city of a `Verified` house returns it to `Draft` for a new review. Name, former
  district, map position and description do not affect the verification.
- **BR-12 deactivation is refused while a room is occupied or assigned to a resident waiting to move in
  (`409 MINIHOUSE_HAS_OCCUPIED_ROOMS`) or a room has an
  Active contract (`409 MINIHOUSE_HAS_ACTIVE_CONTRACTS`)**, a signed contract blocks it even before the resident
  moves in. Deactivating withdraws a pending review (back to `Draft`); a second call answers
  `409 MINIHOUSE_ALREADY_INACTIVE`. Until it is reactivated, the house takes no new or activated contract (FE-22) and no
  assignment, check-in or transfer (FE-06): `409 MINIHOUSE_INACTIVE`. Rooms, contracts, bills and history stay linked.
- BR-08 documents: PDF or JPEG / PNG / WEBP image, at most 10 MB (`FILE_TOO_LARGE`). The type is detected from the file
  content, not from its name or the client's content type (`400 INVALID_FILE_TYPE`). A link
  must be an http(s) address of at most 500 characters (`400 INVALID_DOCUMENT_LINK`). Files are stored privately and
  served only to the owner and administrators.
- BR-44 audit log: `MINIHOUSE_DEACTIVATED`, `MINIHOUSE_ACTIVATED`, `MINIHOUSE_VERIFICATION_APPROVED`,
  `MINIHOUSE_VERIFICATION_REJECTED`, `MINIHOUSE_VERIFICATION_RESET`, saved in the same transaction as the change.

## Coverage of Report 3 (FE-03)

| Report 3 item | Status | Where |
|---|---|---|
| UC-11 Create Mini-House (Draft verification, owner scope, validation) | Done | `CreateMiniHouse/`, admin-web Nhà trọ → Thêm nhà trọ |
| UC-12 View list and details (search / filter, room counts, verification state, empty result message) | Done | `ListMiniHouses/`, `GetMiniHouseById/` |
| UC-13 Update Mini-House | Done | `UpdateMiniHouse/` |
| UC-14 Deactivate (BR-12 occupied rooms **and** active contracts, audit) | Done | `DeleteMiniHouse/`, `ActivateMiniHouse/` |
| UC-15 Submit verification documents (BR-08 type and size, Pending Review, admin decision) | Done | `UploadMiniHouseDocument/`, `SubmitMiniHouseVerification/`, `ReviewMiniHouseVerification/` |

Tests: `Server/tests/SmartLiving.Tests/MiniHouses` (`MiniHouseApiTests`, `MiniHouseDeactivationTests`,
`MiniHouseIntegrityTests`) and
`Administration/VerificationReviewTests` for the review queue.
