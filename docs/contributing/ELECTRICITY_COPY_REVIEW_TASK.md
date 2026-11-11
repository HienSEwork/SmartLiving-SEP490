Member: VinhLT
Task: Review electricity reading terminology and user-facing messages
Feature scope: FE-07 Utilities
Allowed paths: Client/apps/admin-web/src/features/utility/presentation/pages/UtilityMeterPage.tsx, Client/apps/admin-web/src/features/utility/data/datasources/utilityApi.ts, Client/apps/admin-web/tests/electricity-reading.test.mjs, Server/src/SmartLiving.Api/Features/Utilities/Shared/ElectricityReadingService.cs
Out of scope: billing implementation, schema, auth, other features
Expected files: 4 source/test files
Status: DONE
Acceptance: business-oriented labels, no feature IDs or implementation commentary in customer-facing messages, consistent terminology, helpful request errors; preserve calculations and persistence behavior.

Changes: replace internal feature references with business labels; simplify success/transfer guidance; show charges only when ready and link issued bills instead of displaying zero; translate network/fallback errors; remove a redundant persistence comment while retaining concurrency and billing-rule explanations.
Verification: 12/12 FE-07 backend tests, 4/4 client tests, frontend typecheck/build and git diff --check pass. Existing bundle-size warning remains. Four source/test files changed for this follow-up. No migration or commit/push.
