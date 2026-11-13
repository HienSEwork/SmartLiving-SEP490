# Maintenance & Technician API (FE-10 … FE-14)

Owner: PhucNV · Backlog API-053 … API-077 · Use cases UC-45 … UC-69 · All paths under `/api/v1`, Bearer token required.

## Endpoints

| Backlog | Method | Path | Role | Purpose |
|---|---|---|---|---|
| API-053 | GET | `/maintenance/requests/rooms` | Resident | UC-45 rooms the resident currently occupies (BR-08), to choose `roomId` |
| API-053 | POST | `/maintenance/requests` | Resident | UC-45 report an issue (multipart: `roomId?`, `category`, `title`, `description`, `priority?`, `preferredTime?`, `aiDiagnosisId?`, `images[]`) |
| API-054 | GET | `/maintenance/requests?status=&priority=` | Resident, Owner, Admin | UC-46 resident: own requests · owner: managed Mini-Houses; each row has `hasPendingQuote` (a quote waits for the owner, always `false` for residents) and `residentShareDue` (resident share not collected or waived yet) |
| API-055 | GET | `/maintenance/requests/{id}` | Resident, Owner, Admin, Technician | UC-47 report, images, AI diagnosis, assignments, timeline, assessment |
| API-055 | GET | `/maintenance/requests/{id}/attachments/{attachmentId}` | Resident, Owner, Admin, Technician | UC-47 image file (report, progress or completion photo) for the viewers of the request |
| API-056 | PUT | `/maintenance/requests/{id}` | Resident | UC-48 edit while Pending and unassigned (multipart: `category`, `title`, `description`, `priority?`, `preferredTime?`, `removeAttachmentIds[]`, `images[]`) |
| API-057 | POST | `/maintenance/requests/{id}/cancel` | Resident | UC-49 cancel while Pending (`{ reason? }`) |
| API-058 | GET | `/maintenance/board?miniHouseId=&priority=&sortBy=priority\|createdAt&sortDirection=asc\|desc` | Owner, Admin | UC-50 unassigned requests (`priority asc` = Urgent first, then oldest), each with `reportImageCount` |
| API-059 | GET | `/technicians/available?specialty=` | Owner | UC-51 active + available technicians, least busy first |
| API-060 | POST | `/maintenance/requests/{id}/assign` | Owner | UC-52 `{ technicianId, scheduledAt?, note?, quoteRequired?, costLimit? }` (`quoteRequired`: the technician must have a quote approved before working; `costLimit`: expected maximum, VND) |
| API-061 | POST | `/maintenance/assignments/{id}/reassign` | Owner | UC-53 `{ technicianId, scheduledAt?, note?, reason?, quoteRequired?, costLimit? }` |
| API-062 | POST | `/maintenance/assignments/{id}/cancel` | Owner | UC-54 `{ reason? }`; request returns to Pending |
| API-063 | GET | `/maintenance/tasks/mine?status=&priority=` | Technician | UC-55 open tasks + tasks finished in the last 30 days; `hasPendingQuote` = the technician's quote waits for the owner |
| API-064 | GET | `/maintenance/tasks/{id}` | Technician | UC-56 request, images, AI diagnosis, location, progress notes |
| API-065 | POST | `/maintenance/tasks/{id}/accept` | Technician | UC-57 |
| API-066 | POST | `/maintenance/tasks/{id}/progress` | Technician | UC-58 multipart: `note`, `images[]` |
| API-067 | POST | `/maintenance/tasks/{id}/complete` | Technician | UC-59 multipart: `outcome` (Success\|Failed), `result`, `failureReason` (Failed), `images[]` (attach receipts here); no amount is reported |
| API-066b | POST | `/maintenance/tasks/{id}/quote` | Technician | `{ materialCost?, laborCost?, note }` send the owner a quote (total > 0); allowed after accepting, even when none is required |
| API-061b | POST | `/maintenance/quotes/{id}/decision` | Owner | `{ decision: Approve\|Reject, note? }` (`note` required to reject) |
| API-068 | GET | `/maintenance/history?miniHouseId=&roomId=&technicianId=&status=&from=&to=` | Owner, Admin | UC-60 (`from`/`to` = creation date, inclusive) |
| API-069 | GET | `/maintenance/history/{id}` | Owner, Admin | UC-61 full timeline with actor and timestamp |
| API-070 | GET | `/rooms/{id}/maintenance-history?category=` | Owner, Admin, Resident, Technician | UC-62 room (and equipment category) history with outcome; resident: the room they occupy · technician: rooms they were assigned work in |
| API-071 | GET | `/maintenance/history/mine` | Resident, Technician | UC-63 own requests / handled tasks |
| API-072 | POST | `/maintenance/history/{id}/assessment` | Owner | UC-64 `{ costParty: Owner\|Resident\|Shared, materialCost?, laborCost?, residentShare?, note? }` (amounts default to the approved quote; a `note` is required when they differ from it) |
| API-072b | POST | `/maintenance/history/{id}/resident-share` | Owner | `{ outcome: Collected\|Waived, note? }` record that the resident's cost share was collected, or waive it (`note` required to waive); the resident is notified |
| API-073 | POST | `/technicians` | Owner | UC-65 `{ fullName, phone, specialty, userEmail? }` |
| API-074 | GET | `/technicians?search=&specialty=&status=&availability=`, `/technicians/{id}` | Owner, Admin | UC-66 list (with open-task count) and details (with open assignments) |
| API-075 | PUT | `/technicians/{id}` | Owner | UC-67 `{ fullName, phone, specialty }` |
| API-076 | PUT | `/technicians/me/availability` | Technician | UC-68 `{ availability: Available\|Busy\|Off }` |
| API-077 | POST | `/technicians/{id}/status` | Owner | UC-69 `{ status: Active\|Inactive, phone?, specialty? }` (phone + specialty required to reactivate) |
| API-077b | POST | `/technicians/{id}/invitation` | Owner | FE-14 `{ email }` invite the technician to create their own login (one-time link, 7 days; sending again replaces the link). An email that already belongs to a free technician account is linked at once (`linked: true`) |
| API-077c | DELETE | `/technicians/{id}/invitation` | Owner | FE-14 withdraw the pending invitation |
| API-077d | POST | `/technician-invitations/preview` | Public | FE-14 `{ token }` technician name, owner name, masked email, expiry (rate limited) |
| API-077e | POST | `/technician-invitations/accept` | Public | FE-14 `{ token, password, confirmPassword }` creates an active Technician login linked to the roster entry (rate limited) |

