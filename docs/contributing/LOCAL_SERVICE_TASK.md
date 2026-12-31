> Completed task record. File paths below are from before the feature-based refactor (2026-10-13);
> the code now lives in `Server/src/SmartLiving.Api/Features/<Feature>/` (see ARCHITECTURE.md).

Member: VinhLT
Task: FE-18 UC-83 through UC-87 local service management
Feature scope: LocalService and ServiceCategory, admin-web serviceprovider feature
Status: IMPLEMENTED AND VERIFIED

Authorization and file budget
User requests FE-18 and explicitly approves "Cho phép 13 file theo phạm vi trên". Backend and tests implemented first, then client/routing. 13 source/config/test files plus this registry. Existing FE-17 changes are retained. No commit/push performed.

Allowed and changed files
1. Server/src/SmartLiving.Api/Controllers/LocalServiceController.cs
2. Server/src/SmartLiving.BLL/DTOs/LocalServices/LocalServiceResponse.cs
3. Server/src/SmartLiving.BLL/Services/Interfaces/ILocalServiceService.cs
4. Server/src/SmartLiving.BLL/Services/Implementations/LocalServiceService.cs
5. Server/src/SmartLiving.DAL/Models/LocalService.cs
6. Server/src/SmartLiving.DAL/Models/ServiceCategory.cs
7. Server/src/SmartLiving.DAL/Configurations/LocalServiceConfiguration.cs
8. DB/migrations/V15_Local_Service_Review.sql
9. Server/tests/SmartLiving.Tests/LocalService/LocalServiceApiTests.cs
10. Client/apps/admin-web/src/features/serviceprovider/domain/localService.ts
11. Client/apps/admin-web/src/features/serviceprovider/data/localServiceApi.ts
12. Client/apps/admin-web/src/features/serviceprovider/presentation/pages/LocalServiceManagementPage.tsx
13. Client/apps/admin-web/src/app/App.tsx (approved routing integration and link from provider profile)
Out of scope: auth implementation, room, utility, production config, FE-17 implementation files, FE-19 implementation, mobile, FE-15 maps.

Implemented acceptance
- UC-83: create persisted Draft under authenticated provider; validate name, category, prices, hours, image URL and coordinates; reject duplicate service names within own provider.
- UC-84: own list/details/edit/cancel, search/filter/sort; pending listings locked; material changes to approved services become Pending and immediately disappear publicly. Suspended providers retain read access but cannot create/edit/submit/publish.
- UC-85: explicit publish/unpublish; service must be approved and profile Approved for publishing. Inactive categories cannot publish or appear publicly. Unpublish remains available when profile is pending/suspended.
- UC-86: admin review Pending listings only; require rejection reason; save reviewer/time/reason; notify provider. Approving sets Unpublished; provider chooses when to publish.
- UC-87: admin category add/update, unique normalized code, ordering and active toggle; used categories cannot be deleted (including non-published references, preserving history); unused categories can be deleted.
- Existing Published/Unpublished states represent approved listings; no new status enumeration or rewrite of historical records.
- Optional listing location overrides profile location; public details inherit current provider coordinates if omitted. Image support uses a validated http/https URL; no binary upload/storage system added.
- All client requests use shared gateway URL and authFetch; no mock management data or direct Core API calls.

Schema and dependencies
V13 adds nullable review metadata and decimal(9,6) coordinates with range constraints. Old migrations/seeds unchanged. V13 successfully applied by startup migration runner in isolated SmartLiving_FE18_Verification (15 scripts including seeds).
Reuse IServiceProviderService for ownership/profile eligibility, IAdministrationService for admin recipients and locating provider account, INotificationService for queued notifications. No implementation changes to those features. Notifications and service decisions save through the same scoped unit of work. Integration tests cover profile status, persisted recipient notices and public visibility.

Verification
- FE-18 integration tests: 13/13 passed.
- Full backend suite: 83/83 passed including FE-17 and architecture tests.
- Client npm.cmd run build: passed; existing large-bundle warning remains.
- git diff --check: passed.
- Browser in isolated database: create draft; submit; admin approve; provider receives persisted notice; publish; unpublish; admin create/update/deactivate category.
- Gateway read with demo resident: newly published listing visible, details inherit profile coordinates; after unpublish listing absent and details return 404.
- Rejection/re-submit, material-update re-review, invalid inputs, role/ownership and safe category deletion verified by integration tests.
- Temporary verification servers stopped; isolated database/history retained. No main database data or QA account credentials changed.
- Screenshots: fe18-provider.png and fe18-admin.png in task visualization directory.

Manual run
Restart Core API: dotnet run --project .\Server\src\SmartLiving.Api
The existing migration runner applies V13 on startup. Keep gateway/frontend running and refresh.
Open http://localhost:5173/local-services as PROVIDER or ADMIN; provider profile has a "Quản lý dịch vụ (FE-18)" link.
Development demo only: provider@smartliving.local; admin@smartliving.local (password in Report 6 (Software User Guides), section 2.3.7).
Owner's pre-existing hub remains for other portal roles. FE-15 map/discovery implementation is not modified by this task.

Suggested commit (member reviews and commits manually)
feat(local-service): implement listing lifecycle and category management

- Add owned listings, review, publishing and persisted notifications
- Validate categories, prices and locations with lifecycle integration tests
