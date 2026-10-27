Member: VinhLT
Task: FE-17 provider address selection with a real map, consistent with FE-15
Feature scope: ServiceProviders / admin-web serviceprovider location entry
Status: DONE
Allowed paths / expected files (8 source/test files):
1 Client/apps/admin-web/src/features/serviceprovider/presentation/pages/BusinessProfilePage.tsx
2 Client/apps/admin-web/src/features/serviceprovider/presentation/widgets/BusinessLocationPicker.tsx
3 Client/apps/admin-web/src/features/serviceprovider/data/businessProfileApi.ts
4 Client/apps/admin-web/src/features/serviceprovider/domain/providerLocation.ts
5 Server/src/SmartLiving.Api/Features/ServiceProviders/SearchProviderAddresses/SearchProviderAddressesEndpoint.cs
6 Server/src/SmartLiving.Api/Features/ServiceProviders/SearchProviderAddresses/SearchProviderAddressesHandler.cs
7 Server/tests/SmartLiving.Tests/ServiceProvider/ProviderAddressSearchTests.cs
8 Client/apps/admin-web/tests/provider-layout.test.mjs
Out of scope: auth policy changes, Discovery source, shared layout, FE-18, DB/schema/migrations, production config.
Direct dependencies: existing Infrastructure.Maps.IAddressSearchClient (same singleton/cache/throttle); existing Leaflet dependency and tile configuration. No import of Discovery internals. New provider-only address lookup uses Gateway and its own handler; existing profile save contract remains unchanged.
Acceptance: explicit address lookup, selectable results, editable detailed address, click/drag marker, optional GPS, no numeric coordinate inputs; six-decimal coordinates; changing address invalidates stale coordinates; manual map works on geocoder failure; read-only profile shows location; busy/pending/suspended rules preserved; backend role/validation and client tests/build pass; browser verification without changing existing approved profile.
Hosted maps retain the existing non-commercial low-traffic demo provider terms and visible attribution. No key or new billing integration.

Implemented
- Provider-scoped GET /api/v1/providers/addresses (Provider/Admin), own endpoint/handler, existing Maps singleton reused. No Discovery handler/DTO imports or changes to Discovery permissions.
- Search on explicit button/Enter, selected result fills address and rounded six-decimal point; real OSM map, click or draggable pin, optional GPS. Detailed address remains editable; editing it clears stale coordinates. Cancelled/older search and GPS responses cannot override a newer selection; unmount/locked controls cancel pending work.
- No coordinate inputs or raw coordinate readout in the provider's own profile. Existing profiles show a read-only location map; drafts may omit position; submit disabled without saved position; approved profile cannot save an address change until a new point is selected. Existing save DTO/schema/review transitions preserved.
- Same existing Leaflet dependency, configured tile URL and FOSSGIS/OSM attribution as FE-15, with tile retry. No new package, shared routing/layout, auth policy, migration or production config changes.

Verification
- node --test tests/provider-layout.test.mjs: 17/17 pass, including existing FE-15/layout regressions and provider address controls, rounding/range validation, stale-pin reset, read-only/disabled controls and gateway/503 contract.
- npm.cmd run build: pass; existing large-bundle warning remains (~901 kB main JS).
- New ProviderAddressSearchTests: 10 pass. FE-17 + Architecture/OpenAPI selection: 39 pass. Full backend regression: 206/206 pass. Uses SQLite in-memory for integration writes, fake geocoder; no external requests in automated tests.
- Backend test command: dotnet test Server/tests/SmartLiving.Tests/SmartLiving.Tests.csproj --no-restore --verbosity minimal -p:OutputPath=D:/888/Github/SmartLiving-SEP490/Server/tests/SmartLiving.Tests/bin/provider-location/ (small filtered suites first; full final run with --no-build).
- Real browser through Gateway, demo Provider: existing approved profile displays saved map; search Xuân Khánh, Cần Thơ returns real Photon addresses; selection fills address/point; dragging marker and clicking map work; editing detailed address removes old marker; choosing point restores it; cancel restores original saved address and status. Desktop layout checked at 1280px and viewport reset afterwards. New form left open with original data and no pending modifications. GPS permission was not granted, so physical GPS positioning is not claimed verified.
- Preview API restarted using the already-running SmartLiving_LocalDemo_20261027 database identified from SQL sessions (no database switch); migration-on-startup disabled for this process only. No existing business rows changed in browser verification, no QA credential changes. Existing Gateway/web reused.
- Screenshot: task visualization directory/provider-location-map.png.
- Exactly 8 source/test files plus this registry. No commit/push.

Suggested commit (member reviews and commits manually)
feat(provider): add map-based business address selection

- Replace coordinate inputs with address lookup and a draggable map pin
- Reuse the Maps adapter through a provider-scoped gateway endpoint
- Validate pin precision and invalidate stale locations after address edits
- Cover provider role boundaries, profile persistence and location controls