Images: at most 5 per call, JPEG / PNG / WebP, 5 MB each. The type is recognised from the **file content** (signature bytes), not from the file
name or the client's content type: a document renamed to `photo.jpg` is rejected with `MSG03`, and an accepted image is stored and
served with the type found in its content. The attachment endpoint also sends `X-Content-Type-Options: nosniff`; a request keeps at most 5 report photos after an edit.
Enum values are case-insensitive. Stored images are private: clients load them through the attachment endpoint with
the bearer token, never by `fileUrl`.

## Life cycle

```text
Request:  Pending ─assign─► Assigned ─accept─► Accepted ─progress─► InProgress ─complete─► Completed ─assessment─► Closed
             │                  └──── cancel assignment / reassign (back to Pending / Assigned) ────┘
             └─cancel─► Cancelled
Task:     Assigned ─► Accepted ─► InProgress ─► Completed | Failed      (Cancelled when its assignment is reassigned or cancelled)
```

Every step is appended to the request timeline (`MaintenanceEvents`: action, from/to status, note, actor, time).
Progress and completion photos are attached to their timeline entry.

## Business rules

- BR-08 a resident reports only for a room they currently occupy (active occupancy); `roomId` may be omitted when there is exactly one.
- BR-31 edit (text and report photos) only while Pending and unassigned; cancel only while Pending. After assignment only
  technician notes are added. A cancellation is also written to the audit log (`MAINTENANCE_REQUEST_CANCELLED`, BR-44).
- BR-32 / BR-33 only an active, available technician of the request owner's roster, with a SmartLiving login, can be assigned;
  completed work cannot be reassigned or cancelled; a technician with open assignments cannot be deactivated.
- BR-34 a technician works only on their own active tasks and must accept before recording progress or completing.
- BR-35 completion needs a result note; a failed outcome also needs a failure reason. The request becomes Completed either way.
- BR-36 history shows who did what and when; residents and technicians see only their own records.
- Price agreement: the technician reports no amount after the work. Instead the owner may require a **quote** when assigning
  (`quoteRequired`, optional `costLimit`); the technician sends materials + labour, the owner approves or rejects it (a reason
  is required to reject) and only then can progress or completion be recorded. A quote still waiting when the assignment is
  reassigned or cancelled lapses. Quotes, the cost limit and quote events are hidden from the resident.
