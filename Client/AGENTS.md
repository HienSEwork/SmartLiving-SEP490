# Client Agent Rules

- Xác định app trước khi code: `apps/admin-web` hoặc `apps/mobile`.
- Feature UI chỉ sửa trong `src/features/<feature>` của app đó.
- Chỉ sửa `packages/*` khi logic thực sự dùng chung cho cả hai app.
- Không thay đổi design system, routing toàn app hoặc API client trong task
  feature nếu không cần thiết.
- Mỗi feature phải giữ tách biệt `data`, `domain`, `presentation`.
- Không import implementation nội bộ của feature khác.
- Task UI phải chạy typecheck/build của đúng app đã sửa.

Ví dụ task `auth` trong admin web không được tự sửa màn hình maintenance hoặc
mobile auth trừ khi acceptance criteria yêu cầu cross-app behavior.

