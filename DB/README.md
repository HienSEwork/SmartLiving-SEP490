# SmartLiving database

SQL Server 2022. The schema is owned by versioned SQL scripts in this folder, and
the Core API applies them automatically on every start
(`SqlMigrationRunner`, Flyway style). Nobody runs scripts by hand.

```text
DB/
â”œâ”€â”€ migrations/   schema, applied in every environment
â”‚   â”œâ”€â”€ V1_Authentication.sql
â”‚   â”œâ”€â”€ V2_Profile_Administration.sql
â”‚   â””â”€â”€ ...
â””â”€â”€ seeds/        demo data, applied only when Database:SeedDemoData = true (Development)
    â”œâ”€â”€ V1_Demo_Accounts.sql
    â””â”€â”€ V2_Demo_Business_Data.sql
```

## How it runs

1. On start the API creates the database named in `ConnectionStrings:SmartLiving` if it does not exist.
2. It creates `dbo.__SchemaHistory` (Kind, Version, ScriptName, Checksum, AppliedAt, ExecutionMs).
3. Every script in `migrations/` that is not in the history runs in version order (`V2` before `V10`),
   each in its own transaction. A failure rolls the script back and stops the API.
4. The same happens for `seeds/` when `Database:SeedDemoData` is `true`
   (`appsettings.Development.json` and Docker Compose; `false` in `appsettings.json`).
5. An `sp_getapplock` lock prevents two API instances from migrating at once.

Settings: `Database:ApplyMigrationsOnStartup` (default `true`), `Database:SeedDemoData` (default `false`).

## Rules for the team

- **Name:** `V{n}_{Feature_Description}.sql`, next free number, e.g. `V12_Room_Add_Amenities.sql`.
- **Never edit a script that has been merged to `main`.** The runner stores a SHA-256 checksum of each applied
  script and refuses to start if it changes. To change the schema, add a new version (`ALTER TABLE ...`).
  While a script exists only on your branch you may edit it and drop your local database.
- **Keep EF in step.** Change the entity in `Server/src/SmartLiving.Domain/Entities/<Feature>/`, its mapping in
  `SmartLiving.Infrastructure/Persistence/Configurations/<Feature>/<Entity>Configuration.cs`, and add the matching
  `V{n}_` script in the same pull request.
  Tests build the SQLite schema from the EF model, so a missing mapping shows up in tests; a missing script shows
  up when the API starts on SQL Server.
- Batches are separated by a line containing only `GO`.
- Demo data goes in `seeds/`, never in `migrations/` (a unit test enforces this).
- Reset the local database: `DROP DATABASE SmartLiving` in SSMS / Azure Data Studio, then start the API.

## Schema (V1â€“V11)

| Script | Feature (owner) | Tables |
|---|---|---|
| V1_Authentication | FE-01 (HienNN) | Roles, Users, AuthOtps, RefreshTokens |
| V2_Profile_Administration | FE-02 (LocTT), FE-20 (HienNN) | UserProfiles, IdentityDocuments, AuditLogs |
| V3_MiniHouse_Room | FE-03 (HienNN), FE-04 (VinhLT) | MiniHouses, MiniHouseDocuments, Rooms |
| V4_Resident_Occupancy | FE-05 (LocTT), FE-06 (HienNN) | Residents, Occupancies |
| V5_Rental_Contract | FE-22 (HienNN) | Contracts |
| V6_Utility_Billing | FE-07/08/09 (PhucNV) | UtilityTariffs, MeterReadings, Invoices, InvoiceItems |
| V7_Monthly_Payment | FE-23 (PhucNV) | MonthlyDues, Payments |
| V8_Maintenance | FE-10/11/12 (AnNCH), FE-13/14 (LocTT) | Technicians, MaintenanceRequests, MaintenanceAttachments, MaintenanceAssignments, MaintenanceTasks, MaintenanceAssessments |
| V9_Local_Service | FE-15..18 (VinhLT) | ServiceCategories, ServiceProviders, LocalServices |
| V10_Notification | FE-19 (PhucNV) | Notifications, NotificationPreferences |
| V11_AI | FE-21 (AnNCH) | AiDiagnoses, AiAnomalyAlerts |
| V12_Maintenance_Workflow | FE-10..FE-14 (PhucNV) | MaintenanceEvents (request timeline); adds request status `Accepted`, task progress `Assigned`/`Cancelled`, `MaintenanceTasks.FailureReason`, `MaintenanceAttachments.EventId`. Seed `V3_Demo_Maintenance_Timeline` fills the timeline of the demo requests |
| V16_Maintenance_Assessment_Costs | FE-13 (PhucNV) | `MaintenanceAssessments.MaterialCost` / `LaborCost`: the owner's approved breakdown (total = materials + labour); NULL on older assessments. The technician no longer reports an amount |
| V21_Maintenance_Quotes | FE-11/FE-12 (PhucNV) | `MaintenanceQuotes` (price proposed by the technician, approved or rejected by the owner); `MaintenanceAssignments.QuoteRequired` / `CostLimit`; timeline actions `QuoteSubmitted` / `QuoteApproved` / `QuoteRejected` |
| V22_Technician_Invitations | FE-14 (PhucNV) | `TechnicianInvitations`: one-time link (hash only, 7 days) an owner sends so a technician of their roster sets their own password; at most one pending invitation per technician |
| V23_Maintenance_Resident_Share_Collection | FE-13 (PhucNV) | `MaintenanceAssessments.ShareStatus` (None / Pending / Collected / Waived), `SettledBy`, `SettledAt`, `SettlementNote`; timeline actions `ShareCollected` / `ShareWaived` |
| V24_Ai_Diagnosis_Technician | FE-21 (AnNCH) | `AiDiagnoses.RequiresTechnician`: the AI marks a fault that needs a technician (fire, electrical, leak); FALSE on older diagnoses |
| V25_Maintenance_Resident_Share_Billing | FE-13 × FE-23 (PhucNV) | `MaintenanceAssessments.MonthlyDueId` / `BilledAt`, share status `Billed`: the resident share goes on the next new monthly due and is collected with it |
| V39_Assignment_Duration | FE-12 (PhucNV) | `MaintenanceAssignments.DurationMinutes` (30 to 480): how long the technician expects the work to take, given when accepting; work already accepted gets 120 |
| V40_Maintenance_Reschedule | FE-11 (PhucNV) | `CK_MaintenanceEvents_Action` adds `Rescheduled` (the owner moves the appointment) |
| V41_Maintenance_Charge_Contract | FE-13 (PhucNV) | `MaintenanceAssessments.ContractId`: the room head's contract the residents' share goes on (NULL: the owner collects directly); older shares get the reporter's contract in that room |
| V13_Login_Lockout | FE-01 (HienNN) | `Users.FailedLoginAttempts`, `Users.LockoutEndsAt`: temporary lockout after 5 wrong passwords (15 min) |
| V14_Provider_Operating_Hours | FE-17 (VinhLT) | `ServiceProviders.OperatingHours` |
| V15_Local_Service_Review | FE-18 (VinhLT) | `LocalServices.RejectReason` and listing-specific location for the review flow |
| V17_Resident_Requires_Room | FE-05 / FE-06 (HienNN) | Data only: Active residents with no current stay and no open contract become `Inactive` (a resident is added with a room and ends at check-out) |

