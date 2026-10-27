# Resident API (FE-05)

Owner: LocTT (implemented by HienNN) · Use cases UC-21 … UC-24 · Base path `/api/v1/residents` · role `OWNER` only.
An owner reaches only the residents they created (BR-05, BR-16); another owner's resident answers `403`.

| Method | Path | Purpose |
|---|---|---|
| GET | `?search=&status=` | UC-22 list by name; `search` matches name, phone or identity number; `status` `Active` / `Inactive` |
| GET | `/{id}` | UC-22 detail `{ resident, stays, contracts }`: occupancy history and contracts, newest first |
| POST | `/` | UC-21 add a resident (no room yet) |
| PUT | `/{id}` | UC-23 update an Active resident; occupancy and contracts are not changed here |
| DELETE | `/{id}` | UC-24 remove: the resident becomes `Inactive`, history stays |

Body of POST / PUT: `fullName`, `identityNo` (required), `phone`, `email`, `dateOfBirth`, `gender` (`Male` / `Female` /
`Other`), `hometownAddress`, `emergencyContactName`, `emergencyContactPhone`, `accountEmail` (optional link to an
existing **Resident** account of the mobile app).

Resident body adds `userId`, `accountEmail`, `status` and where the resident lives now: `currentRoomId`,
`currentRoomCode`, `currentMiniHouseName`, `occupancyStatus` (Assigned / Active stay) and `contractNo`,
`contractStatus` (Active or Draft contract), all `null` when there is none.

## Rules

- Validation (`400`, `field` set): name required (≤ 150), identity number 12 digits (old ID card: 9), phone
  `0…` or `+84…` with 9–10 digits, valid email, birth date not in the future, known gender.
- Identity number is unique **per owner** (`409 MSG04`, field `identityNo`); another owner may record the same person.
- `accountEmail` must belong to a Resident account (`400`, field `accountEmail`) not already linked to another active
  resident of the same owner (`409 MSG04`).
- Removal is refused while the resident has a room (`409 RESIDENT_HAS_OCCUPANCY`: check out or cancel the assignment)
  or a Draft / Active contract (`409 RESIDENT_HAS_CONTRACT`) — BR-17. An inactive resident cannot be edited
  (`RESIDENT_INACTIVE`) or removed again (`RESIDENT_ALREADY_INACTIVE`).
- Occupancy (FE-06) now also enforces BR-19 on assignment: the resident must belong to the house owner
  (`403 RESIDENT_ACCESS_DENIED`) and be Active (`409 RESIDENT_INACTIVE`).
