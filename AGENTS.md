# SmartLiving Agent Rules

## 1. Mục tiêu

Agent phải thực hiện task với phạm vi nhỏ, có kiểm soát và không tạo thay đổi
ngoài yêu cầu. Mỗi task phải ưu tiên tính đúng đắn, khả năng review và không
làm ảnh hưởng đến module khác.

## 1.1. Bắt buộc khai báo task của thành viên

Trước khi code, mỗi thành viên phải khai báo task trên GitHub Issue/Project
hoặc trong task registry theo mẫu:

```text
Member: Hoài An
Task: Nearby service discovery bằng GPS/Google Maps
Feature scope: discovery
Allowed paths: Client/.../features/discovery, Server/.../modules/discovery
Out of scope: room, utility, maintenance, auth
Expected files: controller, service, map adapter, UI page, tests
Status: IN PROGRESS
```

Một thành viên chỉ được chỉnh các module/path đã khai báo. Ví dụ Hoài An làm
`discovery`/GPS thì không được code vào `room`, `utility`, `maintenance` hoặc
feature khác.

Nếu phát hiện cần sửa module ngoài scope:

1. dừng tại boundary hiện tại;
2. ghi rõ lý do và file cần sửa;
3. tạo task phụ hoặc xin owner module đó review/cho phép;
4. không tự tiện sửa để task “chạy được”.

Review không đồng nghĩa với quyền sửa. Người review có thể đọc toàn flow,
nhưng chỉ owner/task assignee được chỉnh code trong module đó, trừ khi task
được cập nhật rõ ràng.

## 2. Xác định scope trước khi code

Trước khi chỉnh sửa, agent phải xác định:

- task thuộc module/feature nào;
- file nào là entry point của task;
- dependency trực tiếp nào thật sự cần thay đổi;
- test nào cần thêm hoặc cập nhật;
- tiêu chí hoàn thành của task.

Nếu user yêu cầu task `Auth`, scope mặc định chỉ gồm:

```text
Server/.../modules/auth/**
Server/.../config/security/**       # chỉ khi cần
Server/.../common/security/**        # chỉ khi cần
Server/.../resources/db/migration/** # chỉ khi schema auth thay đổi
Server/.../test/**/auth/**           # test liên quan
```

Không được tự ý chỉnh `utility`, `maintenance`, `room`, `discovery` hoặc
feature khác để “đồng bộ style”.

## 3. Giới hạn số file

- Task thông thường: tối đa **8 file source/config/test**.
- Task nhỏ như sửa bug hoặc thêm endpoint: tối đa **5 file**.
- Task tạo feature mới: tối đa **12 file**, phải báo trước danh sách file.
- Không tính các file build sinh tự động như `target/`, `node_modules/`,
  `__pycache__/`.
- Nếu cần vượt giới hạn, agent phải dừng trước khi sửa thêm và báo:
  - lý do;
  - danh sách file bổ sung;
  - vì sao không thể tách thành task nhỏ hơn.

Không được tạo hàng loạt file placeholder chỉ để làm đẹp structure.

## 4. Quy tắc dependency và boundary

- Feature chỉ được import public API/application port của feature khác.
- Không import trực tiếp `infrastructure` hoặc persistence entity của feature
  khác.
- Code dùng chung phải thật sự generic mới được đặt vào `common`, `shared` hoặc
  `core`.
- Không chuyển code sang shared chỉ để né giới hạn scope.
- Nếu task tạo cross-feature dependency mới, phải ghi rõ dependency đó trong
  phần summary và thêm test boundary tương ứng.
- Nếu thay đổi schema dùng chung hoặc event contract, phải coi đó là task
  cross-feature và yêu cầu xác nhận trước.

## 5. Quy tắc chỉnh sửa

- Đọc file hiện tại trước khi sửa.
- Giữ nguyên behavior không liên quan.
- Không refactor, rename, format toàn project hoặc đổi architecture nếu user
  không yêu cầu.
- Không sửa API contract, database schema, config production hoặc security
  policy chỉ vì “tiện tay”.
