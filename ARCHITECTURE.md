# SmartLiving architecture

SmartLiving is built as **clients → API Gateway → Core API (3-layer) → SQL Server**, plus a separate AI
microservice. This is mandatory for every feature; deviating from it is an architecture defect.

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

## 2. Core API: three layers

| Layer | Project | Contains | May reference |
|---|---|---|---|
| Presentation | `SmartLiving.Api` | `Controllers/`, `Middlewares/`, `Extensions/`, `Program.cs` | **BLL only** |
| Business Logic | `SmartLiving.BLL` | `DTOs/`, `Services/Interfaces`, `Services/Implementations`, `Mappings/` (AutoMapper Profiles), `Exceptions/`, `Security/`, `Integrations/`, `Options/`, `Constants/` | **DAL only** |
| Data Access | `SmartLiving.DAL` | `Models/`, `Context/`, `Configurations/`, `Repositories/Interfaces`, `Repositories/Implementations` (+ `UnitOfWork`), `Database/` (SQL migration runner) | nothing |

Request flow of one feature:

```text
RoomController ──► IRoomService ──► RoomService ──► IRoomRepository ──► RoomRepository ──► SmartLivingDbContext
   (Api)            (BLL)          (BLL, maps with     (DAL)              (DAL)
                                    RoomProfile)
       ◄── ApiResponse<RoomResponse> (DTO) ◄── mapper.Map<RoomResponse>(Room model)
```

Rules:

- Controllers depend only on `I<Name>Service` from `SmartLiving.BLL.Services.Interfaces`; they never see models,
  repositories or `DbContext`. They receive/return BLL DTOs wrapped in `ApiResponse<T>`.
- Services hold all business rules and validation, use repositories + `IUnitOfWork`, and map models ↔ DTOs with
  AutoMapper profiles in `BLL/Mappings`. Models are never returned to the API.
- Repositories hold data access only (queries, add/update/remove). No business rules, no DTOs.
- Business failures are `BusinessException(ErrorKind, code, message, field)`; `ExceptionHandlingMiddleware`
  maps them to 400/401/403/404/409 with `{ success: false, code, message, field }`.
- Registration is automatic: `I<Name>Service` ↔ `<Name>Service`, `I<Name>Repository` ↔ `<Name>Repository`.
- The rules are enforced by `Server/tests/SmartLiving.Tests/Architecture/LayerDependencyTests.cs`
  (assembly references, controller dependencies, interface per service/repository) and by
  `DisableTransitiveProjectReferences` in `SmartLiving.Api.csproj` (DAL types do not even compile in the API).

## 3. Adding a feature (checklist)

1. **DAL** – model in `Models/`, mapping in `Configurations/<Model>Configuration.cs`, repository interface +
   implementation, and a new `DB/migrations/V{n}_<Feature>.sql` (see [DB/README.md](DB/README.md)).
2. **BLL** – request/response records in `DTOs/<Feature>/`, `I<Feature>Service` + `<Feature>Service`,
   `<Feature>Profile` in `Mappings/`.
3. **Api** – `<Feature>Controller` in `Controllers/` with `[Authorize(Roles = AppRoles.…)]`.
4. **Gateway** – nothing to do for `/api/**`; add a route only for a new backend service.
5. **Client** – call `${GATEWAY_API_URL}/<route>` from the feature's data layer.
6. Tests in `Server/tests/SmartLiving.Tests`.

## 4. Feature ownership

| Feature | Controller / service | Owner |
|---|---|---|
| FE-01 Authentication | `Auth` | HienNN |
| FE-02 Profile | `Profile` | LocTT |
| FE-03 Mini-House | `MiniHouse` | HienNN |
| FE-04 Room | `Room` | VinhLT |
| FE-05 Resident | `Resident` | LocTT |
| FE-06 Occupancy | `Occupancy` | HienNN |
| FE-07/08 Electricity & Water | `Utility` | PhucNV |
| FE-09 Utility Billing | `Billing` | PhucNV |
| FE-10..12 Maintenance | `Maintenance` | AnNCH |
| FE-13 Maintenance History, FE-14 Technician | `Maintenance`, `Technician` | LocTT |
| FE-15/16 Nearby & Map | `Discovery` | VinhLT |
| FE-17 Service Provider, FE-18 Local Service | `ServiceProvider`, `LocalService` | VinhLT |
| FE-19 Notification | `Notification` | PhucNV |
| FE-20 System Administration | `Administration` | HienNN |
| FE-21 AI | `Ai` | AnNCH |
| FE-22 Rental Contract | `Contract` | HienNN |
| FE-23 Monthly Payment | `Payment` | PhucNV |

Full repository layout: [docs/architecture/PROJECT_STRUCTURE.md](docs/architecture/PROJECT_STRUCTURE.md).
