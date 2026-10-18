Member: VinhLT
Task: FE-15 US-070 through US-074 persisted local-service discovery
Feature scope: Discovery backend and admin-web
Status: IMPLEMENTED AND VERIFIED for registered SmartLiving services; live external Google Places remains outside this task.
Allowed paths and expected files (maximum 12 source/test files):
1 Server/src/SmartLiving.Api/Features/Discovery/SearchNearby/SearchNearbyContracts.cs
2 Server/src/SmartLiving.Api/Features/Discovery/SearchNearby/SearchNearbyHandler.cs
3 Server/src/SmartLiving.Api/Features/Discovery/SearchNearby/SearchNearbyEndpoint.cs
4 Server/src/SmartLiving.Api/Features/Discovery/Shared/DiscoveryProfile.cs
5 Server/src/SmartLiving.Api/Features/Discovery/GetDiscoveryService/GetDiscoveryServiceHandler.cs
6 Server/src/SmartLiving.Api/Features/Discovery/GetDiscoveryService/GetDiscoveryServiceEndpoint.cs
7 Server/tests/SmartLiving.Tests/Discovery/DiscoveryApiTests.cs
8 Client/apps/admin-web/src/features/discovery/domain/discovery.ts
9 Client/apps/admin-web/src/features/discovery/data/discoveryApi.ts
10 Client/apps/admin-web/src/features/discovery/presentation/pages/NearbyDiscoveryPage.tsx
11 Client/apps/admin-web/src/app/App.tsx (resident discovery route)
12 Client/apps/admin-web/src/app/navigation.ts (resident discovery menu)
Out of scope: FE-17/18 writes, auth implementation, schema, external Google Places adapter, full FE-16 maps, service orders, production configuration, mobile.
Acceptance: published active local services, Approved profiles and active categories only; coordinates inherit profile unless listing override; accurate radius/distance sorting; server keyword/category filtering; fresh eligible details and provider phone; validated query; location/manual recovery; loading/empty/error without mock fallback; list and geographic position schematic share results; tests for visibility/ownership boundaries and client build.
Dependencies: read IServiceProviderRepository, ILocalServiceRepository and IServiceCategoryRepository directly through Infrastructure as required by current vertical-slice architecture. Client reads active categories through existing FE-18 HTTP endpoint. No cross-feature handler/service imports.
Known external dependency: GoogleMapsClient currently returns empty unconditionally. This task implements registered local services and labels source explicitly; no invented external places. Live Google Places and full Google basemap remain FE-16 and must not be represented as complete here.
No commits/pushes. No database mutation in implementation.

Implemented
- US-070: server searches active Published listings of Approved providers under active categories. Haversine distance, ascending nearest-first order and allowed radii 500/1000/2000/5000 m. Listing location overrides provider location; missing/invalid locations are excluded rather than invented.
- US-071: server keyword matching across service name/description and provider business/address, case/accent-insensitive including Vietnamese d/d-stroke; preserve applied location/radius/category.
- US-072: active categories loaded from existing FE-18 HTTP endpoint; changing category/radius refreshes results while preserving applied origin and keyword. Empty results stay empty.
- US-073: separate details endpoint rechecks publication, provider approval, category activity and coordinates. Read public provider address/contact and actual service price/hours/image URL.
- US-074: fresh detail view shows provider telephone; validated tel: link opens the device phone app and copy-number fallback is available. No calls placed during verification.
- Resident route/menu added without auth implementation changes. Owner/Admin preview retained; Provider/Technician cannot use backend discovery endpoints.
- Replaced the discovery page's mock places, fabricated details and client-only landmark creation with real read-only API results. Coordinates have no hardcoded default, no location storage; optional browser location button and manual recovery are present.
- List and relative geographic position schematic use the same server results. The schematic is explicitly not a street basemap. External Google Maps link points to the public service location; no silent Google Places fallback.
- GPS, call-app availability and live Google Places integration are not claimed as fully verified across devices. Manual coordinates and phone href were verified; no geolocation permission granted or actual call placed by the test session.

Verification
- 25/25 DiscoveryApiTests passed (distance/order/radius, filters, publication/profile/category visibility, own/inherited/missing location, public contact, stale detail after unpublish, invalid/missing/nonfinite coordinates, auth/roles).
- Full backend 184/184 passed, including architecture, OpenAPI and existing FE-04/17/18 tests.
- npm.cmd run build in Client passed; existing large-bundle warning only.
- git diff --check passed. Exactly 12 source/test files plus registry. No source edits to auth, FE-17/18, Maps adapter, DB or production settings.
- Browser with resident@smartliving.local demo account and isolated SQL Server SmartLiving_FE15_Verification: login destination and sidebar access; 2 nearby seeded real listings; category no-results; unaccented keyword 'cong so' gives 1 listing; radius changes keep filters; details open from list/schematic; tel:0900000005 points to real provider.
- Direct read from isolated SQL Server confirmed detail name, price and phone exactly match persisted rows. Gateway returns 2 nearby listings and 1 keyword match.
- Stopped only the temporary Core API and retried on browser: visible API error, 0 service cards, previous details removed, no mock/stale fallback.
- Screenshots fe15-discovery.png and fe15-api-error.png saved in task visualization directory.
- Temporary verification servers stopped after tests. Isolated database retained. Main database and existing QA credentials unchanged.

Manual run
Restart Core API and keep normal gateway/frontend running. Open http://localhost:5173/discovery as a resident (demo: resident@smartliving.local / Demo@123, development only).
For existing Can Tho demo services use latitude 10.0305, longitude 105.7679, radius 1 km. Search 'cong so', choose categories and open details. New real services come from approved/published FE-17/18 data, not hardcoded frontend entries.

Suggested commit (member reviews and commits manually)
feat(discovery): add published nearby service search and contact details

- Search approved local listings by distance, keyword and category
- Add resident discovery UI and integration coverage without mock fallback
