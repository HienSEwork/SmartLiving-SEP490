# SmartLiving contribution rules

## Bắt buộc trước khi bắt đầu task

Mỗi thành viên phải tạo hoặc nhận một GitHub Issue/Task trước khi code. Nội
dung tối thiểu:

```text
Member:
Task:
Feature/module:
Allowed paths:
Out of scope:
Acceptance criteria:
Expected files:
```

Task chỉ được bắt đầu sau khi module owner hoặc team lead xác nhận scope.

## Quy tắc ownership

Mỗi feature sở hữu đúng một thư mục ở mỗi project (xem [ARCHITECTURE.md](ARCHITECTURE.md)):
`Server/src/SmartLiving.Api/Features/<Feature>/` (mọi use case + `Shared/`), `Domain/Entities/<Feature>/`,
`Infrastructure/Persistence/Configurations/<Feature>/`, `Infrastructure/Repositories/<Feature>/`, script
`DB/migrations/V{n}_*`, test `Server/tests/SmartLiving.Tests/<Feature>/` và `Client/apps/*/src/features/<f>/`.

| Feature | `Features/…` (Api) | Entities / repositories | Integration dùng thêm |
|---|---|---|---|
| Auth | `Auth` | User, Role, AuthOtp, RefreshToken | `Infrastructure/Security`, `Infrastructure/Email` |
| Profile | `Profiles` | UserProfile, IdentityDocument | `Infrastructure/Storage` |
| Mini-House | `MiniHouses` | MiniHouse, MiniHouseDocument | |
| Room | `Rooms` | Room | |
| Resident | `Residents` | Resident | |
| Occupancy | `Occupancies` | Occupancy | |
| Contract | `Contracts` | RentalContract | |
| Utility/Billing | `Utilities`, `Billing` | UtilityTariff, MeterReading, Invoice, InvoiceItem | |
| Payment | `Payments` | MonthlyDue, Payment | |
| Maintenance | `Maintenance` | MaintenanceRequest/Attachment/Assignment/Task/Event/Assessment | `Infrastructure/Storage` |
| Technician | `Technicians` | Technician | |
| Discovery/GPS | `Discovery` | — | `Infrastructure/Maps` |
| Service Provider | `ServiceProviders`, `LocalServices` | ServiceProvider, LocalService, ServiceCategory | |
| Notification | `Notifications` | AppNotification, NotificationPreference | `Infrastructure/Push` |
| Administration | `Administration` | AuditLog (+ User read) | |
| AI | `Ai` + `AI_System/app` | AiDiagnosis, AiAnomalyAlert | `Infrastructure/Ai` |

Ví dụ: Hoài An đăng ký `Discovery/GPS` thì chỉ được code trong discovery và
các file integration/config trực tiếp cần cho Google Maps. Không được sửa
`room`, `utility`, `maintenance` hoặc auth.

## Khi cần cross-module change

Không tự ý mở rộng scope. Hãy:

1. ghi dependency vào issue;
2. tag owner module bị ảnh hưởng;
3. cập nhật `Allowed paths` và `Expected files`;
4. chia thành task phụ nếu thay đổi lớn;
5. chỉ code sau khi scope được xác nhận.

Đọc code của module khác để trace flow hoặc review là được; commit thay đổi
vào module đó thì không được phép nếu chưa được assign.

## Commit và push

- Mỗi thành viên **tự commit và tự push thủ công** bằng tài khoản Git của mình,
  sau khi đã tự đọc lại `git diff`.
- AI agent / coding assistant **không được commit, push, merge hay tạo PR hộ**;
  agent chỉ sửa code và gợi ý commit message (xem [AGENTS.md](AGENTS.md) §1.0).
- Commit message theo Conventional Commits: `<type>(<scope>): <mô tả>`,
  ví dụ `fix(auth): reject expired OTP on password reset`.
- Commit, branch và PR **không được chứa tên agent/AI** (`Co-Authored-By: Claude`,
  `Generated with …`, `Copilot`, `ChatGPT`, …). PR vi phạm sẽ bị yêu cầu sửa lại
  lịch sử commit trước khi review.
- Không push thẳng lên `main`; tạo branch `<type>/<fe-id>-<mô-tả>`, ví dụ
  `feat/fe-04-room-crud`, rồi mở Pull Request.

## Pull request

PR phải có:

- link đến task/issue đã khai báo;
- module owner và feature scope;
- danh sách files/modules đã thay đổi;
- xác nhận không sửa ngoài scope;
- test/verification đã chạy;
- screenshot hoặc API example nếu thay đổi UI/API.

PR có thay đổi ngoài scope sẽ được yêu cầu tách hoặc cập nhật ownership trước
khi review tiếp.