- Không xóa file, endpoint, migration hoặc dữ liệu nếu chưa được yêu cầu rõ.
- Không hardcode secret, API key, password thật hoặc token.
- Demo credential phải ghi rõ là demo và không dùng trong production.

## 6. Test và verification

Mỗi task code phải có verification phù hợp trong cùng scope:

- bug fix: test tái hiện bug;
- endpoint: controller/service test;
- database change: migration validation;
- AI change: unit test cho input/output và safety fallback;
- client change: typecheck/build hoặc component test.

Agent phải chạy test nhỏ nhất liên quan trước, sau đó mới chạy test rộng hơn
nếu cần. Nếu test fail do code có sẵn ngoài scope, không sửa module đó âm thầm;
phải báo rõ nguyên nhân.

## 7. Quy trình mỗi task

1. Đọc `AGENTS.md` từ root tới thư mục đang chỉnh.
2. Tóm tắt scope và danh sách file dự kiến.
3. Kiểm tra dependency trực tiếp.
4. Sửa code trong scope nhỏ nhất.
5. Chạy test/typecheck liên quan.
6. Kiểm tra file thay đổi và phát hiện thay đổi ngoài scope.
7. Báo cáo file đã sửa, test đã chạy, rủi ro còn lại.

Nếu phát hiện task thực tế lớn hơn mô tả, agent phải chia task thành các bước
nhỏ và hỏi lại trước khi mở rộng scope.

## 7.1. Rule cho bug flow end-to-end

Với bug dạng “UI click nút nhưng không hoạt động”, agent phải **đọc và trace
đủ flow trước khi sửa**:

```text
Page/Screen
  -> Component/Button
  -> Form state / validator / event handler
  -> Hook / use-case / state manager
  -> API client / repository
  -> HTTP route / controller
  -> Request DTO / validation
  -> Application service/use case
  -> Domain rule
  -> Repository adapter / database
  -> Response DTO / state update / UI feedback
```

Quy tắc bắt buộc:

- Đọc cả frontend và backend path tương ứng, không đoán nguyên nhân chỉ từ UI.
- Kiểm tra request URL, HTTP method, payload, header/token, response status và
  error body.
- Xác định chính xác layer gây lỗi trước khi chỉnh sửa.
- Có thể đọc nhiều file trong flow, nhưng chỉ sửa file cần thiết.
- Không được sửa toàn bộ flow chỉ vì đang debug flow.
- Nếu bug nằm ở backend, không sửa component để che lỗi backend.
- Nếu bug nằm ở client, không sửa controller/service để tạo response đặc biệt
  cho client.
- Nếu chưa thể xác định nguyên nhân, phải báo các điểm đã kiểm tra và bằng
  chứng còn thiếu thay vì sửa thử nhiều module.

Ví dụ: nút `Create Mini-House` không hoạt động có thể phải đọc:

```text
admin-web/.../minihouse/pages/CreateMiniHousePage.tsx
admin-web/.../minihouse/widgets/MiniHouseForm.tsx
admin-web/.../minihouse/data/repositories/MiniHouseRepository.ts
admin-web/.../api-client/minihouse.ts
Server/.../modules/minihouse/api/http/controller/MiniHouseController.java
Server/.../modules/minihouse/api/http/request/CreateMiniHouseRequest.java
Server/.../modules/minihouse/application/service/MiniHouseService.java
Server/.../modules/minihouse/infrastructure/persistence/repository/...
```

Nhưng nếu nguyên nhân là thiếu `onSubmit`, chỉ sửa page/form và test UI; không
đụng vào auth, utility, maintenance hoặc database.

## 8. Quy tắc báo cáo

Cuối task phải báo ngắn gọn:

```text
Scope: modules/auth
Files changed: 5
Tests: mvn -q -Dtest=AuthServiceTest test
Out of scope: utility, maintenance, client
Risks: JWT provider chưa tích hợp production
```

## 9. Thứ tự ưu tiên khi có xung đột

```text
User request > safety/data protection > feature boundary > minimal diff > style
```
