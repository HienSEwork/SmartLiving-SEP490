# Rental Contract API (FE-22)

Owner: HienNN · Use cases UC-102 … UC-106 · Base path `/api/v1/contracts` · every endpoint requires role `OWNER`
and only reaches contracts of the caller's own Mini-Houses (BR-05): another owner's contract answers `403`.

| Method | Path | Purpose |
|---|---|---|
| GET | `?status=&miniHouseId=&roomId=&residentId=&search=` | UC-103 list, newest first; `search` matches contract number, room code or resident name |
| GET | `/{id}` | UC-103 detail |
| GET | `/{id}/history` | UC-103 status history (BR-47), oldest first: `action`, `detail`, `actorName`, `createdAt` |
| POST | `/` | UC-102 create a **Draft** `{ roomId, residentId, startDate, endDate, monthlyRent, depositAmount, paymentDueDay, terms? }` |
| POST | `/{id}/activate` | UC-104 record the deposit and make the Draft **Active** `{ depositAmount, depositReceivedOn, paymentMethod: "Cash" \| "BankTransfer", note? }` |
| POST | `/{id}/renew` | UC-105 mark **Renewed** and create an Active successor `{ newEndDate, monthlyRent?, depositAmount?, paymentDueDay?, terms? }` |
| POST | `/{id}/terminate` | UC-106 end a Draft or Active contract `{ reason }` (required, ≤ 300) |

Contract body: `id, contractNo (HD-yyyy-NNNN), miniHouseId, miniHouseName, roomId, roomCode, residentId, residentName,
residentPhone, startDate, endDate, monthlyRent, depositAmount, paymentDueDay, terms, status, renewedFromId,
terminationReason, terminatedAt, createdAt, updatedAt`. Status: `Draft → Active → Renewed | Terminated`.

## Rules

- The room and the resident belong to the caller (BR-19); an inactive room or resident is refused.
- **One Active contract per room** (BR-47, index `UX_Contracts_ActiveRoom`): creating a draft whose dates overlap the
  Active contract, or activating while another contract of the room is Active, answers `409 CONTRACT_OVERLAP`.
  A draft for the following period may be prepared and activated once the current contract ends or is terminated.
- Validation (`400`, field set): end after start, rent > 0, deposit ≥ 0, due day 1–28, terms ≤ 4000, deposit date not
  in the future, payment method `Cash` or `BankTransfer`.
- Renewal: the successor starts the day after the current end date and copies rent, deposit, due day and terms unless
  given. The current contract leaves Active before the successor is inserted, in one transaction.
- Termination is refused with `409 OCCUPANCY_STILL_ACTIVE` while the named resident is checked in to the room.
- **Check-in needs an Active contract for the room** (BR-20, FE-06): `409 CONTRACT_REQUIRED`. Roommates live under
  the contract of the responsible resident.
- History: each change writes the audit log (entity `RentalContract`): `CONTRACT_CREATED`, `CONTRACT_ACTIVATED`
  (detail = deposit amount, date and method), `CONTRACT_RENEWED`, `CONTRACT_TERMINATED` (detail = reason).
- The resident is notified on activation, renewal and termination when they have an app account.
