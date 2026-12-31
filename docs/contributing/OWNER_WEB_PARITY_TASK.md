# Đồng bộ giao diện tổng quan chủ trọ với Figma

Member: SmartLiving design team  
Task: Áp dụng ba màn hình phòng, bảo trì và điện nước từ SmartLiving.fig lên cổng web chủ trọ, cùng điều hướng thích ứng và bàn phím cho ngăn kéo.  
Feature scope: Dashboard chủ trọ và điều hướng portal trên admin-web.  
Allowed paths: Client/apps/admin-web/src/app/DashboardPage.tsx, Client/apps/admin-web/src/app/dashboardData.ts, Client/apps/admin-web/src/app/Sidebar.tsx, Client/apps/admin-web/src/app/Topbar.tsx, Client/apps/admin-web/src/app/portal-shell.css, docs/contributing/OWNER_WEB_PARITY_TASK.md.  
Expected files: Màn hình tổng quan, phong cách hiển thị và sửa bàn phím trong menu bên.  
Out of scope: Auth, landing page, thay đổi hợp đồng API, triển khai production.  
Status: VERIFIED.

Đã chạy bản dựng admin-web và 29 kiểm thử hiện có. Bộ kiểm thử trình duyệt với dữ liệu mẫu kiểm tra ba tab ở 320, 390, 768, 1024 và 1440 px, bộ lọc và URL, trạng thái trống/lỗi, 16 liên kết chủ trọ, thao tác bàn phím của ngăn kéo và menu tài khoản cho cả năm vai trò.
