Member: VinhLT
Task: Replace FE-18 create/edit numeric location fields with the existing provider map picker
Feature scope: admin-web serviceprovider / local service location UX
Status: DONE
Allowed paths / expected files (4 source/test files):
1 Client/apps/admin-web/src/features/serviceprovider/presentation/pages/LocalServiceManagementPage.tsx
2 Client/apps/admin-web/src/features/serviceprovider/presentation/widgets/BusinessLocationPicker.tsx
3 Client/apps/admin-web/src/features/serviceprovider/presentation/widgets/ServiceLocationPicker.tsx
4 Client/apps/admin-web/tests/local-service-location.test.mjs
Out of scope: auth, discovery implementation, backend, schema/migrations, production config, existing layout regression tests.
Dependencies: existing provider address lookup via shared Gateway, Leaflet/provider pin rounding and cancellation, existing nullable listing coordinate contract.
Trace: LocalServiceManagementPage -> createLocalServiceApi -> Gateway -> Create/UpdateLocalServiceEndpoint -> Handler -> LocalServiceAccessService validation -> LocalServiceRules -> LocalService entity/repository/UoW -> LocalServiceResponse -> page reload. Client currently renders numeric latitude/longitude; backend already persists optional six-decimal overrides and DiscoveryProfile inherits provider point when both are null.
Acceptance: no coordinate entry/readout in service form; station inheritance remains null/null (not copied coordinates); custom location selected via explicit address lookup, GPS, map click/drag; custom without a valid pin blocked; edit preserves existing override; inherited location preview; existing profile picker defaults preserved; map lookup label is transient and does not claim to persist a separate service address.
Verification planned: regression test for numeric fields; picker SSR/coordinate payload/API tests; existing provider location tests; frontend build; relevant backend regression tests.

Implemented:
- Create/edit service form and detail view use ServiceLocationPicker. Station mode previews saved profile location; custom mode reuses the provider Leaflet/address/GPS/click/drag picker with service-specific copy and no address requirement. No numeric coordinate input/readout remains in the page.
- Existing listing overrides open in custom mode; switching to station clears the override and submits null/null. Custom mode requires a valid pin; picked coordinates retain six-decimal precision.
- BusinessLocationPicker gains an optional service purpose; its default business profile behavior remains unchanged. Mode changes/unmount cancel pending lookup/GPS through the existing picker lifecycle. Moving a service pin clears the transient lookup label.
- Address lookup uses existing createBusinessProfileApi.addresses and shared Gateway. No backend, schema, migration, auth, package or existing test file changes. Separate service address persistence is intentionally outside scope; public contact address remains the station profile address.

Verification:
- node --test tests/local-service-location.test.mjs: 8/8 passed (form regression, inherited/custom/read-only controls, coordinate validation/precision, null inheritance, create/update Gateway payloads, profile picker compatibility).
- Existing provider location tests filtered from provider-layout.test.mjs: 5/5 passed. Previously reported unrelated layout assertions are unchanged.
- npm.cmd run build: passed (existing large bundle warning).
- Backend LocalService/ServiceProvider/Discovery regression suites: 75/75 passed using the existing verified full-feature-review build; backend source unchanged. Tests use isolated fixtures, not demo business records.
- Live local Gateway: provider demo login, Approved profile and 3 listings load; existing provider address endpoint returned 5 choices. Vite served the updated page HTTP 200 with ServiceLocationPicker and without the legacy coordinate label. No service/profile business records changed.
- git diff --check passed. Exactly 4 source/test files plus this registry. No staging, commit or push.
- Limit: new service form Leaflet rendering, drag/click and physical GPS have not been exercised in a browser during this task. Shared picker implementation is reused; SSR/API/build checks do not replace physical device/GPS verification.

Suggested commit (member reviews and commits manually):
fix(local-service): replace coordinate inputs with map location picker

- Reuse provider address search and map controls for service locations
- Preserve station inheritance and validate custom location payloads
