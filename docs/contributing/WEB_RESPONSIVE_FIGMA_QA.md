# Kiểm thử giao diện web theo Figma

**Thành viên** Nhóm giao diện SmartLiving.

**Trạng thái** Hoàn tất ngày 29/11/2026 cho bản build `index-Bhp3Hnfc.js`.

**Phạm vi** Đối chiếu 52 màn hình theo vai trò trong Figma với các đường dẫn đang hoạt động của admin-web. Kiểm tra ở 320, 390, 768 và 1440 px, điều hướng bằng ngăn kéo, biểu mẫu và bảng có dữ liệu.

**Tệp phụ trách** Tài liệu này. Kịch bản và ảnh kiểm thử chạy trong thư mục tạm. Nhóm giao diện xử lý thay đổi trong mã nguồn ứng dụng.

**Môi trường** Chromium qua Playwright, bản build của admin-web tại `http://127.0.0.1:5199`. Các phiên, thông báo, phòng, người ở, hồ sơ trạm, hóa đơn và phiếu bảo trì dùng dữ liệu thử qua API giả lập trong trình duyệt.

## Kết quả theo vai trò

| Vai trò | Trang | Lượt kiểm tra kích thước |
| --- | ---: | ---: |
| Công khai | 6 | 24 |
| Chủ trọ | 18 | 72 |
| Cư dân | 11 | 44 |
| Quản trị viên | 8 | 32 |
| Trạm dịch vụ | 5 | 20 |
| Kỹ thuật viên | 4 | 16 |
| **Tổng** | **52** | **208** |

Cả 208 lượt đều hiển thị đúng đường dẫn, tiêu đề và nội dung. Chiều rộng tài liệu khớp chiều rộng viewport ở cả bốn mốc. Toàn bộ 138 lượt mở menu ở 320, 390 và 768 px đều có liên kết theo vai trò, nhận focus khi mở, đóng bằng Escape và trả focus cho nút mở.

Mười một ca tương tác đã kiểm tra chọn/lọc và xét duyệt trạm, cập nhật hồ sơ, tạo hồ sơ bằng mã mời, chỉnh sửa danh mục, tạo dịch vụ nháp, cấp mã mời, xét dịch vụ do chủ trọ giới thiệu, mở xác nhận đổi vai trò, ghi chỉ số điện, đối chiếu phòng trong luồng lập hóa đơn và điền yêu cầu sửa chữa. Các thao tác có tác động dữ liệu được dừng ở bước xem lại hoặc hủy. Bộ kiểm thử Node hiện có đạt 29/29.

Ảnh ở 390 và 1440 px cho cả 52 màn hình, bảng kết quả JSON theo vai trò và kịch bản kiểm tra nằm tại `%TEMP%\sl-route-responsive-qa`. Phép đo bao phủ giao diện React với dữ liệu cố định. Việc gửi thư, cập nhật cơ sở dữ liệu, tải tệp từ dịch vụ bên ngoài và trải nghiệm trên thiết bị vật lý cần kiểm tra trong môi trường tích hợp.
