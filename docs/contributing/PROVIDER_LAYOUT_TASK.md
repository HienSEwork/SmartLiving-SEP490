Member: VinhLT
Task: Keep FE-17/18 screens in the existing portal layout and sidebar
Feature scope: admin-web service-provider navigation and page shells
Allowed paths: Client/apps/admin-web/src/app/App.tsx, Client/apps/admin-web/src/app/navigation.ts, Client/apps/admin-web/src/features/serviceprovider/presentation/pages/BusinessProfilePage.tsx, Client/apps/admin-web/src/features/serviceprovider/presentation/pages/LocalServiceManagementPage.tsx, Client/apps/admin-web/tests/provider-layout.test.mjs
Out of scope: backend, database, auth implementation, unrelated feature screens, global styles
Expected files: four source files and one navigation regression test
Status: DONE
Acceptance: Admin and Provider FE-17/18 retain the existing Sidebar; matching menu stays active; /provider-profile remains a redirect to /providers; owner catalogue and resident discovery retain their behavior; providers have only their existing profile/services screens; anonymous access still redirects to login; client build and regression tests pass.
Integration: App routing and navigation are the shared files needed for this user-requested layout repair. Auth code and WEB_PORTAL_ROLES remain unchanged; the existing authenticated provider entry is narrowed to provider routes in the existing layout.

Verification
- node --test tests/provider-layout.test.mjs (from Client/apps/admin-web): 8/8 passed. Real App, Sidebar, role guard and feature page shells rendered with session fixtures, no API requests. Covers Admin/Provider active links and one shared main shell, owner catalogue, resident discovery and anonymous protection.
- npm.cmd run build (from Client/apps/admin-web): passed; existing bundle-size warning only.
- Real browser with existing isolated SmartLiving_FE15_Verification database, migrations disabled for temporary API process: anonymous /providers redirects to login; real demo Admin login opens profile review in Sidebar; clicking Local services retains Sidebar and loads listings/categories; old /provider-profile redirects to /providers. Real demo Provider login displays only profile/services menu; switching both pages, F5 on /local-services and opening/cancelling create-service form keep Sidebar.
- No service/profile/category business data changed. No backend/auth/config/schema files changed. Temporary verification services stopped after checks.
- Screenshot evidence: provider-profile-shared-layout.png and provider-services-shared-layout.png in the task visualization directory.
- git diff --check passed. Four source files, one regression test, this registry. No commit/push.

Suggested commit (member commits manually)
fix(navigation): keep provider pages in the shared portal layout

- Reuse the existing sidebar for profile and local service management
- Add provider menu entries and preserve the legacy profile URL
- Cover role-specific layout and navigation regressions