Integrity is enforced in the database, not only in code:

- every relationship is a foreign key (`NO ACTION`, except child rows such as OTPs, refresh tokens, profile,
  invoice items, attachments and notifications, which cascade with their parent);
- every status / type column has a `CHECK` constraint listing the allowed values (constants in the entity file);
- money is `decimal(18,2)` with non-negative checks; `MonthlyDues.TotalAmount = Rent + Utility + Other`;
  meter `CurrentIndex >= PreviousIndex` (BR-25); dates are ordered (contract end > start, check-out >= check-in);
- business uniqueness uses (filtered) unique indexes: room code per Mini-House (BR-13), one current representative
  per room (BR-23), one current room per resident, one active contract per room (BR-47), one non-void bill per room
  and period (BR-30), a meter reading billed once (BR-27), one due per contract and period (BR-48), one active
  assignment per request, one assessment per request (BR-37);
- `RowVersion` (optimistic concurrency) on Occupancies, Contracts, Invoices, MonthlyDues, Payments and
  MaintenanceRequests, the rows that several people update;
- `CreatedAt` / `UpdatedAt` (UTC) on every mutable table, plus actor columns (`CreatedBy`, `RecordedBy`,
  `ConfirmedBy`, `AssignedBy`, `ReviewedBy`, ...) where an action must be traceable.

Differences from the Report 3 data dictionary (reports are still being revised; update them to match):
`Users.Role` references `Roles.Code` (one role per account) instead of a `UserRoles` table; `OtpVerifications`
is `AuthOtps`; added `MaintenanceAttachments`, `InvoiceItems.Description`, contract/invoice/request numbers,
payment confirmation status, and the audit/actor columns above.

## Demo accounts (seeds, DEMO ONLY)

The password of these accounts is given in Report 6 (Software User Guides), section 2.3.7.

| Email | Role | Notes |
|---|---|---|
| admin@smartliving.local | ADMIN | |
| demo@smartliving.local | OWNER | owns SmartLiving Riverside and SmartLiving Garden |
| owner2@smartliving.local | OWNER | owns NhÃ  trá» Minh NhÃ  (verification pending) |
| resident@smartliving.local | RESIDENT | room A101 representative, August bill unpaid, open AC request |
| resident2@smartliving.local | RESIDENT | room A102, August paid |
| resident3@smartliving.local | RESIDENT | room B101, August partially paid |
| technician@smartliving.local | TECHNICIAN | electrical, assigned to the AC request |
| technician2@smartliving.local | TECHNICIAN | plumbing |
| provider@smartliving.local | PROVIDER | approved laundry provider with published services |
| provider2@smartliving.local | PROVIDER | pharmacy, pending approval |
| unverified@smartliving.local | RESIDENT | login returns `EMAIL_NOT_VERIFIED` |
| locked@smartliving.local | RESIDENT | login returns `ACCOUNT_LOCKED` |

Fixed ids make the data easy to reference in tests and Postman: users `20000000-â€¦-00000000000x`,
Mini-Houses `3â€¦`, rooms `4â€¦`, residents `5â€¦`, occupancies `6â€¦`, contracts `7â€¦`.

## Regenerating V1â€“V11

V1â€“V11 were generated from the EF model (`GenerateCreateScript`) and split per feature with
`scripts/split_migrations.py`. Once they are on `main` they are frozen; later changes are
new hand-written `V{n}_` scripts.
