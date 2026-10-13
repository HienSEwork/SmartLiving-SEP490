# SmartLiving architecture

SmartLiving is built as **clients → API Gateway → Core API (feature-based, vertical slices) → SQL Server**, plus a
separate AI microservice. This is mandatory for every feature; deviating from it is an architecture defect.

```text
admin-web / mobile ──HTTP──► SmartLiving.Gateway (YARP, :8088) ──► SmartLiving.Api (:8080) ──► SQL Server 2022
                                         │                                   │
                                         └── /ai/** ──► AI_System (:8000) ◄──┘ (server-to-server only)
```

## 1. Clients call only the API Gateway

- The web and mobile clients know exactly one base URL: the gateway (`VITE_API_URL=http://localhost:8088/api/v1`,
  see `Client/apps/admin-web/src/shared/api/gateway.ts`). They never call `:8080` (Core API) or `:8000` (AI).
- The gateway stamps `X-Gateway-Secret` on every request it forwards and owns CORS.
- The Core API rejects any request without that secret (`GatewayOnlyMiddleware` → `403 GATEWAY_REQUIRED`);
  only `/health` is open for container probes. In Docker only the gateway port is published.
- Clients have no project/package reference to the backend: they share nothing but the HTTP contract.

## 2. Core API: package by feature (vertical slices)

Code is grouped by **business feature**, then by **use case**, never by technical type. Everything one use case
needs (endpoint, request/response, handler) sits in one folder; the database and external services sit behind it
in Infrastructure; entities and business invariants sit in Domain.

| Project | Contains | May reference |
|---|---|---|
| `SmartLiving.Api` | `Features/<Feature>/<UseCase>/` slices, `Features/<Feature>/Shared/`, `Common/` (ApiResponse, Actor, claims), `Middlewares/`, `Extensions/`, `Program.cs` | Infrastructure, Domain |
| `SmartLiving.Infrastructure` | `Persistence/` (DbContext, `Configurations/<Feature>/`, UnitOfWork, SQL migration runner), `Repositories/<Feature>/`, `Security/`, `Email/`, `Storage/`, `Push/`, `Maps/`, `Ai/` | Domain |
| `SmartLiving.Domain` | `Entities/<Feature>/` (entities with their status constants and invariants), `Exceptions/`, `Constants/` (roles) | nothing |
| `SmartLiving.Gateway` | YARP routes, CORS, gateway secret | nothing |

### One feature

```text
SmartLiving.Api/Features/Rooms/
├── CreateRoom/
│   ├── CreateRoomEndpoint.cs        # HTTP only: route, [Authorize], status code; injects CreateRoomHandler
│   ├── CreateRoomRequest.cs         # input of this use case
│   └── CreateRoomHandler.cs         # the use case: validation, rules, repositories, unit of work
├── GetRoomById/ …
├── ListRooms/ …
├── UpdateRoom/ …
├── DeleteRoom/ …
└── Shared/                          # used by several use cases of THIS feature only
    ├── RoomResponse.cs              # response shared by several use cases
    ├── RoomProfile.cs               # AutoMapper profile
    ├── RoomValidation.cs            # static input rules
    └── RoomAccessService.cs         # data scope / helpers that need repositories
```

A large feature may group its use cases one level deeper (`Features/Maintenance/{Requests,Assignments,Tasks,History}/<UseCase>/`).

Naming and namespaces:

- Use case folders are verbs: `CreateRoom`, `ListRooms`, `AssignTechnician`, `RecordTaskProgress`.
- Files: `<UseCase>Endpoint.cs`, `<UseCase>Handler.cs`, `<UseCase>Request.cs` / `<UseCase>Contracts.cs` (several records).
- Every file of a feature uses the namespace `SmartLiving.Api.Features.<Feature>` (folders below the feature are
  for reading, not for namespaces). Entities all live in `SmartLiving.Domain.Entities`; repositories in
  `SmartLiving.Infrastructure.Repositories`.

### Request flow

```text
CreateRoomEndpoint ──► CreateRoomHandler ──► IRoomRepository ──► RoomRepository ──► SmartLivingDbContext
    (Api, HTTP)          (Api, use case)       (Infrastructure)     (Infrastructure)
        ◄── ApiResponse<RoomResponse> ◄── mapper.Map<RoomResponse>(Room entity from Domain)
```

### Rules

- **Endpoint** = one class, one public action, one use case. It derives from `ControllerBase`, keeps `[ApiController]`,
  `[Tags("<Feature>")]`, the route and the authorization attributes, and injects only its own handler (or a `Shared`
  service of its feature). No business logic in endpoints.
