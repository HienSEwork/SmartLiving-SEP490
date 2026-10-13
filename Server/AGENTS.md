# Server Agent Rules

## Technology baseline

- ASP.NET Core 8 Web API, .NET 8 SDK, EF Core 8, SQL Server 2022, AutoMapper, YARP gateway
- C# nullable reference types and implicit usings enabled; warnings are errors

## Architecture (bắt buộc – sai kiến trúc là lỗi nghiêm trọng)

Chia package theo feature (vertical slice), client chỉ đi qua API Gateway. Chi tiết: [ARCHITECTURE.md](../ARCHITECTURE.md).

```text
Client ─► SmartLiving.Gateway ─► SmartLiving.Api (Features/<Feature>/<UseCase>) ─► SmartLiving.Infrastructure ─► SQL Server
                                                   └────────────── SmartLiving.Domain ◄──────────┘
```

- `SmartLiving.Api/Features/<Feature>/<UseCase>/`: mỗi use case một thư mục gồm `<UseCase>Endpoint.cs`
  (chỉ HTTP, inject đúng handler của mình), `<UseCase>Handler.cs` (nghiệp vụ, một `HandleAsync`) và request/response.
- `Features/<Feature>/Shared/`: chỉ chứa thứ ≥ 2 use case **của cùng feature** dùng chung (response, AutoMapper
  profile, rule tĩnh, service hỗ trợ).
- Không feature nào dùng handler/service/DTO của feature khác. Dữ liệu của feature khác đọc qua repository trong
  Infrastructure. Hợp đồng công khai duy nhất hiện tại: `Notifications/Shared/INotificationService`.
- `SmartLiving.Infrastructure` chỉ reference `Domain`: DbContext, configuration, repository, UnitOfWork, migration
  runner, security, email/storage/push/maps/AI client.
- `SmartLiving.Domain` không reference gì: entity, hằng trạng thái, `BusinessException`, `AppRoles`.
- Entity không bao giờ trả ra API; lỗi nghiệp vụ ném `BusinessException`.
- Không thêm endpoint/port nào cho client gọi thẳng Core API hoặc AI System.
- `ArchitectureTests` và `OpenApiTests` phải luôn pass.

## Feature scope

Một task feature chỉ được chạm vào file của feature đó:

```text
Server/src/SmartLiving.Api/Features/<Feature>/**                    # slices + Shared của feature
Server/src/SmartLiving.Domain/Entities/<Feature>/**                 # khi đổi entity
Server/src/SmartLiving.Infrastructure/Persistence/Configurations/<Feature>/**
Server/src/SmartLiving.Infrastructure/Repositories/<Feature>/**
DB/migrations/V{n}_<Feature>.sql                                    # khi đổi schema (lấy số kế tiếp trên main)
Server/tests/SmartLiving.Tests/<Feature>/
```

`Common/`, `Extensions/`, `Middlewares/`, `Program.cs`, `appsettings*.json` và gateway chỉ sửa khi task yêu cầu.

## Auth-specific rule

Task Auth được phép thay đổi `Features/Auth/**`, `Infrastructure/Security/**`, repository User/AuthOtp/RefreshToken,
entity trong `Domain/Entities/Auth/` và auth tests. Không chỉnh profile, administration hoặc feature khác để
“hoàn thiện login” nếu không nằm trong acceptance criteria.

## Verification

`dotnet test Server/SmartLiving.sln` (bao gồm architecture tests). Không chạy formatter/rewrite toàn `Server`
nếu task chỉ liên quan một feature.
