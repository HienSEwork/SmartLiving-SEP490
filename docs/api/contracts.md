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
| GET | `/{id}/holder-change` | who can take the contract over, from which day, and what the holder still owes; saves nothing |
| POST | `/{id}/holder-change` | move an **Active** contract to another person of the room `{ residentId, reason }` (reason required, ≤ 200) |
| POST | `/{id}/terminate` | UC-106 end a Draft or Active contract `{ reason }` (required, ≤ 300) |

Contract body: `id, contractNo (HD-yyyy-NNNN), miniHouseId, miniHouseName, roomId, roomCode, residentId, residentName,
residentPhone, startDate, endDate, monthlyRent, depositAmount, paymentDueDay, terms, status, renewedFromId,
terminationReason, terminatedAt, createdAt, updatedAt, holderLeft`. `holderLeft`: the contract is Active but its holder
left the room, so it has to be moved to someone who stays, or ended. Status: `Draft → Active → Renewed | Terminated`.

## Rules

- The room and the resident belong to the caller (BR-19); an inactive room or resident is refused.
- **One Active contract per room** (BR-47, index `UX_Contracts_ActiveRoom`): creating a draft whose dates overlap the
  Active contract, or activating while another contract of the room is Active, answers `409 CONTRACT_OVERLAP`.
  A draft for the following period may be prepared and activated once the current contract ends or is terminated.
- **No day is charged twice** (BR-48): a contract cannot start before the last day charged under an ended contract of the
  room (`409 CONTRACT_OVERLAP`, field `startDate`). That day is the end date when it expired, else the day it was ended or
  its holder left; the next tenant may start on it. A contract nobody ever moved in under does not count.
- A room or house that is closed gets no contract: create, activate and renew answer `409 ROOM_INACTIVE` or
  `409 MINIHOUSE_INACTIVE`.
- Validation (`400`, field set): end after start, rent > 0, deposit ≥ 0, due day 1–28, terms ≤ 4000, deposit date not
  in the future, payment method `Cash` or `BankTransfer`.
- Renewal: the successor starts the day after the current end date and copies rent, deposit, due day and terms unless
  given. The current contract leaves Active before the successor is inserted, in one transaction. The new end date is
  after today, the contract has started (`409 CONTRACT_NOT_STARTED`: a renewal is not renewed again before it begins) and
  its holder still lives in the room (`409 CONTRACT_HOLDER_LEFT`).
- **Change of holder** (the person named on the contract leaves suddenly, or hands it over; nobody has to move out first):
  the contract ends and a successor runs for the rest of the term with the same rent, deposit, payment day and terms.
  - The new holder lives in the room or is about to move in (`409 HOLDER_NOT_IN_ROOM`). Only Active contracts
    (`409 CONTRACT_NOT_ACTIVE`) with time left (`409 CONTRACT_TERM_TOO_SHORT`).
  - The successor starts the day after the holder left, or tomorrow when they still live there, or on the first move-in
    of the others when the holder never came; never inside a month already billed to the old holder. So each day is
    charged once, and the room's one utility bill of that month goes to whoever holds the contract at its end. People can
    still check in before that start: the room stays let.
  - Debts stay on the old contract with the old holder; the deposit stays with the room (agreed between the two).
  - A contract renewed early is handed over together with the one still in force, each on its own terms.
  - Both are notified; `CONTRACT_HOLDER_CHANGED` in the contract history, and an entry in both residents' histories.
- What the holder still owes is shown before a change of holder (`unpaidCount`, `unpaidAmount`, `pendingRepairAmount`: repair
  costs they bear that are not on a due yet) and kept in the history when the contract ends.
- A draft has no deposit to settle (`400`, field `depositRefunded`). Ending a renewal also ends every contract it renewed
  that is still in force.
- A contract changed elsewhere meanwhile answers `409 CONCURRENCY_CONFLICT`.
- Termination is refused with `409 OCCUPANCY_STILL_ACTIVE` while the named resident is checked in to the room.
- **Check-in needs an Active contract for the room** (BR-20, FE-06): `409 CONTRACT_REQUIRED`. Roommates live under
  the contract of the responsible resident.
- History: each change writes the audit log (entity `RentalContract`): `CONTRACT_CREATED`, `CONTRACT_ACTIVATED`
  (detail = deposit amount, date and method), `CONTRACT_RENEWED`, `CONTRACT_TERMINATED` (detail = reason).
- The resident is notified on activation, renewal and termination when they have an app account.
