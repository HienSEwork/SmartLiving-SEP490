# Occupancy API (FE-06)

Use cases UC-OCC-01 … UC-OCC-05 · Base path `/api/v1/occupancies` · role `OWNER` only, and only for rooms of the
caller's own Mini-Houses (`403 OCCUPANCY_ACCESS_DENIED`). Web screen: **Lưu trú** (`/occupancy`).

| Method | Path | Purpose |
|---|---|---|
| GET | `/?miniHouseId=&roomId=&residentId=&status=&search=` | UC-OCC-01 / 05 stays with room, house and resident; history included |
| GET | `/{id}` | one stay |
| POST | `/assign` | UC-OCC-02 put an Active resident into a room; the stay starts `Assigned` |
| POST | `/{id}/check-in` | UC-OCC-03 `Assigned` → `Active`; the room becomes `Occupied` |
| POST | `/{id}/check-out` | UC-OCC-04 → `CheckedOut`; the resident record becomes `Inactive` (history kept) |
| POST | `/{id}/transfer` | closes the stay as `Transferred` and opens a linked one (`transferredFromId`) in the new room |
| POST | `/{id}/representative` | `{ isRepresentative }`: set or clear the room's representative |
| DELETE | `/{id}` | cancel a stay that is still `Assigned` (the resident becomes `Inactive`) |

Residents are usually added together with their room from the **Cư dân** screen (`POST /residents`), which creates the
`Assigned` stay; this screen then handles check-in, check-out, transfer and the representative.

## Rules

- Check-in needs an Active rental contract for the room (`409 CONTRACT_REQUIRED`, FE-22). Roommates live under it.
- Capacity (`409 ROOM_CAPACITY_EXCEEDED`), one current room per resident (`409 RESIDENT_ALREADY_ACTIVE`), Inactive
  rooms refused (`409 ROOM_INACTIVE`), the resident must be the owner's and Active (`403 RESIDENT_ACCESS_DENIED`,
  `409 RESIDENT_INACTIVE`).
- Dates: check-out / transfer not before check-in (`400 INVALID_OCCUPANCY_DATES`); note ≤ 300 characters.
- **One representative per room (BR-23)**, enforced by the filtered unique index `UX_Occupancies_Representative`.
  Designating a new one replaces the previous one. When the representative leaves (check-out, transfer or a
  cancelled assignment) and others still live in the room, the next one takes over automatically: someone already
  living there before someone still waiting to move in, then the longest stay. The owner can change it afterwards.
- The room returns to `Vacant` when its last current stay ends.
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
