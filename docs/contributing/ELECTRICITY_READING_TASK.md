Member: VinhLT
Task: FE-07 UC-31..34 electricity readings and FE-09 integration verification
Feature scope: Utilities electricity; read existing Billing public API and repositories
Allowed paths: Server/src/SmartLiving.Api/Features/Utilities/**, Server/src/SmartLiving.Domain/Entities/Utilities/MeterReading.cs, Server/src/SmartLiving.Infrastructure/Persistence/Configurations/Utilities/MeterReadingConfiguration.cs, Client/apps/admin-web/src/features/utility/**, Server/tests/SmartLiving.Tests/Utilities/**, Client/apps/admin-web/tests/electricity-reading.test.mjs
Out of scope: water write workflows, auth, occupancy writes, tariff/billing implementation, schema
Expected files: MeterReading.cs; Utilities Shared/ElectricityReadingService.cs, Shared/ElectricityReadingRequest.cs; existing ListMeterReadings and GetMeterReadingById endpoints/handlers; new RecordElectricityReading, UpdateElectricityReading, RecordTransferElectricityReadings endpoints/handlers; utility entity, API, page; Utilities API tests and client tests. Up to 20 source/test files authorized by user.
Status: DONE
Acceptance: owner-scoped persistent readings, history, correction with bill lock, atomic closing/starting transfer readings; existing FE-09 consumes readings/rates and locks issued readings; authenticated Gateway client without fabricated fallback data.

Verification:
- 12 FE-07 API/integration cases (including 4 parameterized invalid-index cases) pass on temporary SQLite; rates, invoice issue/void and transfer calculation exercised through real HTTP endpoints.
- 55 Utilities/Billing/Architecture tests pass; complete backend suite 434/434 passes.
- 4 client Gateway/payload/validation/error tests pass; admin-web typecheck and production build pass (existing bundle-size warning).
- Running demo: owner login and GET readings, rooms, houses, occupancies and FE-09 charges succeed through Gateway; web /utility returns HTTP 200. No demo business records changed for verification.
- 20 source/test files + this registry; git diff --check clean. No commit/push.

Integration details and limits:
- Existing FE-09 consumes persisted MeterReadings via repositories; no feature-to-feature backend service or DTO dependency added.
- Reading response gains optional photoUrl/note fields; existing fields preserved. No database migration, tariff logic or invoice logic modified.
- Existing index columns and IsBilled use EF optimistic concurrency checks; FE-07 history validation/writes use a serializable transaction. Concurrent billing must reload/retry if its reading snapshot became stale (existing FE-09 generic error handling is unchanged).
- Existing unique database key supports one record per room/type/period/kind; repeated handovers of the same room in one month require a separate schema/business-rule task. The API refuses duplicates instead of overwriting.
- UC-34 records electricity for an already linked FE-06 room transfer; it does not transfer residents or change occupancy records.
- FE-09 requires water readings too when the room has a water meter; FE-08 water write functionality is outside this task.
- Automated API/client checks completed; interactive browser click-through is left for user acceptance.
