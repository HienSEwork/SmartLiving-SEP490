# Production project structure

This is the target structure for a large, real-world SmartLiving project. It
uses a modular monolith for the Core API at the current scale, with strict
bounded-context boundaries. A bounded context can later be extracted into a
service without first rewriting the whole codebase.

## 1. Repository tree

```text
Main App/
├── Client/
│   ├── apps/
│   │   ├── admin-web/                    # Property manager and system admin
│   │   │   └── src/
│   │   │       ├── app/                  # App bootstrap, providers, layouts
│   │   │       ├── pages/                # Route composition only
│   │   │       ├── widgets/              # Admin shell and cross-page widgets
│   │   │       └── features/<feature>/   # Feature implementation
│   │   └── mobile/                       # Resident, technician, provider app
│   │       └── src/
│   │           ├── app/
│   │           ├── screens/
│   │           ├── widgets/
│   │           └── features/<feature>/
│   └── packages/
│       ├── api-client/                   # Generated API types/client
│       ├── design-system/                # Tokens and reusable UI components
│       ├── shared/                       # Cross-app utilities and primitives
│       └── config/                       # Lint, formatting, build config
│
├── Server/
│   ├── src/main/java/com/smartliving/
│   │   ├── bootstrap/                    # Application entry point and startup
│   │   ├── config/                       # Framework and infrastructure wiring
│   │   │   ├── web/
│   │   │   ├── security/
│   │   │   ├── persistence/
│   │   │   ├── messaging/
│   │   │   ├── storage/
│   │   │   └── observability/
│   │   ├── common/                       # Technical cross-cutting code only
│   │   │   ├── error/
│   │   │   ├── response/
│   │   │   ├── validation/
│   │   │   ├── security/
│   │   │   ├── audit/
│   │   │   ├── event/
│   │   │   └── util/
│   │   └── modules/
│   │       ├── auth/                     # FE-01: identity and access
│   │       ├── profile/                  # FE-02: user profile
│   │       ├── minihouse/                # FE-03: property locations
│   │       ├── room/                     # FE-04: rental rooms
│   │       ├── resident/                 # FE-05: resident records
│   │       ├── occupancy/                # FE-06: check-in/out and assignment
│   │       ├── utility/                  # FE-07..09: readings and billing
│   │       ├── maintenance/              # FE-10..13: request lifecycle
│   │       ├── technician/               # FE-14: technician management
│   │       ├── discovery/                # FE-15..16: GPS and map search
│   │       ├── serviceprovider/           # FE-17..18: local providers/services
│   │       ├── notification/             # FE-19: in-app and push notices
│   │       ├── administration/           # FE-20: admin operations
│   │       └── ai/                       # FE-21: AI integration adapter
│   ├── src/main/resources/
│   │   ├── db/migration/                 # Versioned Flyway/Liquibase scripts
│   │   └── i18n/
│   └── src/test/
│       ├── java/com/smartliving/unit/
│       ├── java/com/smartliving/integration/
│       ├── java/com/smartliving/architecture/
│       ├── java/com/smartliving/e2e/
│       └── resources/
│
├── AI_System/
│   ├── app/
│   │   ├── api/v1/                       # Versioned FastAPI endpoints
│   │   ├── application/                  # Use-case orchestration
│   │   │   ├── diagnosis/
│   │   │   └── anomaly/
│   │   ├── domain/                       # AI business concepts and policies
│   │   │   ├── diagnosis/
│   │   │   └── anomaly/
│   │   ├── infrastructure/              # Model, storage, queue adapters
│   │   │   ├── ml/
│   │   │   ├── storage/
│   │   │   └── messaging/
│   │   ├── schemas/
│   │   └── core/
│   ├── models/                           # Runtime model artifacts, not secrets
│   ├── scripts/
│   └── tests/{unit,integration,fixtures}/
│
├── DB/
│   ├── migrations/                       # Canonical schema history
│   ├── seeds/                            # Safe local/demo data
│   ├── fixtures/                         # Test data
│   └── docs/
│
├── infrastructure/
│   ├── docker/                           # Local images and compose fragments
│   ├── k8s/{base,overlays/{dev,staging,prod}}/
│   ├── monitoring/{prometheus,grafana/dashboards}/
│   └── terraform/{modules,environments/{dev,prod}}/
├── config/                              # Non-secret shared config templates
├── scripts/                             # Local CI/release/database helpers
└── docs/{architecture,adr,api,domain,runbooks,security}/
```

## 2. Server module template

Every business module under `Server/.../modules` follows this internal shape:

```text
<feature>/
├── api/http/
│   ├── controller/       # REST endpoints, auth annotations, status codes
│   ├── request/          # Input DTOs and API validation
│   ├── response/         # Output DTOs; never expose entities
│   └── mapper/           # HTTP DTO <-> application command/result
├── application/
│   ├── command/          # State-changing use cases
│   ├── query/            # Read use cases and read models
│   ├── service/          # Transaction boundary and orchestration
│   └── port/
│       ├── in/           # Use-case interfaces
│       └── out/          # Ports for persistence/external systems
├── domain/
│   ├── model/            # Aggregate roots, value objects, domain rules
│   ├── event/            # Events published after committed changes
│   ├── repository/       # Domain repository contracts
│   ├── service/          # Rules that do not belong to one entity
│   └── exception/        # Feature-specific business errors
└── infrastructure/
    ├── persistence/
    │   ├── entity/       # ORM-only persistence models
    │   ├── repository/   # ORM implementation of domain ports
    │   └── mapper/       # ORM entity <-> domain model
    ├── client/           # Maps, payment, AI, email, etc.
    ├── messaging/        # Event consumers/producers
    └── scheduler/        # Jobs and retryable background work
```

Example `auth` classes:

```text
auth/
├── api/http/controller/AuthController.java
├── api/http/request/{LoginRequest,RegisterRequest}.java
├── api/http/response/{LoginResponse,UserResponse}.java
├── application/service/AuthService.java
├── application/port/out/{UserRepositoryPort,TokenProviderPort}.java
├── domain/model/{User,Role,RefreshToken}.java
├── domain/repository/UserRepository.java
└── infrastructure/persistence/repository/UserRepositoryAdapter.java
```

## 3. Ownership boundaries

`minihouse` owns properties and addresses. `room` owns physical rooms and
pricing. `occupancy` owns the relationship between a resident and a room over
time; it should not be hidden inside `room`. `utility` owns electricity/water
readings, rates, invoices, and calculation policies. `maintenance` owns the
whole request-to-completion lifecycle, while `technician` owns technician
profiles and availability. `discovery` owns coordinates, radius search, and
map-provider adapters. `serviceprovider` owns businesses and their offerings.

Cross-module communication uses application ports or integration events. A
module must not import another module's `infrastructure` package. Shared code
must be framework-light and must never become a dumping ground for business
logic.

## 4. Operational requirements represented by the structure

- API versioning is under `api/v1` in AI and should be applied to Core API routes.
- Database changes are append-only migrations; never edit an applied migration.
- External providers are adapters behind ports, allowing local fakes in tests.
- Long-running AI/anomaly work runs asynchronously through messaging/jobs.
- Audit, correlation IDs, idempotency, validation, and error mapping are
  cross-cutting concerns handled in `common` and `config`.
- Secrets are supplied by deployment environments; they do not belong in this
  repository.
- Unit, integration, architecture, and end-to-end tests are separate so CI can
  run fast checks before expensive environment tests.
