# Occupancy API (FE-06)

Use cases UC-OCC-01 … UC-OCC-05 · Base path `/api/v1/occupancies` · role `OWNER` only, and only for rooms of the
caller's own Mini-Houses (`403 OCCUPANCY_ACCESS_DENIED`). Web screen: **Lưu trú** (`/occupancy`).

| Method | Path | Purpose |
|---|---|---|
| GET | `/?miniHouseId=&roomId=&residentId=&status=&search=` | UC-OCC-01 / 05 stays with room, house and resident; history included |
| GET | `/{id}` | one stay |
| POST | `/assign` | UC-OCC-02 put an Active resident into a room; the stay starts `Assigned` |
| POST | `/{id}/check-in` | UC-OCC-03 `Assigned` → `Active`; the room becomes `Occupied` |
| GET | `/{id}/departure` | what to settle before someone leaves: `{ isRepresentative, successors, stayingCount, heldContract, unpaidCount, unpaidAmount, pendingRepairAmount }` (repair costs this person bears, not on a due and not collected: those on a contract they hold, and those they reported that are on no contract) |
| POST | `/{id}/check-out` | UC-OCC-04 `Active` → `CheckedOut`; the resident record becomes `Inactive` (history and account kept); optional `nextRepresentativeOccupancyId` |
| POST | `/{id}/transfer` | closes the stay as `Transferred` and opens a linked one (`transferredFromId`) in the new room; optional `nextRepresentativeOccupancyId` for the old room. A stay still `Assigned` just gets the other room (no stay is kept for the first one) |
| POST | `/{id}/representative` | `{ isRepresentative }`: give the role, or hand it to the next roommate |
| PUT | `/{id}/temporary-residence` | `{ note }`: temporary-residence registration of a current stay |
| DELETE | `/{id}` | cancel a stay that is still `Assigned` (the resident becomes `Inactive`); `409 RESIDENT_HAS_CONTRACT` while they hold a Draft or Active contract (BR-17) |

Residents are usually added together with their room from the **Cư dân** screen (`POST /residents`), which creates the
`Assigned` stay; this screen then handles check-in, check-out, transfer and the representative.

## Rules

- Check-in needs an Active rental contract for the room (`409 CONTRACT_REQUIRED`, FE-22). Roommates live under it, but
  nobody new moves in once its holder has left the room (`409 CONTRACT_HOLDER_LEFT`): the contract is moved to someone
  living there first. A holder who signed and has not arrived yet does not block roommates.
- Capacity (`409 ROOM_CAPACITY_EXCEEDED`), one current room per resident (`409 RESIDENT_ALREADY_ACTIVE`), Inactive
  rooms refused (`409 ROOM_INACTIVE`), the resident must be the owner's and Active (`403 RESIDENT_ACCESS_DENIED`,
  `409 RESIDENT_INACTIVE`).
- Dates: check-out / transfer not before check-in, check-in not before the person's last move-out
  (`400 INVALID_OCCUPANCY_DATES`); check-in, check-out and transfer are recorded when they happen, never in the future
  (`400 DATE_IN_FUTURE`). Note ≤ 300 characters.
- Check-out is for people who moved in (`409 OCCUPANCY_NOT_CHECKED_IN` otherwise: cancel the assignment).
- **One representative per room (BR-23)**, enforced by the filtered unique index `UX_Occupancies_Representative`.
  The first person of a room gets the role. While people live in the room it is one of them
  (`409 REPRESENTATIVE_NOT_LIVING`): whoever moves in first takes over from a representative still on the way.
  Designating a new one replaces the previous one; the role can be handed over but not dropped
  (`409 REPRESENTATIVE_REQUIRED`). When the representative leaves, the roommate the owner chose takes over
  (`400 INVALID_REPRESENTATIVE` if they do not live there), else someone already living there before someone still
  waiting to move in, then the longest stay.
- A stay changed elsewhere meanwhile answers `409 CONCURRENCY_CONFLICT`.
- The room returns to `Vacant` when nobody lives in it any more; people still waiting do not occupy it.
- Every change (assigned, changed, cancelled, checked in / out, transferred, representative given / ended, temporary
  residence) is written to the resident's history (`GET /residents/{id}` → `events`), and the people concerned who have
  an account are notified in the app.
- Closing meter readings are recorded on **Chỉ số điện nước** (FE-07 / FE-08, transfer readings there); the check-out
  and transfer dialogs link to it.

## Coverage of the use cases

| Use case | Where |
|---|---|
| UC-OCC-01 View room occupancy | tabs *Chờ nhận phòng / Đang lưu trú*, KPIs (rooms occupied, rooms with a representative) |
| UC-OCC-02 Assign resident to room | `POST /residents` (Cư dân screen) or `POST /assign`; cancel with `DELETE /{id}` |
| UC-OCC-03 Check in | *Nhận phòng* dialog |
| UC-OCC-04 Check out | *Trả phòng* dialog (BR-23 hand-over shown when the representative leaves) |
| UC-OCC-05 Check-in / check-out history | tab *Đã trả / chuyển* and *Chi tiết* |