- **Handler** = one sealed class with one `HandleAsync`. It holds the rules of the use case, uses repositories and
  `IUnitOfWork`, maps entities to responses with AutoMapper, and throws `BusinessException(ErrorKind, code, message, field)`
  for expected failures (`ExceptionHandlingMiddleware` turns them into 400/401/403/404/409).
- **Shared** holds only what two or more use cases of the same feature really share. A helper used by one use case
  stays in that use case's folder.
- **Features are isolated.** A feature never uses another feature's handlers, services or DTOs. Data of another
  feature is read through Infrastructure repositories. The only cross-feature calls go through a declared public
  contract (today: `Notifications/Shared/INotificationService`, used to send notifications).
- **Common** (`SmartLiving.Api/Common`) is for code with no feature: `ApiResponse`, `ErrorResponse`, `Actor`
  (caller id + role) and the claims helpers. Do not move feature code to Common to share it.
- Entities never leave the API: responses are records. Repositories hold data access only (no rules, no DTOs).
- Registration is automatic (`Extensions/FeatureRegistration.cs`): every `*Handler` by its type, every `*Service` by
  `I<Name>Service` when that interface exists, otherwise by its type; every `I<Name>Repository` ↔ `<Name>Repository`.
- Enforced by `Server/tests/SmartLiving.Tests/Architecture/ArchitectureTests.cs` (project references, one endpoint +
  handler per use case, endpoints depend only on their feature, no cross-feature imports except public contracts) and
  `OpenApiTests.cs` (every endpoint documented, no route or schema clash).

### Front end (admin-web)

The client is organised the same way: `Client/apps/admin-web/src/features/<feature>/{data,domain,presentation}`, plus
`app/` (bootstrap, routes, layout) and `shared/` (gateway client, UI kit). A feature folder only imports from itself
and `shared/`.

## 3. Adding a use case (checklist)

1. **Domain** – entity or invariant change in `Domain/Entities/<Feature>/`.
2. **Infrastructure** – mapping in `Persistence/Configurations/<Feature>/`, repository method in
   `Repositories/<Feature>/`, and a new `DB/migrations/V{n}_<Feature>.sql` when the schema changes
   (see [DB/README.md](DB/README.md)). Take the next free `V{n}` on `main`; never edit an applied script.
3. **Api** – folder `Features/<Feature>/<UseCase>/` with `<UseCase>Endpoint.cs`, `<UseCase>Handler.cs` and its
   request/response; shared pieces of the feature in `Features/<Feature>/Shared/`.
4. **Gateway** – nothing to do for `/api/**`; add a route only for a new backend service.
5. **Client** – call `${GATEWAY_API_URL}/<route>` from `features/<feature>/data`.
6. **Tests** – `Server/tests/SmartLiving.Tests/<Feature>/` through the HTTP API.

## 4. Feature ownership

| Feature | Folder (`Features/…`) | Owner |
|---|---|---|
| FE-01 Authentication | `Auth` | HienNN |
| FE-02 Profile | `Profiles` | LocTT |
| FE-03 Mini-House | `MiniHouses` | HienNN |
| FE-04 Room | `Rooms` | VinhLT |
| FE-05 Resident | `Residents` | LocTT |
| FE-06 Occupancy | `Occupancies` | HienNN |
| FE-07/08 Electricity & Water | `Utilities` | PhucNV |
| FE-09 Utility Billing | `Billing` | PhucNV |
| FE-10..12 Maintenance | `Maintenance` | AnNCH |
| FE-13 Maintenance History, FE-14 Technician | `Maintenance/History`, `Technicians` | LocTT |
| FE-15/16 Nearby & Map | `Discovery` | VinhLT |
| FE-17 Service Provider, FE-18 Local Service | `ServiceProviders`, `LocalServices` | VinhLT |
| FE-19 Notification | `Notifications` | PhucNV |
| FE-20 System Administration | `Administration` | HienNN |
| FE-21 AI | `Ai` | AnNCH |
| FE-22 Rental Contract | `Contracts` | HienNN |
| FE-23 Monthly Payment | `Payments` | PhucNV |

Full repository layout: [docs/architecture/PROJECT_STRUCTURE.md](docs/architecture/PROJECT_STRUCTURE.md).
Decision record: [docs/adr/0002-feature-based-vertical-slices.md](docs/adr/0002-feature-based-vertical-slices.md).
