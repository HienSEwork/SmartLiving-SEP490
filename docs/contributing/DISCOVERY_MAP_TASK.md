Member: VinhLT
Task: Replace FE-15 coordinate form and schematic with Leaflet/OpenStreetMap discovery
Feature scope: Discovery and Maps integration (partial FE-16)
Status: DONE
Allowed paths / expected files (maximum 12 source/config/test files):
1 Client/apps/admin-web/package.json
2 Client/package-lock.json
3 Client/apps/admin-web/src/features/discovery/domain/discovery.ts
4 Client/apps/admin-web/src/features/discovery/data/discoveryApi.ts
5 Client/apps/admin-web/src/features/discovery/presentation/pages/NearbyDiscoveryPage.tsx
6 Client/apps/admin-web/src/features/discovery/presentation/widgets/DiscoveryMap.tsx
7 Server/src/SmartLiving.Infrastructure/Maps/AddressSearchClient.cs
8 Server/src/SmartLiving.Infrastructure/DependencyInjection.cs (register Maps adapter only)
9 Server/src/SmartLiving.Api/Features/Discovery/SearchAddresses/SearchAddressesEndpoint.cs
10 Server/src/SmartLiving.Api/Features/Discovery/SearchAddresses/SearchAddressesHandler.cs
11 Server/tests/SmartLiving.Tests/Discovery/AddressSearchTests.cs
12 Client/apps/admin-web/tests/provider-layout.test.mjs (extend existing navigation regression suite; Leaflet DOM rendering covered in browser)
Out of scope: auth, routing/sidebar, FE-17/18 writes, DB schema/migrations, Google Places, mobile, production deployment.
Acceptance: no coordinate entry required; address search on explicit submit through Gateway, GPS/manual map point selection; real street map with attribution; synced service list/markers, co-located services selectable, radius circle; drag then explicit search-here; usable list on tile/geocoder failures; persisted publication/approval rules unchanged; regression tests/build and browser verification.
External services: Leaflet 1.9.4 and FOSSGIS OSM HTTPS tiles (browser image assets, visible OSM/FOSSGIS attribution, normal browser caching), for this low-traffic NON-COMMERCIAL capstone demo only. Use a suitable tile provider/self-host before commercial deployment. The original tile.openstreetmap.org and nominatim.openstreetmap.org domains reset HTTPS connections on this machine; no certificate checks were bypassed. Photon public OSM address search is the configured default, explicit submit only with single-process serialization >= 1 second, bounded cache and identifying User-Agent. Nominatim is also supported by configuration, not a silent fallback. Configurable Maps:AddressSearch:Provider/BaseUrl/UserAgent/Enabled and VITE_DISCOVERY_TILE_URL/VITE_DISCOVERY_TILE_ATTRIBUTION support replacement. Prototype uses one API instance; multi-instance production requires a centrally rate-limited geocoder or suitable provider.
No Google key/billing; no promise of unlimited public OSM capacity. No arbitrary user-supplied remote URLs, no GPS reverse-geocoding, no database/browser-storage persistence of search locations. Framework HTTP logs may contain address query strings; production logging policy must address that. Existing nearby/detail API contracts retained.

Implemented
- Explicit address search through GET /api/v1/discovery/addresses with existing Discovery roles, normalized input (3..180 chars), record response DTOs and 503 recovery; Photon default (Vietnam), optional Nominatim config. Singleton adapter caches up to 256 queries for 24 hours, serializes upstream requests at least 1.1 seconds apart, applies an 8-second timeout and cooldown on provider errors; no automatic cross-provider retry.
- Leaflet 1.9.4 / FOSSGIS OSM streets, visible attribution, radius circle, search-center dot, selectable grouped markers for services sharing coordinates. User drag exposes a search-here button; map clicks select a point directly; provider data inserted through DOM textContent, not HTML interpolation.
- Address choices, explicit optional browser GPS, search by keyword/category/radius; no coordinate form. Service list/details/phone/Google Maps direction URL retained. GPS request generations cannot override a newer chosen point. API/detail/geocoder errors never fall back to invented services or locations.
- Desktop list/map columns; narrower screen list/map switch with ResizeObserver refitting after reveal. Existing Sidebar/routing unchanged. Tile failures preserve list and expose retry. Coordinates stay in memory and the existing HTTP query only.

Verification
- 12/12 AddressSearchTests passed using fake HTTP (encoding, cache, global pacing, cooldown, disabled/configurable provider, Photon coordinate order/country filtering/malformed shape, cancellation, query validation, API roles and 503).
- Full backend 196/196 passed including existing Discovery tests, ArchitectureTests and OpenApiTests. Commands from repo root: dotnet test Server/tests/SmartLiving.Tests/SmartLiving.Tests.csproj --no-restore --filter FullyQualifiedName~AddressSearchTests --verbosity minimal -p:OutputPath=D:/888/Github/SmartLiving-SEP490/Server/tests/SmartLiving.Tests/bin/map-final/ ; full suite uses --no-build without the filter.
- Client: node --test tests/provider-layout.test.mjs passed 12/12; npm.cmd run build passed (large bundle warning). Existing layout role regression suite retained and extended for new discovery entry/address API/errors/filter contract; Leaflet rendering is verified in browser rather than SSR.
- Real browser through localhost Gateway + existing isolated SmartLiving_FE15_Verification (migration disabled): Admin and Resident address search for Xuân Khánh, Cần Thơ; real Photon choices; chosen address returns 2 persisted laundry services ~517m away; OSM street tiles visibly loaded. Co-located marker offers both services, opening office ironing detail works with real phone/direction link. Pharmacy filter produces 0 and removes stale detail; unaccented cong so produces 1. Pan exposes explicit search-here; apply and direct point choice work; moving outside radius produces 0. Switching list/map repeatedly retains a correctly sized map; filters/layout stay present. No calls to providers placed or business DB rows changed.
- Browser GPS permission was not granted during verification; behavior depends on user permission/device. GPS failure fallback is implemented but physical positioning across devices is not claimed verified.
- Public endpoints: original .org domains failed TLS resets; FOSSGIS PNG and Photon JSON returned HTTP 200 without disabling certificate validation. Provider policies checked at https://openstreetmap.de/germanstyle/ and https://github.com/komoot/photon . FOSSGIS hosted tiles are restricted to non-commercial small-volume demo use.
- Screenshot: task visualization directory /fe15-live-street-map.png. Three local preview services left running at user request, using the isolated demo DB; API binary is the verified map-final output, no persistent production configuration changes.
- git diff --check passed. Exactly 12 source/config/test files plus this task registry; npm's unrelated removal of libc platform metadata was restored. No commits/pushes.

Suggested commit (member reviews and commits manually)
feat(discovery): add interactive street map and address search

- Replace manual coordinates and schematic with Leaflet and OSM
- Add cached and throttled address lookup through the gateway
- Synchronize service markers, location selection and filters
- Cover address provider failures and navigation regressions
