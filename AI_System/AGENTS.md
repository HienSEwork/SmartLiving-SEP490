# AI System Agent Rules

- Diagnosis và anomaly detection là hai scope riêng; không sửa cả hai trong
  một task nếu không được yêu cầu.
- API schema phải được cập nhật cùng test khi thay đổi request/response.
- Model/provider adapter nằm trong `infrastructure`; không đưa SDK vào domain.
- Không commit model artifact lớn, credential hoặc dữ liệu người dùng thật.
- Mọi output diagnosis phải giữ confidence, severity và safety guidance.
- Thay đổi AI API phải cập nhật contract và `Server/src/**/Features/Ai` adapter trong
  cùng task hoặc tạo task integration riêng, không sửa ngẫu nhiên module khác.
- Chạy unit test AI trước integration test; không yêu cầu model thật cho test
  unit.
