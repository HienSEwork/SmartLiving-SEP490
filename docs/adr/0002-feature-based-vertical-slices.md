# ADR-0002: Feature-based vertical slices for the Core API

Date: 2026-10-13 · Status: accepted · Refines [ADR-0001](0001-modular-monolith-core-api.md)

## Context

The Core API was organised in three technical layers (`SmartLiving.Api` controllers → `SmartLiving.BLL` services
and DTOs → `SmartLiving.DAL` models and repositories). Each feature was spread over about eight folders
(`Controllers/`, `DTOs/`, `Services/Interfaces/`, `Services/Implementations/`, `Mappings/`, `Models/`,
`Configurations/`, `Repositories/`), services grew to several hundred lines, and members could not find "the Room
code" in one place. The team rule is to package code by feature.

## Decision

- Group the Core API by feature and, inside a feature, by use case: `SmartLiving.Api/Features/<Feature>/<UseCase>/`
  holds the endpoint, the request/response and the handler of one use case; `Features/<Feature>/Shared/` holds what
  several use cases of that feature share.
- Replace BLL/DAL with `SmartLiving.Domain` (entities, invariants, business exceptions, roles) and
  `SmartLiving.Infrastructure` (EF Core persistence, repositories, security, external integrations).
- Keep ASP.NET Core controllers (one per use case, named `<UseCase>Endpoint`) so routing, model binding, filters,
  authorization and Swagger behave exactly as before. No mediator library: endpoints inject their handler directly.
- Features do not call each other; cross-feature needs go through a public contract declared in the architecture
  tests (today only `INotificationService`) or read shared data through Infrastructure repositories.
- Keep `Server/` and `Client/` as the root folders; HTTP routes, payloads and the database schema are unchanged.

## Consequences

- One folder answers "where is this use case?"; reviewers see one use case per file pair.
- More, smaller files (101 endpoints, one handler each). Shared helpers must be justified by two or more users.
- `ArchitectureTests` replace `LayerDependencyTests`; `OpenApiTests` guard route and schema clashes.
- Branches started before the refactor must be rebased; moved files are detected by git as renames, but namespaces
  changed, so expect conflicts in files the branch edited.
