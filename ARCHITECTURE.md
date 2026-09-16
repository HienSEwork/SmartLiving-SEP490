# SmartLiving architecture

SmartLiving uses a package-by-feature modular monolith for the Core API and a
separate AI microservice. The detailed production structure is documented in
[docs/architecture/PROJECT_STRUCTURE.md](docs/architecture/PROJECT_STRUCTURE.md).

## Core principles

- Business features are bounded contexts under `Server/.../modules`.
- Each feature contains `api`, `application`, `domain`, and `infrastructure`.
- Controllers depend on application use cases, never directly on ORM classes.
- Domain code does not depend on Spring, HTTP, ORM, Maps, or AI providers.
- External systems are accessed through ports and adapters.
- Cross-feature behavior uses explicit application ports or domain/integration
  events.
- Entities are not returned directly as API responses.
- Secrets and environment-specific values are injected at deployment time.

## Feature ownership

| Module | Report scope |
|---|---|
| `auth` | FE-01 authentication and access control |
| `profile` | FE-02 personal account information |
| `minihouse` | FE-03 Mini-House properties and locations |
| `room` | FE-04 rooms, prices, and status |
| `resident` | FE-05 resident records |
| `occupancy` | FE-06 room assignment, check-in, check-out |
| `utility` | FE-07..09 electricity, water, readings, billing |
| `maintenance` | FE-10..13 request, assignment, task, history lifecycle |
| `technician` | FE-14 technician management |
| `discovery` | FE-15..16 nearby services, GPS, maps, radius search |
| `serviceprovider` | FE-17..18 provider and service management |
| `notification` | FE-19 in-app, email, and push notifications |
| `administration` | FE-20 users, roles, permissions, system operations |
| `ai` | FE-21 adapter to the AI System |

For the complete client, AI, database, DevOps, testing, and deployment layout,
see [the production project structure](docs/architecture/PROJECT_STRUCTURE.md).
