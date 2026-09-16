# Server Agent Rules

## Feature scope

Backend task phải bắt đầu từ một module cụ thể dưới:

```text
Server/src/main/java/com/smartliving/modules/<feature>/
```

Một task feature chỉ được chạm vào các layer của chính feature đó:

```text
api/
application/
domain/
infrastructure/
```

Các file ngoài feature chỉ được sửa khi là dependency trực tiếp và phải nêu rõ:

- `config/**`: wiring/configuration cần thiết;
- `common/**`: error, response, security dùng chung;
- `src/main/resources/db/migration/**`: migration của feature;
- `src/test/**`: test của feature.

## Backend boundary rules

- Controller không gọi repository trực tiếp.
- Application service không trả persistence entity ra API.
- Domain không phụ thuộc Spring MVC, ORM, HTTP client hoặc AI SDK.
- Repository adapter của module này không được dùng trực tiếp trong module khác.
- Cross-module request phải đi qua application port hoặc event.
- Mỗi database migration chỉ có một owner module.

## Auth-specific rule

Task Auth được phép thay đổi auth, security config, security common code và
auth test. Không được chỉnh profile, administration hoặc business service để
“hoàn thiện login” nếu không nằm trong acceptance criteria.

## Verification

Ưu tiên lệnh test theo module hoặc package. Không chạy formatter/rewrite toàn
`Server` nếu task chỉ liên quan một feature.

