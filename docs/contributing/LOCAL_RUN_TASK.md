> Completed task record. File paths below are from before the feature-based refactor (2026-10-13);
> the code now lives in `Server/src/SmartLiving.Api/Features/<Feature>/` (see ARCHITECTURE.md).

Member: VinhLee (workspace user)
Task: Verify and start Core API, API Gateway, and admin web locally
Feature scope: local startup / database resource packaging
Allowed paths: Server/src/SmartLiving.DAL/SmartLiving.DAL.csproj, docs/contributing/LOCAL_RUN_TASK.md
Out of scope: business logic, API contracts, schema changes, production configuration
Expected files: DAL project resource paths, task declaration
Acceptance criteria: migration resource tests pass; three services respond; demo login works through the gateway
Status: DONE

Verification: SQL migration resource tests 5/5; admin web production build passes; Core API health, gateway health, Swagger, and web return HTTP 200; demo owner login through gateway succeeds.
Result: existing DAL resource paths are correct; no source/config changes required. Local API runs in Development using Windows integrated SQL authentication. Applied 11 existing migrations and 2 demo seeds to the local SmartLiving database.
