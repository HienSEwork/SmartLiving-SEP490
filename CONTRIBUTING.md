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

Mỗi feature sở hữu một "lát" ở mỗi layer (xem [ARCHITECTURE.md](ARCHITECTURE.md)):
`Api/Controllers/<F>Controller.cs`, `BLL/DTOs/<F>/`, `BLL/Services/*/I<F>Service.cs|<F>Service.cs`,
`BLL/Mappings/<F>Profile.cs`, các model/configuration/repository của nó trong `DAL`, script `DB/migrations/V{n}_*`,
và `Client/apps/*/src/features/<f>/`.

| Feature | `<F>` (controller / service / profile) | DAL models |
|---|---|---|
| Auth | `Auth` + `BLL/Security` | User, Role, AuthOtp, RefreshToken |
| Profile | `Profile` | UserProfile, IdentityDocument |
| Mini-House | `MiniHouse` | MiniHouse, MiniHouseDocument |
| Room | `Room` | Room |
| Resident | `Resident` | Resident |
| Occupancy | `Occupancy` | Occupancy |
| Contract | `Contract` | RentalContract |
| Utility/Billing | `Utility`, `Billing` | UtilityTariff, MeterReading, Invoice, InvoiceItem |
| Payment | `Payment` | MonthlyDue, Payment |
| Maintenance | `Maintenance` | MaintenanceRequest/Attachment/Assignment/Task/Assessment |
| Technician | `Technician` | Technician |
| Discovery/GPS | `Discovery` + `BLL/Integrations/Maps` | — |
| Service Provider | `ServiceProvider`, `LocalService` | ServiceProvider, LocalService, ServiceCategory |
| Notification | `Notification` + `BLL/Integrations/Push` | AppNotification, NotificationPreference |
| Administration | `Administration` | AuditLog (+ User read) |
| AI | `Ai` + `BLL/Integrations/Ai`, `AI_System/app` | AiDiagnosis, AiAnomalyAlert |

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
