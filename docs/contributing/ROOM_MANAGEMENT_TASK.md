> Completed task record. File paths below are from before the feature-based refactor (2026-10-13);
> the code now lives in `Server/src/SmartLiving.Api/Features/<Feature>/` (see ARCHITECTURE.md).

Member: VinhLT (Room owner)
Task: Implement UC-4.1 through UC-4.5 room management with persisted web CRUD and owner scoping
Feature scope: FE-04 Room
Allowed paths: Server/src/SmartLiving.Api/Controllers/RoomController.cs; Server/src/SmartLiving.BLL/DTOs/Rooms/**; Server/src/SmartLiving.BLL/Services/Interfaces/IRoomService.cs; Server/src/SmartLiving.BLL/Services/Implementations/RoomService.cs; Server/src/SmartLiving.DAL/Models/Room.cs; Server/src/SmartLiving.DAL/Repositories/Interfaces/IRoomRepository.cs; Server/src/SmartLiving.DAL/Repositories/Implementations/RoomRepository.cs; Server/tests/SmartLiving.Tests/Room/**; Client/apps/admin-web/src/features/room/**; docs/contributing/ROOM_MANAGEMENT_TASK.md
Out of scope: auth, Mini-House implementation, occupancy, contracts, billing, maintenance, shared schema, production configuration
Expected files: 8 backend files, 3 frontend files, 1 Room test file, this declaration
Dependencies: Room repository reads existing Mini-House ownership and related records to enforce access/capacity/deletion constraints. No new cross-feature service dependency or schema change.
Acceptance criteria: persisted list/detail/create/update/delete; owner isolation; non-owner roles rejected; duplicate room codes rejected; live occupancy/contracts block deletion; historical data retained; Room/architecture tests and web build pass.
Status: DONE

Files changed: 12 source/test files plus this declaration. Existing Client/package-lock.json and LOCAL_RUN_TASK.md changes are not part of this task.
Implementation: owner/admin guard; owner-scoped house and room reads; persisted create/update; normalized room-code uniqueness; capacity and status validation; delete deactivates the room and preserves all related history. No migration or configuration change.
Verification: dotnet test Server/SmartLiving.sln --no-restore --filter FullyQualifiedName~RoomApiTests (15/15); dotnet test Server/SmartLiving.sln --no-build --no-restore (55/55, includes architecture checks); npm.cmd run build in Client (passes).
Browser verification: logged in as demo owner, listed SQL-backed rooms, created QA-UC4-1005, reloaded to confirm persistence, viewed details, updated rent, and deleted the test room from the list. The test record remains Inactive in the local database.
Remaining limits: list filtering/pagination is client-side; no restore UI for inactive rooms. Frontend build has an existing large-chunk warning.
