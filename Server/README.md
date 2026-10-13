# SmartLiving Core API

ASP.NET Core 8, EF Core 8, SQL Server 2022, AutoMapper. Code is packaged by feature in vertical slices, behind
an API Gateway (rules in [ARCHITECTURE.md](../ARCHITECTURE.md)):

```text
Server/
├── SmartLiving.sln
├── Server.csproj                       # local runner: starts the Core API and the gateway together
├── src/
│   ├── SmartLiving.Gateway/            # YARP API Gateway (:8088) – the only entry point for clients
│   ├── SmartLiving.Api/                # Core API host (:8080)
│   │   ├── Features/<Feature>/
│   │   │   ├── <UseCase>/              #   <UseCase>Endpoint (HTTP) + <UseCase>Handler (rules) + request/response
│   │   │   └── Shared/                 #   responses, AutoMapper profile, helpers shared inside the feature
│   │   ├── Common/                     #   ApiResponse, ErrorResponse, Actor, claims helpers
│   │   ├── Middlewares/                #   GatewayOnlyMiddleware, ExceptionHandlingMiddleware
│   │   ├── Extensions/                 #   JWT, Swagger, rate limiting, FeatureRegistration
│   │   └── Program.cs
│   ├── SmartLiving.Infrastructure/     # references Domain only
│   │   ├── Persistence/                #   SmartLivingDbContext, Configurations/<Feature>/, UnitOfWork, Database/ (migration runner)
│   │   ├── Repositories/<Feature>/     #   I<Entity>Repository + <Entity>Repository
│   │   ├── Security/                   #   password hashing, JWT, token revocation
│   │   ├── Email/ Storage/ Push/ Maps/ Ai/
│   │   └── DependencyInjection.cs      #   AddInfrastructure()
│   └── SmartLiving.Domain/             # references nothing
│       ├── Entities/<Feature>/         #   entities + status constants and invariants
│       ├── Exceptions/                 #   BusinessException + ErrorKind
│       └── Constants/                  #   AppRoles
└── tests/SmartLiving.Tests/            # API tests per feature (SQLite), architecture, OpenAPI and migration tests
```

## Run locally

```bash
# 1. database (+ Redis) – or use a local SQL Server and override ConnectionStrings__SmartLiving
docker compose -f ../infrastructure/docker/docker-compose.yml up -d sqlserver redis
# 2. Core API (applies DB/migrations and demo seeds on start)
dotnet run --project src/SmartLiving.Api
# 3. API Gateway – clients and Swagger go through here
dotnet run --project src/SmartLiving.Gateway
```

- API through the gateway: `http://localhost:8088/api/v1/...`
- Swagger (Development): `http://localhost:8088/swagger`
- Calling `http://localhost:8080` directly returns `403 GATEWAY_REQUIRED` (only `/health` is open).
- Tests: `dotnet test SmartLiving.sln`.

AutoMapper 15 is used (older versions have CVE-2026-32933). It runs without a key and logs a warning; put the
team's free Community license in `AutoMapper:LicenseKey` to silence it.
