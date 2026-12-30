# Maintenance & Technician API (FE-10 … FE-14)

Owner: PhucNV · Backlog API-053 … API-077 · Use cases UC-45 … UC-69 · All paths under `/api/v1`, Bearer token required.

## Endpoints

| Backlog | Method | Path | Role | Purpose |
|---|---|---|---|---|
| API-053 | GET | `/maintenance/requests/rooms` | Resident | UC-45 rooms the resident currently occupies (BR-08), to choose `roomId` |
| API-053 | POST | `/maintenance/requests` | Resident | UC-45 report an issue (multipart: `roomId?`, `category`, `title`, `description`, `priority?`, `preferredTime?`, `aiDiagnosisId?`, `images[]`) |
| API-054 | GET | `/maintenance/requests?status=&priority=` | Resident, Owner, Admin | UC-46 resident: own requests and, for the room head, the room's requests · owner: managed Mini-Houses; each row has `hasPendingQuote` (a quote waits for the owner, always `false` for residents), `residentShareDue` (resident share not collected or waived yet), `shareDebtorName` (who owes it: the contract holder it is charged to, else whoever agreed, else the reporter; `null` for residents) and `costConsent` (BR-38: `WaitingResident`, `ResidentDisagreed`, `Unagreed` or `null`) |
| API-055 | GET | `/maintenance/requests/{id}` | Resident, Owner, Admin, Technician | UC-47 report, images, AI diagnosis, assignments, timeline, assessment |
| API-055 | GET | `/maintenance/requests/{id}/attachments/{attachmentId}` | Resident, Owner, Admin, Technician | UC-47 image file (report, progress or completion photo) for the viewers of the request |
| API-056 | PUT | `/maintenance/requests/{id}` | Resident | UC-48 edit while Pending and unassigned (multipart: `category`, `title`, `description`, `priority?`, `preferredTime?`, `removeAttachmentIds[]`, `images[]`) |
| API-057 | POST | `/maintenance/requests/{id}/cancel` | Resident | UC-49 cancel while Pending (`{ reason? }`) |
| API-057c | POST | `/maintenance/requests/{id}/reject` | Owner | `{ reason }` turn down a Pending request (duplicate, not a fault, not the owner's duty); status `Rejected`, the resident is notified |
| API-057d | POST | `/maintenance/requests/{id}/priority` | Owner | `{ priority, reason? }` correct the priority while Pending … InProgress; raising it to High/Urgent sends the urgent alert; lowering it needs a `reason`, sent to the resident |
| API-058 | GET | `/maintenance/board?miniHouseId=&priority=&sortBy=priority\|createdAt&sortDirection=asc\|desc` | Owner, Admin | UC-50 unassigned requests (`priority asc` = Urgent first, then oldest), each with `reportImageCount` |
| API-059 | GET | `/technicians/available?specialty=` | Owner | UC-51 active + available technicians, least busy first |
| API-059b | GET | `/maintenance/technicians/{id}/busy-slots?from=&to=` | Owner | `[{ start, end }]` times one of the owner's technicians is booked with **any** owner (accepted or in-progress work; from the appointment until the working time the technician gave plus 30 minutes of rest), plus the busy times the technician entered, without saying which is which or whose work it is. Range at most 31 days. The assign screen locks these times |
| API-060 | POST | `/maintenance/requests/{id}/assign` | Owner | UC-52 `{ technicianId, scheduledAt?, note?, quoteRequired?, costLimit? }` (`quoteRequired`: the technician must have a quote approved before working; `costLimit`: expected maximum, VND) |
| API-061 | POST | `/maintenance/assignments/{id}/reassign` | Owner | UC-53 `{ technicianId, scheduledAt?, note?, reason?, quoteRequired?, costLimit? }` |
| API-062 | POST | `/maintenance/assignments/{id}/cancel` | Owner | UC-54 `{ reason? }`; request returns to Pending |
| API-062b | POST | `/maintenance/assignments/{id}/reschedule` | Owner | `{ scheduledAt }` move the appointment of the current technician until the work starts; technician, accepted length, quote and resident consent are kept; technician and resident are notified (timeline `Rescheduled`) |
| API-063 | GET | `/maintenance/tasks/mine?status=&priority=` | Technician | UC-55 open tasks + tasks finished in the last 30 days; `hasPendingQuote` = the technician's quote waits for the owner; `awaitingResident` = the approved quote waits for the resident (BR-38); `needsQuote` = the owner requires a quote and none is waiting or approved |
| API-064 | GET | `/maintenance/tasks/{id}` | Technician | UC-56 request, images, AI diagnosis, location, progress notes |
| API-065 | POST | `/maintenance/tasks/{id}/accept` | Technician | UC-57 `{ durationMinutes }` how long the technician expects the work to take (required, 30 to 480); it cannot be changed afterwards. Returned as `durationMinutes` in the task and in the request's assignments (`null` until accepted; work accepted before this rule counts as 120) |
| API-066 | POST | `/maintenance/tasks/{id}/progress` | Technician | UC-58 multipart: `note`, `images[]` |
| API-067 | POST | `/maintenance/tasks/{id}/complete` | Technician | UC-59 multipart: `outcome` (Success\|Failed), `result` (required for Success), `failureCode` (Failed: MissingParts\|MissingTools\|NeedsReplacement\|WrongSpecialty\|UnknownCause\|NoAccess\|CostNotAgreed\|Other), `failureReason` = its detail (required for MissingParts, MissingTools and Other), `images[]` (at least one photo for Success; attach receipts here); no amount is reported |
| API-066b | POST | `/maintenance/tasks/{id}/quote` | Technician | `{ materialCost?, laborCost?, note }` send the owner a quote (total > 0); allowed after accepting, even when none is required |
| API-061b | POST | `/maintenance/quotes/{id}/decision` | Owner | `{ decision: Approve\|Reject, note?, costParty?, residentShare?, proceedNow? }` (`note` required to reject). Approving says who pays (`costParty` Owner by default, Resident, or Shared with `residentShare`); a resident share waits for the resident unless `proceedNow` (urgent work) |
| API-061c | POST | `/maintenance/quotes/{id}/resident-response` | Resident | BR-38 `{ decision: Agree\|Disagree, note?, residentShare? }` answer the owner's request to pay part of an approved quote (`note` required to disagree; `residentShare` = the amount seen, `COST_CHANGED` if it changed) |
| API-061d | POST | `/maintenance/quotes/{id}/cost-share` | Owner | BR-38 `{ action: Revise\|Proceed, costParty?, residentShare?, note? }` after a refusal: change the split once, or let the repair go ahead; `Proceed` is also allowed when the resident has not answered in 1 day |
| API-068 | GET | `/maintenance/history?miniHouseId=&roomId=&technicianId=&status=&from=&to=` | Owner, Admin | UC-60 (`from`/`to` = creation date in Vietnam time, inclusive) |
| API-069 | GET | `/maintenance/history/{id}` | Owner, Admin | UC-61 full timeline with actor and timestamp |
| API-070 | GET | `/rooms/{id}/maintenance-history?category=` | Owner, Admin, Resident, Technician | UC-62 room (and equipment category) history with outcome; resident: the room they occupy, with an empty `description` on requests reported by others · technician: rooms they were assigned work in |
| API-071 | GET | `/maintenance/history/mine` | Resident, Technician | UC-63 resident: own requests and, for the room head, the room's requests they answer for (as in API-054) · technician: handled tasks |
| API-072 | POST | `/maintenance/history/{id}/assessment` | Owner | UC-64 `{ costParty: Owner\|Resident\|Shared, materialCost?, laborCost?, residentShare?, note? }` (amounts default to the approved quote; a `note` is required when they differ from it, or when the resident pays more than the share set with the approved quote) |
| API-072c | POST | `/maintenance/history/{id}/assessment/resident-response` | Resident | BR-38 `{ decision: Agree\|Disagree, note?, residentShare? }` confirm or dispute a cost assessed above what was agreed before the repair; agreeing closes the record |
| API-072d | POST | `/maintenance/history/{id}/assessment/close` | Owner | BR-38 `{ note? }` close without the resident's agreement after a dispute or 1 day without answer; the share becomes `Unagreed` (never billed automatically) |
| API-072b | POST | `/maintenance/history/{id}/resident-share` | Owner | `{ outcome: Collected\|Waived, note? }` record that the resident's cost share was collected, or waive it (`note` required to waive), also for an `Unagreed` share; the resident is notified |
| API-073 | POST, GET, DELETE | `/technicians`, `/technicians/invitations`, `/technicians/invitations/{invitationId}` | Owner | UC-65 `{ email }` only: invites the technician and returns `{ invitation, existingAccount, emailSent }` (201). A new email gets a one-time link (7 days) to enter their own name, phone, specialty and password (API-077e); an email of a technician account gets an in-app invitation instead (API-077f). The roster entry is created only when the technician accepts, from their own profile. Sending again to the same email replaces the link. `GET` lists the pending invitations to new technicians (`{ id, email, technicianId, createdAt, expiresAt, expired }`, expired ones kept so they can be sent again); `DELETE` withdraws one |
| API-074 | GET | `/technicians?search=&specialty=&status=&availability=`, `/technicians/{id}` | Owner, Admin | UC-66 list (with open-task count) and details (with open assignments) |
| API-075 | PUT | `/profile` | Technician | UC-08 `{ displayName, phone, specialty }` (see profile API). A technician in at least one team edits name, phone and specialty on My profile; the account and every owner roster entry are updated together. Phone is required while in a team; an empty specialty keeps the current one. `GET /profile` returns `specialty` for these accounts. Owners cannot edit it (there is no `PUT /technicians/{id}`) |
| API-076 | GET, PUT | `/technicians/me`, `/technicians/me/availability` | Technician | UC-68 `{ availability: Available\|Busy\|Off }`. Returns `{ fullName, email, phone, specialty, availability, openTaskCount, teams[] }`, one team per owner the login works for; profile and availability are the same for all of them (`specialty` is null while the account is in no team) |
| API-076b | GET, POST, DELETE | `/maintenance/technicians/me/busy-times`, `/{id}` | Technician | Times the technician is not free. POST `{ start, end, note? }` (30 minutes to 31 days, at most 180 days ahead; a whole day = midnight to midnight). GET lists those not over yet. They block new appointments for every owner the login works for; the note is only returned to the technician |
| API-077 | POST | `/technicians/{id}/status` | Owner | UC-69 `{ status: Active\|Inactive }`. Deactivation is refused while work is open (BR-32); reactivation needs nothing else because the profile is the technician's own |
| API-077b | POST | `/technicians/{id}/invitation` | Owner | FE-14 `{ email }` for a roster entry added before invitations worked by email only (shown as "Chưa có tài khoản"). Same answers as API-073; on acceptance that entry is linked and takes the technician's profile, so its history is kept |
| API-077c | DELETE | `/technicians/{id}/invitation` | Owner | FE-14 withdraw the pending invitation of such an old entry |
| API-077d | POST | `/technician-invitations/preview` | Public | FE-14 `{ token }` owner name, masked email, expiry; for an old entry also the name, phone and specialty the owner had, to fill the form in (rate limited) |
| API-077e | POST | `/technician-invitations/accept` | Public | FE-14 `{ token, fullName, phone, specialty, password, confirmPassword }` creates an active Technician login with that profile and adds it to the owner's roster (rate limited) |
| API-077f | GET, POST | `/technician-invitations/mine`, `/technician-invitations/{id}/accept`, `/technician-invitations/{id}/decline` | Technician | FE-14 pending invitations sent to the signed-in technician's email (`{ id, ownerName, createdAt, expiresAt }`). Accepting `{ phone?, specialty? }` joins that owner's team with the account's own profile and returns `{ technicianId, profile }`; phone and specialty are asked only when the account has none yet. Declining adds nobody. The technician cannot leave a team; only the owner deactivates the entry (API-077) |

Images: at most 5 per call, JPEG / PNG / WebP, 5 MB each. The type is recognised from the **file content** (signature bytes), not from the file
name or the client's content type: a document renamed to `photo.jpg` is rejected with `MSG03`, and an accepted image is stored and
served with the type found in its content. The attachment endpoint also sends `X-Content-Type-Options: nosniff`; a request keeps at most 5 report photos after an edit.
Enum values are case-insensitive. Stored images are private: clients load them through the attachment endpoint with
the bearer token, never by `fileUrl`.

## Life cycle

```text
Request:  Pending ─assign─► Assigned ─accept─► Accepted ─progress─► InProgress ─complete─► Completed ─assessment─► Closed
                                         (BR-38: waits for the resident's agreement)       (BR-38: waits for the resident's confirmation)
             │                  └──── cancel assignment / reassign (back to Pending / Assigned) ────┘
             ├─cancel (resident) ─► Cancelled
             └─reject (owner, reason) ─► Rejected
Task:     Assigned ─► Accepted ─► InProgress ─► Completed | Failed (request back to Pending, assign again)      (Cancelled when its assignment is reassigned or cancelled)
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
- BR-35 a finished repair needs a result note; a failed outcome needs a reason from the list instead (`failureCode`; the result is optional).
  Responses return `failureReason` as readable text (the name of the reason and its detail). The task details of the next
  technician list the failed visits before theirs in `previousRepairs` (reason, what was checked, photos; no price or phone). A successful repair makes the request
  Completed (then assessed and closed). A failed one sends it back to Pending on the same record (history kept) so the
  owner can assign another technician; the owner and the resident are notified.
- BR-36 history shows who did what and when; residents and technicians see only their own records. In the details of a request
  a technician sees their own assignment in full and the earlier repairs without prices (quotes, cost limit, cost answers).
  Once replaced they see nothing of the later work: no assignment, phone, quote, timeline entry, photo (`404`) or assessment.
- `preferredTime` must be in the future when it is set or changed; editing a request with the stored, already passed time is allowed.
- Priority: `Medium` (shown as "Bình thường"), `High` or `Urgent`. Requests from before this rule may still hold `Low`: it is shown, sorted and
  filtered as `Medium` and can no longer be sent (`MSG03`).
  The resident may change it while the request is editable, until the owner sets it (`canChangePriority` false, then
  `PRIORITY_LOCKED`). The Zalo alert is sent once per level (High, Urgent) of a request: `alertedPriority` keeps the highest
  level already alerted, so lowering and raising again sends nothing. When the resident raises the level, the owner also gets
  an in-app notification with the same once-per-level rule (the Zalo chats belong to the operating team).
- Price agreement: the technician reports no amount after the work. Instead the owner may require a **quote** when assigning
  (`quoteRequired`, optional `costLimit`); the technician sends materials + labour, the owner approves or rejects it (a reason
  is required to reject) and only then can progress or completion be recorded. `quoteRequired` is shown as the purpose of the
  visit: "Sửa luôn" (false) or "Xem trước và báo giá" (true). `visitPurpose` (assignment, task) = `Inspection` until the price
  is settled, then `Repair`. `needsRepairDate` (request row, assignment, task) is true when an accepted job has a settled price
  (latest approved quote, resident agreed if they pay) but its appointment was before that or was never set: the owner sets the
  repair date with `/assignments/{id}/reschedule`. It never blocks the technician, who may repair on the spot; an appointment
  still ahead when the price is settled stays as the repair date, and urgent work started with `proceedNow` needs none.
- Contacts: the request detail gives the resident and administrators `owner { fullName, phone }` and gives the owner and
  administrators `resident.phone`; the task detail gives the technician `ownerName`, `ownerPhone` and `residentPhone`.
- A quote still waiting when the task is
  completed (repaired or not), reassigned or cancelled lapses. Quotes, the cost limit and quote events are hidden from the resident.
- BR-37 one assessment per completed request. Cost = materials + labour finalised by the owner; each defaults to the approved
  quote of the completed assignment and any difference from it needs a note (records from before quotes fall back to the
  technician's old figures).
  Owner → resident share 0 · Resident → resident pays all · Shared → `0 < residentShare < amount`.
- BR-38 resident consent. When approving a quote the owner says who pays. A resident share sets the quote's
  `residentConsent` to `Pending`: progress and a successful completion answer `RESIDENT_CONSENT_PENDING` until the resident
  agrees (`Agreed`), or the owner goes ahead (`OwnerDecided`: urgent work with `proceedNow`, after a refusal, or after
  1 day without answer). After a refusal (`Disagreed`) the owner may change the split once (`REVISION_LIMIT` after that).
  Only the latest approved quote of an assignment counts: a newer one replaces it. Reporting that the repair failed is never blocked.
  An agreement covers a repair: a failed visit ends the assignment, so the agreement lapses and is asked again for the next quote.
  At the assessment, a resident share above what the resident agreed (0 when nothing was agreed) waits for the resident
  (`shareStatus` `Awaiting`, the request stays Completed); agreeing closes it (`Pending`, billed as usual), disputing makes it
  `Disputed`: the owner re-assesses once or closes it (`Unagreed`, never billed automatically). The owner may also close an
  `Awaiting` share after 1 day. Quotes the resident is asked about are visible to them, without the owner's decision note.
  Owner decisions taken without the resident are audited (`MAINTENANCE_COST_OWNER_DECIDED`).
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
- **Room head pays (FE-13).** The residents' share goes on the monthly due of the **room head**: the holder of the room's
  running contract (`Active` or `Renewed`) who still lives in the room and already lived there on the day the request was
  sent, so a new tenant neither sees nor pays for what was reported before they moved in. The room head answers the cost (API-061c,
  API-072c) and gets the cost notices, also when a roommate reported; the reporter sees the amount and `costPayerName` in the
  details but gets `NOT_ROOM_PAYER` when answering. The room head sees the room's requests in the list and their details;
  only the reporter edits or cancels a request. The contract is stored on the assessment (`ContractId`, V41) when the cost
  is assessed and again when it is agreed, so a later tenant of the room is never billed for it; a renewal held by the same
  resident in the same room still gets it.
  An agreement binds only the person who gave it. When another resident holds the contract by the time the cost is assessed,
  the share waits for their answer (`Awaiting`); when the room has no room head left, it stays `Pending` for the owner to
  collect from the person who agreed, who gets the notice. `canAnswerCost` in the list and the details tells whether the
  caller is the one who answers. For the owner, `costPayerChanged` in the details is true when someone other than the present
  room head agreed to the cost, so an assessment will wait for that room head.
  A room without a room head (no running contract, or its holder has checked out) has no monthly due: the reporter answers,
  the share stays `Pending` until the owner records it by hand, and the notification and the timeline say so. The contract
  is not handed to the next representative (BR-23 moves only the representative): the owner signs a new contract.

## Errors

`{ "success": false, "code", "message", "field" }` — `MSG02` required, `MSG03` invalid, `MSG04` duplicate (Report 3 §5.3), plus:

| Code | Status | When |
|---|---|---|
| `PRIORITY_LOCKED` | 409 | the resident changes a priority the owner already set |
| `ROOM_NOT_OCCUPIED` | 403 | resident does not occupy the room |
| `NOT_ROOM_PAYER` | 403 | a roommate answers a cost that the room head answers |
| `REQUEST_LOCKED` | 409 | edit after assignment |
| `INVALID_STATUS` | 409 | action not allowed in the current request / task / technician status |
| `TECHNICIAN_INACTIVE`, `TECHNICIAN_UNAVAILABLE`, `TECHNICIAN_NO_ACCOUNT` | 409 | technician cannot take the assignment |
| `TECHNICIAN_TIME_CONFLICT` | 409 | the time does not fit next to work the technician already accepted (with any owner), which blocks its own working time + 30 minutes of rest. Accepting checks the `durationMinutes` given + 30 minutes (`field` = `durationMinutes`, the message names the work in the way); assign / reassign has no length yet, so only the shortest visit (30 + 30 minutes) must fit. When a technician accepts a task, the owners of their other bookings that no longer fit and are still waiting are notified ("Lịch hẹn bị trùng"), and those requests carry `scheduleConflict: true` (owner list, request details' assignment, technician's task list) until the owner reassigns or cancels |
| `TECHNICIAN_BUSY` | 409 | assign / reassign at, or accept a task scheduled at, a time that overlaps a busy time the technician entered, counted the same way (urgent work too). Work without an appointment time is not checked |
| `BUSY_TIME_OVERLAP` | 409 | the new busy time overlaps one the technician already entered |
| `BUSY_TIME_HAS_APPOINTMENT` | 409 | the technician already accepted work at that time; they settle it with the owner first. Bookings still waiting to be accepted do not block: they get `scheduleConflict: true` and their owners are notified |
| `SCHEDULE_OUTSIDE_HOURS` | 400 | appointment outside working hours, Vietnam time: it must start 07:00–19:30, or until 21:30 for an Urgent request (no night appointments) |
| `ASSIGNMENT_COMPLETED` | 409 | reassign / cancel completed work |
| `TASK_NOT_ASSIGNED_TO_YOU` | 403 | another technician's task |
| `TASK_NOT_ACCEPTED` | 409 | progress / complete before accepting |
| `QUOTE_REQUIRED` | 409 | progress / completion before any quote was sent although the owner required one |
| `QUOTE_NOT_APPROVED` | 409 | the quote is waiting for the owner or was rejected |
| `QUOTE_PENDING` | 409 | a new quote while the previous one is undecided |
| `RESIDENT_CONSENT_PENDING` | 409 | progress / successful completion while the resident has not agreed to their share (BR-38) |
| `COST_CHANGED` | 409 | the resident answers an amount the owner has changed meanwhile |
| `REVISION_LIMIT` | 409 | a second change of the split, or a second re-assessment, after a refusal |
| `TOO_EARLY` | 409 | the owner decides alone before the resident's 1 day is over |
| `TASK_CLOSED` | 409 | the task's assignment was reassigned or cancelled |
| `TECHNICIAN_HAS_OPEN_TASKS` | 409 | deactivate with incomplete assignments |
| `TECHNICIAN_ALREADY_LINKED` | 409 | inviting a technician that already has a login |
| `EMAIL_IN_USE` | 409 | the invited email belongs to an account with another role, or already has an account when using the email link |
| `ACCOUNT_LOCKED` | 409 | the invited email belongs to a locked technician account |
| `MSG04` | 409 | this owner already has another roster entry for the same technician login |
| `TECHNICIAN_IN_ROSTER_INACTIVE` | 409 | API-073: the invited technician is already in the owner's roster but inactive; reactivate them (API-077) instead of inviting again |
| `INVITATION_INVALID` | 400 | unknown, used, revoked, declined or expired invitation, or one sent to another email (one answer for all) |
| `PASSWORD_POLICY`, `PASSWORD_MISMATCH` | 400 | invitation password: 8–128 characters with letters and numbers; confirmation differs |
| `CONCURRENCY_CONFLICT` | 409 | the request, its quote or its cost was changed at the same time by someone else; reload and decide again |