- BR-37 one assessment per completed request. Cost = materials + labour finalised by the owner; each defaults to the approved
  quote of the completed assignment and any difference from it needs a note (records from before quotes fall back to the
  technician's old figures).
  Owner → resident share 0 · Resident → resident pays all · Shared → `0 < residentShare < amount`.
- BR-05 data scope: records outside the caller's scope answer `404 NOT_FOUND`.
- Notifications (FE-19): owner on new/cancelled request, accept and completion; technician on assign, reassign and cancel;
  resident on assign, reassign, assignment cancellation, accept, completion and on a resident cost share.
- FE-11, FE-12 (accept, complete) and FE-13 (resident cost share) notifications go through `INotificationService` after the change is committed: the recipient's preferences
  (UC-90) apply and a delivery failure is only logged, never undoing the assignment (CR12). Cancelling an assignment is
  written to the audit log (`MAINTENANCE_ASSIGNMENT_CANCELLED`, BR-44), and so are technician status changes
  (`TECHNICIAN_DEACTIVATED`, `TECHNICIAN_REACTIVATED`, UC-69).
- The resident cost share (BR-37) is collected by the owner directly: the assessment starts it as `Pending` (`shareStatus`), and
  the owner records `Collected` or `Waived` (with a reason). Both are on the timeline and in the audit log
  (`MAINTENANCE_RESIDENT_SHARE_COLLECTED`, `MAINTENANCE_RESIDENT_SHARE_WAIVED`).
- FE-23 link: a `Pending` share is added to the resident's next **new** monthly due of the contract for the same room as
  `otherAmount` (shown in the due preview) and becomes `Billed` (`monthlyDueId`, `billedAt`); a due that already
  exists never gets it. It becomes `Collected` when that due is paid in full and `Pending` again when the due is deleted.
  A billed share cannot be settled by hand (`INVALID_STATUS`). Payments reaches it only through
  `IMaintenanceChargeRepository` (Infrastructure), never the Maintenance feature.

## Errors

`{ "success": false, "code", "message", "field" }` — `MSG02` required, `MSG03` invalid, `MSG04` duplicate (Report 3 §5.3), plus:

| Code | Status | When |
|---|---|---|
| `ROOM_NOT_OCCUPIED` | 403 | resident does not occupy the room |
| `REQUEST_LOCKED` | 409 | edit after assignment |
| `INVALID_STATUS` | 409 | action not allowed in the current request / task / technician status |
| `TECHNICIAN_INACTIVE`, `TECHNICIAN_UNAVAILABLE`, `TECHNICIAN_NO_ACCOUNT` | 409 | technician cannot take the assignment |
| `ASSIGNMENT_COMPLETED` | 409 | reassign / cancel completed work |
| `TASK_NOT_ASSIGNED_TO_YOU` | 403 | another technician's task |
| `TASK_NOT_ACCEPTED` | 409 | progress / complete before accepting |
| `QUOTE_REQUIRED` | 409 | progress / completion before any quote was sent although the owner required one |
| `QUOTE_NOT_APPROVED` | 409 | the quote is waiting for the owner or was rejected |
| `QUOTE_PENDING` | 409 | a new quote while the previous one is undecided |
| `TASK_CLOSED` | 409 | the task's assignment was reassigned or cancelled |
| `TECHNICIAN_HAS_OPEN_TASKS` | 409 | deactivate with incomplete assignments |
| `TECHNICIAN_ROLE_REQUIRED` | 400 | linked account is not a Technician (BR-16) |
| `TECHNICIAN_ALREADY_LINKED` | 409 | inviting a technician that already has a login |
| `EMAIL_IN_USE` | 409 | the invited email belongs to an account with another role, or already has an account when accepting |
| `INVITATION_INVALID` | 400 | unknown, used, revoked or expired invitation link (one answer for all) |
| `PASSWORD_POLICY`, `PASSWORD_MISMATCH` | 400 | invitation password: 8–128 characters with letters and numbers; confirmation differs |
| `CONCURRENCY_CONFLICT` | 409 | the request was changed at the same time by someone else |
