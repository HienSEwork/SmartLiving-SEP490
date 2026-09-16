# Prompt mẫu: debug một flow end-to-end

Dùng prompt này khi một thao tác UI không hoạt động.

```text
Bạn đang làm việc trong dự án SmartLiving.

Bug:
- Khi ở [page/screen], người dùng click nút [button name] nhưng [triệu chứng].
- Expected: [kết quả đúng].
- Actual: [kết quả hiện tại].

Task:
1. Trace toàn bộ flow từ UI đến database và ngược lại:
   Page/Screen -> Component -> event handler/form state -> hook/use-case
   -> API client/repository -> controller -> request DTO/validation
   -> application service -> domain rule -> repository/database
   -> response DTO -> state update -> UI feedback.
2. Đọc các file liên quan ở cả Client và Server trước khi sửa.
3. Kiểm tra bằng chứng: browser console, network request, URL, method,
   payload, headers/token, HTTP status, response body và server log.
4. Xác định root cause duy nhất hoặc liệt kê các root cause có bằng chứng.
5. Chỉ sửa các file trực tiếp cần thiết cho bug này.

Scope mặc định:
- Feature: [auth/minihouse/room/...]
- Client app: [admin-web/mobile]
- Không sửa feature khác.
- Tối đa 8 file source/config/test.
- Nếu cần vượt giới hạn hoặc thay đổi API contract/database schema,
  hãy dừng và báo danh sách file + lý do trước khi sửa.

Output trước khi code:
- Flow đã trace:
- Root cause dự kiến:
- Files sẽ đọc:
- Files dự kiến sửa:
- Test/verification sẽ chạy:

Sau khi code:
- Nêu files thực sự đã sửa.
- Nêu test đã chạy và kết quả.
- Nêu các layer đã kiểm tra nhưng không cần sửa.
- Không refactor hoặc format các module ngoài scope.
```

## Ví dụ prompt cụ thể

```text
Nút Create Mini-House trên admin-web không tạo được dữ liệu.

Expected:
- Submit form tạo POST /api/v1/minihouses.
- Server trả 201 và object vừa tạo.
- UI đóng modal, hiển thị toast thành công và refresh danh sách.

Actual:
- Click không thấy request trong Network tab.
- Không có error hiển thị.

Hãy trace full flow từ CreateMiniHousePage/Form đến MiniHouseController,
MiniHouseService và persistence adapter để xác định root cause. Vì chưa có
request trong Network, ưu tiên kiểm tra form submit, validation và event
handler trước; vẫn đọc backend contract để xác minh expected request.

Chỉ sửa feature minihouse của admin-web và các file backend minihouse nếu có
bằng chứng cần thiết. Không sửa auth, room, utility, maintenance hoặc global
config trừ khi chứng minh được đó là root cause. Tối đa 8 file.
```
