> Completed task record. File paths below are from before the feature-based refactor (2026-10-13);
> the code now lives in `Server/src/SmartLiving.Api/Features/<Feature>/` (see ARCHITECTURE.md).

Member: VinhLT
Task: FE-17 US-079 through US-082 provider profile management
Feature scope: ServiceProvider (admin-web and backend)
Status: IMPLEMENTED AND VERIFIED

Scope and authorization
- Initial feature batch: 12 source/config/test files for own-profile APIs, UI, validation and optional OperatingHours migration.
- User requests full FE-17 completion after restricted implementation and discussion of missing integrations.
- Subtask A: provider review workflow, at most 8 existing files (model, DTO, interface, service, controller, profile API/page and tests).
- Subtask B: visibility and entry integration, at most 5 existing files (LocalServiceService, providerApi, LocalServicesHubPage, App and provider tests).
- Subtask C: notifications and profile feed, at most 7 existing files (INotificationService, NotificationService, ServiceProviderService, provider tests, profile domain/API/page).
- Explicit FE-19 approval: "Cho phép tích hợp thông báo FE-19".
- Final cumulative changes: 17 source/config/test files plus this registry, implemented in the batches above.

Allowed paths
- Server/src/SmartLiving.Api/Controllers/ServiceProviderController.cs
- Server/src/SmartLiving.BLL/DTOs/ServiceProviders/ServiceProviderResponse.cs
- Server/src/SmartLiving.BLL/Services/Interfaces/IServiceProviderService.cs
- Server/src/SmartLiving.BLL/Services/Implementations/ServiceProviderService.cs
- Server/src/SmartLiving.DAL/Models/ServiceProvider.cs
- Server/src/SmartLiving.DAL/Configurations/ServiceProviderConfiguration.cs
- DB/migrations/V14_Provider_Operating_Hours.sql
- Server/tests/SmartLiving.Tests/ServiceProvider/**
- Client/apps/admin-web/src/features/serviceprovider/**
- Integration: Client/apps/admin-web/src/app/App.tsx
- Integration: Server/src/SmartLiving.BLL/Services/Implementations/LocalServiceService.cs
- Integration: Server/src/SmartLiving.BLL/Services/Interfaces/INotificationService.cs
- Integration: Server/src/SmartLiving.BLL/Services/Implementations/NotificationService.cs
Out of scope: auth implementation, room, FE-18 service CRUD, production configuration, mobile.

Implemented acceptance criteria
- US-079: one persisted profile per provider; validated creation and own-profile access.
- US-080: read details, edit/save/cancel, opening hours, coordinates and validation; approved material edits return to Pending.
- US-081: submit/re-submit; admin approve/reject with required rejection reason; persisted notifications and provider notification feed.
- US-082: provider/admin deactivation retains records and review history; suspended profiles and their services are hidden from public lists/details.
- Draft/Rejected editable; Pending/Suspended locked; approved profile cannot remove coordinates. Authentication, role and ownership checks are enforced server-side.
- Dedicated /provider-profile route; provider login landing redirects there. /providers supports admin management. Old mock profile registration and provider/service fallback data removed.

Cross-feature dependencies
- LocalServiceService calls IServiceProviderService for Approved-only visibility; no service CRUD/schema changes.
- ServiceProviderService calls INotificationService and IAdministrationService through BLL interfaces. Profile changes and queued notifications save atomically via the scoped unit of work.
- No notification schema or existing notification controller changes; no auth implementation changes.

Schema
- V12 adds nullable OperatingHours nvarchar(100). Existing migrations and seeds are unchanged.
- Migration validated in a rolled-back transaction and applied successfully in isolated SmartLiving_FE17_Verification through the existing startup migration runner.

Verification
- Provider integration tests: 15/15 passed, including create, ownership, validation, review, visibility/history and persisted notifications.
- Full backend suite: 70/70 passed, including architecture tests.
- npm.cmd run build in Client: passed (existing large-bundle warning).
- git diff --check: passed.
- Browser on isolated database: read/edit/cancel, save and refresh, admin rejection, provider correction/re-submit, admin approval and deactivation, provider notification feed verified.
- Gateway check after deactivation: provider absent; visible services 2 -> 0; both former service details return 404.
- Fresh-profile creation verified by automated integration tests; not completed manually in browser because user declined QA credential modification.
- Account qa-fe17@smartliving.local left unchanged after user refusal. No credential repair or hash copy performed.
- Browser verification uses existing public demo accounts only in isolated SmartLiving_FE17_Verification. Test database/history retained; temporary verification servers stopped after checks.
- Screenshots: fe17-admin-approved.png and fe17-final.png under the task visualization directory.

Manual run
- Restart Core API so new code and V12 are loaded: dotnet run --project .\Server\src\SmartLiving.Api
- Run Gateway and admin-web as usual; open http://localhost:5173/provider-profile.
- Public demo credentials (development only): provider@smartliving.local; admin@smartliving.local (password in Report 6 (Software User Guides), section 2.3.7).

Suggested commit (member reviews and commits manually)
feat(serviceprovider): complete provider profile lifecycle

- Add profile editing, review and deactivation with validation
- Persist notifications and hide services of unapproved providers
