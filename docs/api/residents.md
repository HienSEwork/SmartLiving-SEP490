# Resident API (FE-05)

Owner: LocTT (implemented by HienNN) · Use cases UC-21 … UC-24 · Base path `/api/v1/residents` · role `OWNER` only.
An owner reaches only the residents they created (BR-05, BR-16); another owner's resident answers `403`.

| Method | Path | Purpose |
|---|---|---|
| GET | `/rooms` | Rooms of the owner's active houses that can take a new resident, with `occupants`, `capacity`, `hasRepresentative` |
| GET | `?search=&status=` | UC-22 list by name; `search` matches name, phone or identity number; `status` `Active` / `Inactive` |
| GET | `/{id}` | UC-22 detail `{ resident, stays, contracts, events }`: occupancy history, contracts and every recorded change, newest first |
| POST | `/` | UC-21 add a resident **into a room** (`roomId`, `checkInDate`); the stay starts as `Assigned` |
| PUT | `/{id}` | UC-23 update an Active resident; occupancy and contracts are not changed here |
| POST | `/{id}/account/temporary-password` | UC-23 issue the temporary password again before the first sign-in; `email` (optional) corrects a mistyped sign-in |
| DELETE | `/{id}` | UC-24 remove: the resident becomes `Inactive`, history stays; a waiting (`Assigned`) room is released |

A resident always has a room: POST creates the resident and the `Assigned` occupancy in one step (the first person of an
empty room becomes its representative, BR-23), and the record becomes `Inactive` when the stay ends (check-out or a
cancelled assignment). Adding someone again with the identity number of a former tenant reactivates that record.
POST also checks the room: owner's own (`403 ROOM_ACCESS_DENIED`), in use (`409 ROOM_INACTIVE`), not full
(`409 ROOM_CAPACITY_EXCEEDED`).

Body of POST / PUT: `fullName`, `identityNo` (required), `phone`, `email`, `dateOfBirth`, `gender` (`Male` / `Female` /
`Other`), `hometownAddress`, `emergencyContactName`, `emergencyContactPhone`, `accountEmail` (optional link to an
existing **Resident** account of the mobile app).

Resident body adds `userId`, `accountEmail`, `status` and where the resident lives now: `currentRoomId`,
`currentRoomCode`, `currentMiniHouseName`, `occupancyStatus` (Assigned / Active stay) and `contractNo`,
`contractStatus` (Active or Draft contract), all `null` when there is none.

## Account and history

- **Moving out keeps the account.** The record becomes `Inactive` but an accepted link stays: `/me/home` then returns
  `roomCode: null` with `lastRoomCode`, `lastMiniHouseName`, `leftOn`; earlier bills and dues stay readable and payable,
  while reporting a repair needs a room they live in. The owner no longer reaches the identity documents.
- **Coming back** with the same identity number reuses the record and the account, and tells the account holder. The
  move-in date cannot be before the last move-out (`400`, field `checkInDate`).
- A link request nobody answered ends with the tenancy; coming back asks again. When the owner removes an accepted link
  (empty `accountEmail`), the account holder is notified.
- `awaitingFirstSignIn` is true while the temporary password was not replaced. Only then can the owner issue it again;
  afterwards `409 ACCOUNT_ALREADY_IN_USE` (the resident uses "forgot password"), and `409 RESIDENT_HAS_NO_ACCOUNT` when
  there is no account. The old password and its sessions stop working.
- `events` come from the append-only audit log (entity `Resident`): added, returned, removed, account issued / reissued,
  link requested / accepted / declined / removed. A cancelled assignment leaves the stays but not this history.
- Removing someone still waiting hands the room to a roommate when they represented it (BR-23); both are notified.
- Correcting a mistyped sign-in email also corrects the contact email when it was the same address.

## Rules

- Validation (`400`, `field` set): name required (≤ 150), identity number 12 digits (old ID card: 9), phone
  `0…` or `+84…` with 9–10 digits, valid email, birth date not in the future, known gender.
- Identity number is unique **per owner** (`409 MSG04`, field `identityNo`); another owner may record the same person.
- `accountEmail` must belong to a Resident account (`400`, field `accountEmail`) not already linked to another active
  resident of the same owner (`409 MSG04`).
- Removal is refused while the resident lives in the room (`409 RESIDENT_HAS_OCCUPANCY`: check out first) or has a
  Draft / Active contract (`409 RESIDENT_HAS_CONTRACT`) — BR-17. An inactive resident cannot be edited
  (`RESIDENT_INACTIVE`) or removed again (`RESIDENT_ALREADY_INACTIVE`).
- Occupancy (FE-06) now also enforces BR-19 on assignment: the resident must belong to the house owner
  (`403 RESIDENT_ACCESS_DENIED`) and be Active (`409 RESIDENT_INACTIVE`).
