# Server Agent Rules

## Technology baseline

- ASP.NET Core 8 Web API, .NET 8 SDK, EF Core 8, SQL Server 2022, AutoMapper, YARP gateway
- C# nullable reference types and implicit usings enabled; warnings are errors

## Architecture (bắt buộc – sai kiến trúc là lỗi nghiêm trọng)

3 layer, phụ thuộc một chiều, client chỉ đi qua API Gateway:

```text
Client ─► SmartLiving.Gateway ─► SmartLiving.Api ─► SmartLiving.BLL ─► SmartLiving.DAL ─► SQL Server
```

- `SmartLiving.Api` chỉ reference `SmartLiving.BLL`. Controller chỉ inject `I<Feature>Service`
  (namespace `SmartLiving.BLL.Services.Interfaces`), nhận/trả DTO của BLL bọc trong `ApiResponse<T>`.
  Không `DbContext`, không repository, không model trong API.
- `SmartLiving.BLL` chỉ reference `SmartLiving.DAL`. Service chứa business rule/validation, dùng repository +
  `IUnitOfWork`, map model ↔ DTO bằng AutoMapper `Profile` trong `Mappings/`. Lỗi nghiệp vụ ném `BusinessException`.
- `SmartLiving.DAL` không reference project nào. Chỉ có model, `DbContext`, configuration, repository, migration runner.
- Không thêm endpoint/port nào cho client gọi thẳng Core API hoặc AI System; mọi request của client đi qua gateway.
- `LayerDependencyTests` phải luôn pass.

## Feature scope

Một task feature chỉ được chạm vào các file của feature đó ở từng layer:

```text
Server/src/SmartLiving.Api/Controllers/<Feature>Controller.cs
Server/src/SmartLiving.BLL/DTOs/<Feature>/
Server/src/SmartLiving.BLL/Services/Interfaces/I<Feature>Service.cs
Server/src/SmartLiving.BLL/Services/Implementations/<Feature>Service.cs
Server/src/SmartLiving.BLL/Mappings/<Feature>Profile.cs
Server/src/SmartLiving.DAL/Models/<Model>.cs
Server/src/SmartLiving.DAL/Configurations/<Model>Configuration.cs
Server/src/SmartLiving.DAL/Repositories/{Interfaces,Implementations}/<Model>Repository.cs
DB/migrations/V{n}_<Feature>.sql                     # khi đổi schema
Server/tests/SmartLiving.Tests/<Feature>/
```

`appsettings*.json`, `DependencyInjection.cs`, middleware và gateway chỉ sửa khi task yêu cầu.

## Auth-specific rule

Task Auth được phép thay đổi `AuthController`, `DTOs/Auth`, `IAuthService`/`AuthService`, `AuthProfile`,
`BLL/Security`, repository User/AuthOtp/RefreshToken và auth tests. Không chỉnh profile, administration hoặc
business service khác để “hoàn thiện login” nếu không nằm trong acceptance criteria.

## Verification

`dotnet test Server/SmartLiving.sln` (bao gồm architecture tests). Không chạy formatter/rewrite toàn `Server`
nếu task chỉ liên quan một feature.
