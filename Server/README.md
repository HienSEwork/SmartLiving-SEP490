# SmartLiving Core API

ASP.NET Core 8, EF Core 8, SQL Server 2022, AutoMapper. Three layers + an API Gateway
(rules in [ARCHITECTURE.md](../ARCHITECTURE.md)):

```text
Server/
├── SmartLiving.sln
├── src/
│   ├── SmartLiving.Gateway/          # YARP API Gateway (:8088) – the only entry point for clients
│   ├── SmartLiving.Api/              # Presentation layer (:8080) – references BLL only
│   │   ├── Controllers/              #   <Feature>Controller: HTTP only, calls I<Feature>Service
│   │   ├── Middlewares/              #   GatewayOnlyMiddleware, ExceptionHandlingMiddleware
│   │   ├── Extensions/               #   JWT, Swagger, rate limiting, claims helpers
│   │   └── Program.cs
│   ├── SmartLiving.BLL/              # Business Logic Layer – references DAL only
│   │   ├── DTOs/<Feature>/           #   request / response records (+ Common/ApiResponse, ErrorResponse)
│   │   ├── Services/Interfaces/      #   I<Feature>Service
│   │   ├── Services/Implementations/ #   <Feature>Service: rules, validation, transactions
│   │   ├── Mappings/                 #   AutoMapper <Feature>Profile (model <-> DTO)
│   │   ├── Exceptions/               #   BusinessException + ErrorKind
│   │   ├── Security/                 #   password hashing, JWT, token revocation
│   │   ├── Integrations/             #   Email, AI System, Maps, Storage, Push clients
│   │   ├── Options/ Constants/       #   AuthOptions, AppRoles
│   │   └── DependencyInjection.cs    #   AddBusinessLogicLayer()
│   └── SmartLiving.DAL/              # Data Access Layer – references nothing
│       ├── Models/                   #   entity classes + status constants
│       ├── Context/                  #   SmartLivingDbContext
│       ├── Configurations/           #   IEntityTypeConfiguration per model (keys, FKs, CHECKs, indexes)
│       ├── Repositories/Interfaces/  #   IGenericRepository<T>, I<Model>Repository, IUnitOfWork
│       ├── Repositories/Implementations/
│       ├── Database/                 #   SqlMigrationRunner (DB/migrations), DatabaseInitializer
│       └── DependencyInjection.cs    #   AddDataAccessLayer()
└── tests/SmartLiving.Tests/          # API tests (SQLite), architecture tests, migration tests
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
