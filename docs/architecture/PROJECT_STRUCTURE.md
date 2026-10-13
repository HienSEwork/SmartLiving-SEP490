# Project structure

SmartLiving's Core API is an ASP.NET Core 8 / EF Core 8 / SQL Server 2022 application organised **by feature, in
vertical slices** (one folder per use case) behind a **YARP API Gateway**. AI remains a separate FastAPI
microservice. The binding rules are in [ARCHITECTURE.md](../../ARCHITECTURE.md).

## Repository tree

```text
Main App/
├── AGENTS.md · CLAUDE.md · CONTRIBUTING.md   # rules for members and coding agents
├── ARCHITECTURE.md · README.md
├── Client/                                   # web client (React + Vite + Tailwind)
│   └── apps/admin-web/src/
│       ├── app/                              # bootstrap, layouts, routes, navigation
│       ├── shared/                           # gateway client (the ONLY API base URL), UI kit
│       └── features/<feature>/               # data / domain / presentation per feature
├── Server/                                   # Core API, gateway and tests (.NET 8)
│   ├── SmartLiving.sln · Server.csproj       # Server.csproj = local runner that starts API + gateway
│   ├── src/
│   │   ├── SmartLiving.Gateway/              # YARP: routing, CORS, gateway secret (:8088)
│   │   ├── SmartLiving.Api/                  # Core API host (:8080)
│   │   │   ├── Features/<Feature>/<UseCase>/ #   Endpoint + Handler + Request/Response of one use case
│   │   │   ├── Features/<Feature>/Shared/    #   pieces shared by the use cases of that feature
│   │   │   ├── Common/                       #   ApiResponse, ErrorResponse, Actor, claims helpers
│   │   │   ├── Middlewares/ · Extensions/    #   gateway-only, exception mapping, JWT, Swagger, registration
│   │   │   └── Program.cs
│   │   ├── SmartLiving.Infrastructure/       # EF Core, repositories, security, email/storage/push/maps/AI clients
│   │   └── SmartLiving.Domain/               # entities, status constants, BusinessException, roles
│   └── tests/SmartLiving.Tests/              # API tests per feature (SQLite), architecture + OpenAPI tests
├── AI_System/                                # FastAPI AI microservice (reached via gateway /ai/** or the API)
├── DB/                                       # versioned SQL: migrations/ (schema), seeds/ (demo data)
├── infrastructure/                           # Docker Compose (SQL Server, Redis, AI), Cloudflare tunnel
├── docs/                                     # architecture, ADRs, API notes, runbooks, reports
└── scripts/                                  # repository scripts (e.g. split_migrations.py)
```

Local-only files are git-ignored: `config/`, personal scripts under `scripts/`, `*.xlsx`,
`Server/src/SmartLiving.Gateway/appsettings.Development.json`, uploaded files under `SmartLiving.Api/storage/`.

## Inside the Core API

```text
SmartLiving.Api/Features/
├── Auth/                       Register, Login, RefreshToken, Logout, SendOtp, VerifyEmail,
│                               ForgotPassword, VerifyResetOtp, ResetPassword, ChangePassword, GetCurrentUser
│   └── Shared/                 AuthRules, OtpService, SessionService, AuthOptions, AuthProfile
├── Maintenance/
│   ├── Requests/               SubmitMaintenanceRequest, ListMaintenanceRequests, GetMaintenanceRequestDetails,
│   │                           EditMaintenanceRequest, CancelMaintenanceRequest
│   ├── Assignments/            GetMaintenanceBoard, AssignTechnician, ReassignTechnician, CancelAssignment
│   ├── Tasks/                  ListMyTasks, GetTaskDetails, AcceptTask, RecordTaskProgress, CompleteTask
│   ├── History/                ListMaintenanceHistory, GetMaintenanceRecord, ListRoomMaintenanceHistory,
│   │                           ListMyMaintenanceHistory, RecordAssessment
│   └── Shared/                 MaintenanceWorkflowService, MaintenanceDetailService, TaskAccessService, …
├── Rooms/ · Technicians/ · Profiles/ · Notifications/ · ServiceProviders/ · LocalServices/ · MiniHouses/
├── Discovery/ · Administration/ · Ai/ · Billing/ · Contracts/ · Occupancies/ · Payments/ · Residents/ · Utilities/
└── Health/
```

`SmartLiving.Infrastructure` mirrors the feature names: `Persistence/Configurations/<Feature>/`,
`Repositories/<Feature>/`; `SmartLiving.Domain/Entities/<Feature>/` holds the entities.

## Example: FE-04 Room

```text
Api/Features/Rooms/CreateRoom/CreateRoomEndpoint.cs        # POST /api/v1/rooms
Api/Features/Rooms/CreateRoom/CreateRoomRequest.cs
Api/Features/Rooms/CreateRoom/CreateRoomHandler.cs
Api/Features/Rooms/Shared/{RoomResponse,RoomProfile,RoomValidation,RoomAccessService}.cs
Domain/Entities/Rooms/Room.cs
Infrastructure/Persistence/Configurations/Rooms/RoomConfiguration.cs
Infrastructure/Repositories/Rooms/{IRoomRepository,RoomRepository}.cs
DB/migrations/V3_MiniHouse_Room.sql
tests/SmartLiving.Tests/Room/RoomApiTests.cs
```

## Technology rules

- Clients call only the gateway; the Core API rejects requests without the gateway secret.
- Endpoints hold HTTP concerns only and inject their own handler; handlers hold the use case.
- Entities never leave the API; handlers map them to response records with AutoMapper.
- Infrastructure has no dependency on the API. Schema changes are versioned under `DB/migrations`.
- AI calls from the server go through `Infrastructure/Ai`; AI output is advisory.
- External providers (maps, email, push, storage) sit behind interfaces in Infrastructure so tests can fake them.

Read [CONTRIBUTING.md](../../CONTRIBUTING.md) before changing a feature.
