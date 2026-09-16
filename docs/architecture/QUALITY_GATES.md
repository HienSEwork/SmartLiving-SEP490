# Quality gates

The project should enforce these checks in CI before merge:

1. formatting and linting for every changed app/service;
2. unit tests for domain and application use cases;
3. integration tests for database, messaging, storage, and provider adapters;
4. architecture tests preventing module-to-module infrastructure imports;
5. API contract validation from the OpenAPI specification;
6. migration validation on a clean database and an upgrade database;
7. security checks for dependencies, secrets, and container images;
8. end-to-end smoke tests for login, occupancy, utility billing, maintenance,
   and nearby discovery.

Coverage is a signal, not the only gate. Critical business rules should have
explicit tests even when their line coverage is already high.
