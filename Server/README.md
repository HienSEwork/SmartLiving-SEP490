# SmartLiving Core API

The backend is a modular monolith. The Java root package is
`com.smartliving`; business modules live under
`com.smartliving.modules.<feature>`.

Each module is split into four layers:

```text
<feature>/
├── api/http/             # controllers and request/response DTOs
├── application/         # commands, queries, use cases, ports
├── domain/              # aggregates, value objects, rules, events
└── infrastructure/      # ORM, external clients, messaging, schedulers
```

For example, authentication is owned by `modules.auth`:

```text
modules/auth/
├── api/http/controller/AuthController.java
├── api/http/request/LoginRequest.java
├── api/http/response/LoginResponse.java
├── application/service/AuthService.java
├── application/port/out/UserRepositoryPort.java
├── domain/model/User.java
├── domain/repository/UserRepository.java
└── infrastructure/persistence/repository/UserRepositoryAdapter.java
```

See the root architecture document for module ownership and dependency rules.
