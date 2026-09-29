# Production project structure

SmartLiving's Core API is an ASP.NET Core 8 / EF Core 8 / SQL Server 2022 application organised in **three
layers** (Presentation → Business Logic → Data Access) behind a **YARP API Gateway**. AI remains a separate
FastAPI microservice. The binding rules are in [ARCHITECTURE.md](../../ARCHITECTURE.md).

## Repository tree

```text
Main App/
├── Client/
│   └── apps/admin-web/src/
│       ├── app/                          # bootstrap, layouts, routes
│       ├── shared/api/gateway.ts         # the ONLY API base URL (API Gateway)
│       └── features/<feature>/           # data / domain / presentation per feature
│
├── Server/
│   ├── SmartLiving.sln
│   ├── src/
│   │   ├── SmartLiving.Gateway/          # YARP API Gateway: routing, CORS, gateway secret
│   │   ├── SmartLiving.Api/              # Presentation: Controllers/, Middlewares/, Extensions/
│   │   ├── SmartLiving.BLL/              # Business: DTOs/, Services/, Mappings/, Security/, Integrations/
│   │   └── SmartLiving.DAL/              # Data access: Models/, Context/, Configurations/, Repositories/, Database/
│   └── tests/SmartLiving.Tests/          # API, architecture and migration tests
│
├── AI_System/                            # FastAPI AI microservice (reached via gateway /ai/** or by the BLL)
├── DB/                                   # versioned SQL: migrations/ (schema), seeds/ (demo data)
├── contracts/                            # OpenAPI and event schemas
├── infrastructure/                       # Docker Compose, Cloudflare
└── docs/                                 # architecture, API, runbooks
```

## Feature template (one slice per layer)

```text
SmartLiving.Api/Controllers/RoomController.cs                    # HTTP only
SmartLiving.BLL/DTOs/Rooms/RoomResponse.cs                        # request/response records
SmartLiving.BLL/Services/Interfaces/IRoomService.cs              # contract used by the controller
SmartLiving.BLL/Services/Implementations/RoomService.cs          # rules, validation, UnitOfWork
SmartLiving.BLL/Mappings/RoomProfile.cs                           # AutoMapper Room <-> RoomResponse
SmartLiving.DAL/Models/Room.cs                                    # entity + RoomStatus constants
SmartLiving.DAL/Configurations/RoomConfiguration.cs               # table, keys, FKs, CHECKs, indexes
SmartLiving.DAL/Repositories/Interfaces/IRoomRepository.cs
SmartLiving.DAL/Repositories/Implementations/RoomRepository.cs
DB/migrations/V{n}_<Feature>.sql                                  # schema change, applied on API start
```

Example: FE-01 Authentication

```text
Api/Controllers/AuthController.cs
BLL/DTOs/Auth/AuthRequests.cs, AuthResponses.cs
BLL/Services/Interfaces/IAuthService.cs, BLL/Services/Implementations/AuthService.cs
BLL/Mappings/AuthProfile.cs, BLL/Security/*
DAL/Models/User.cs, AuthOtp.cs, RefreshToken.cs
DAL/Repositories/*/UserRepository.cs, AuthOtpRepository.cs, RefreshTokenRepository.cs
DB/migrations/V1_Authentication.sql
```

## Technology rules

- Clients call only the gateway; the Core API rejects requests without the gateway secret.
- Controllers use BLL service interfaces only; no `DbContext`, repository or model in the API project.
- BLL maps models to DTOs with AutoMapper; models never leave the BLL.
- DAL has no dependency on BLL or API. Schema changes are versioned under `DB/migrations`.
- AI calls from the server go through `BLL/Integrations/Ai`; AI output is advisory.
- External providers (maps, email, push, storage) sit behind interfaces in `BLL/Integrations` so tests can fake them.

Read [CONTRIBUTING.md](../../CONTRIBUTING.md) before changing a feature.
