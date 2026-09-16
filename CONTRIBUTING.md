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

| Feature | Allowed area |
|---|---|
| Auth | `Server/.../modules/auth`, auth security/config, auth tests |
| Profile | `Server/.../modules/profile`, profile client feature |
| Mini-House | `Server/.../modules/minihouse`, minihouse client feature |
| Room | `Server/.../modules/room`, room client feature |
| Resident | `Server/.../modules/resident`, resident client feature |
| Occupancy | `Server/.../modules/occupancy`, occupancy client feature |
| Utility/Billing | `Server/.../modules/utility`, utility client feature |
| Maintenance | `Server/.../modules/maintenance`, maintenance client feature |
| Technician | `Server/.../modules/technician`, technician client feature |
| Discovery/GPS | `Server/.../modules/discovery`, discovery client feature |
| Service Provider | `Server/.../modules/serviceprovider`, serviceprovider client feature |
| Notification | `Server/.../modules/notification`, notification client feature |
| Administration | `Server/.../modules/administration`, administration client feature |
| AI | `AI_System/app`, `Server/.../modules/ai`, AI client feature |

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
