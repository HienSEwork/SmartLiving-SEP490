Member: VinhLT
Task: Integrate current FE-15/17/18 functionality with the incoming main layout during the existing merge
Feature scope: Discovery, ServiceProviders UI and approved portal/dependency integration
Status: DONE (working-tree content integrated; member must mark index conflicts resolved/stage manually)
Allowed paths / expected source files (8 conflict files):
1 Client/apps/admin-web/package.json
2 Client/package-lock.json
3 Client/apps/admin-web/src/app/App.tsx
4 Client/apps/admin-web/src/app/navigation.ts
5 Client/apps/admin-web/src/features/discovery/presentation/pages/NearbyDiscoveryPage.tsx
6 Client/apps/admin-web/src/features/serviceprovider/presentation/pages/BusinessProfilePage.tsx
7 Client/apps/admin-web/src/features/serviceprovider/presentation/pages/LocalServiceManagementPage.tsx
8 Server/src/SmartLiving.Api/Features/Discovery/SearchNearby/SearchNearbyEndpoint.cs
User explicitly limits edits to the 8 conflict files and declines updating test files. Run existing tests unchanged and report stale expectations or unrelated failures without editing them.
Out of scope: unrelated main changes, auth implementation, other feature handlers/entities, database/schema/migrations, data writes, production deployment.
Approved integration: main Sidebar/Topbar/responsive layout and role-specific routes; retain new resident portal pages; Resident-only nearby search per main; real FE-15 Leaflet/address/GPS/filter/detail behavior; provider-profile canonical route and old provider URL redirect for providers; FE-17 location picker merged into main styling and admin pagination; main FE-18 styling/pagination/price formatting with existing workflows; both Leaflet and lucide-react dependencies.
Direct dependencies: existing Maps adapter, businessProfileApi, location picker, shared UI/Pagination, auth role/session contract, Gateway, main Sidebar/Topbar. No new cross-feature contracts.
Acceptance: no conflict markers in the 8 working-tree files; dependency manifests agree; frontend build and relevant tests; backend Discovery/ServiceProvider/LocalService/Architecture/OpenApi verification; browser smoke check where possible. No git commit/push/merge/rebase/reset/tag or staging; leave Git index resolution to the member under repository rule 1.0.

Implemented
- Main App/Sidebar/Topbar layout and role-specific pages retained, including resident home/bills/payments/utilities and main's owner dashboard/admin home split. Removed old standalone provider routing in favor of provider-profile, with /providers -> /provider-profile for Provider and /provider-profile -> /providers for Admin.
- Resident-only Discovery menu/route and nearby endpoint. The endpoint keeps the current published-service response contract, not main's older NearbyResponse type. Other automatically merged files and authorization declarations left untouched.
- Current real-map NearbyDiscoveryPage retained in full (address lookup/GPS/map selection/radius/category/keyword/list/detail/contact/directions). Main's incoming change to that old radar page only removed its FE label; the old radar implementation was not restored.
- Main FE-17 header/cards/status badges and admin pagination retained; current BusinessLocationPicker and six-decimal location validation/stale-pin behavior inserted into the edit form and read-only profile. Coordinate text inputs removed; Approved profile location guard and Draft/Rejected submit guard preserved.
- FE-18 file uses main's layout, pagination and price formatting, with its existing provider create/update/submit/publish and admin review/category controls unchanged.
- Both leaflet 1.9.4, @types/leaflet 1.9.21 and lucide-react 1.55.0 present and lockfile synchronized. Installed dependencies with scripts disabled. Restored 14 unrelated libc metadata entries removed by npm; lockfile combined diff is limited to the combined dependency declaration.

Verification
- Backend: filtered Discovery/ServiceProvider/LocalService/Architecture suite 89/89 pass; full unchanged backend suite 309/309 pass, including Architecture and OpenAPI. Command: dotnet test Server/tests/SmartLiving.Tests/SmartLiving.Tests.csproj --no-restore --verbosity minimal -p:OutputPath=D:/888/Github/SmartLiving-SEP490/Server/tests/SmartLiving.Tests/bin/main-integration/ (filtered first, full with --no-build).
- Frontend: npm.cmd run build passes (main JS ~881 kB; existing bundle-size warning).
- Unchanged node --test tests/provider-layout.test.mjs: 10 pass / 7 fail. Existing route/layout expectations are stale for accepted main changes: English Main Navigation label, old provider /providers route/labels/logout placement, provider-only navigation count and owner catalogue access. No test files modified, as explicitly requested. Location controls/precision/clear-stale-pin/read-only/gateway tests and Discovery API contracts pass.
- Real API through Gateway: all five demo accounts log in. GET discovery/nearby returns 200 for Resident, 403 for Owner/Admin/Provider/Technician. Admin management queries return 2 provider profiles and 4 services, including the existing published demo listing.
- Real browser: Provider login lands at /provider-profile; /providers alias redirects correctly; saved profile shows map and main Sidebar/Topbar. Address lookup Xuân Khánh, Cần Thơ returns real addresses, choosing result updates form and marker; cancelled without saving. Main FE-18 list loads 3 provider services and filters DEMO correctly. Resident login loads main's /my-home with actual room/dues data; sidebar opens /discovery; real address lookup near 30 Tháng 4 + DEMO keyword returns the existing published service at ~21 m; list/marker/details/contact/directions render while Sidebar/Topbar stay present. No business writes or GPS permission grant performed.
- Preview processes: Core API on localhost:8085, Gateway localhost:8089, Vite 127.0.0.1:5173 using existing .env Gateway URL. Main's configured frontend port 5180 belongs to another project, which was not stopped; preview port override is process-only. API uses the existing SmartLiving_LocalDemo_20261027 database with migrations disabled for this process; no database/config source changes.
- Screenshot: task visualization directory/main-integration-discovery.png; user-facing Resident /discovery tab left open.
- No conflict markers remain in the 8 working-tree files; JSON manifests parse and agree; git diff --check passes. No other source/config/test file modified beyond those 8; tests unchanged. Git index still has its original unmerged entries because staging is reserved for the member by AGENTS.md rule 1.0. No commit/push.

Suggested commit (member reviews, stages and commits manually)
fix(portal): preserve service features with the updated main layout

- Integrate discovery maps and provider location selection
- Keep main navigation, role restrictions and service pagination
