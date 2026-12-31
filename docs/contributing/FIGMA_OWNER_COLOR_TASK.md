# SmartLiving · Dashboard màu và bàn giao Figma
Member: SmartLiving design team
Task: Cải tiến màu sắc vùng nội dung dashboard, typography, giữ sidebar đã duyệt; đưa landing page và dashboard lên Figma theo quyền của người dùng.
Feature scope: tài sản thiết kế cổng chủ trọ và landing page Lối về.
Allowed paths: Figma/Web-Refresh/Dashboard-Mau/**, Figma/Web-Refresh/Loi-ve/** và bản đăng ký này.
Expected files: bộ ba frame dashboard/ảnh xem trước, font Montserrat có giấy phép, trang Lối về cùng tệp SVG và ZIP được cập nhật, gói Figma có thể nhập nếu cần.
Out of scope: API contracts, deployment production, quyền chia sẻ Figma.
Verification: kiểm tra chữ tiếng Việt, độ tương phản, menu theo vai trò, ảnh trong landing và kết quả ghi vào Figma nếu kết nối được.
Status: Hoàn tất. Đã nhập bản thiết kế vào Figma Drafts và mở kiểm tra landing cùng ba màn tổng quan.

## Áp dụng vào web theo yêu cầu tiếp theo

Member: SmartLiving web project team
Task: Áp dụng bản đã chọn vào Client/apps/admin-web và kiểm tra responsive.
Scope 1 (landing): src/pages/LandingPage.tsx, LandingPage.css, LandingTrace.tsx và public/loi-ve/**. Giữ liên kết thực, luồng đăng nhập và bộ tính điện.
Scope 2 (owner): src/app/DashboardPage.tsx, dashboardData.ts, portal-shell.css, Sidebar.tsx, App.tsx hoặc một stylesheet tổng quan chuyên biệt khi cần. Dùng nguồn thật qua các public feature interfaces; bảo toàn các đích nghiệp vụ và thông báo lỗi.
Verification: typecheck, build, tests admin-web và thử luồng normal entry ở 320/390/768/1024/1440, cả menu cảm ứng, keyboard, dữ liệu trống/lỗi và bảng.
Status: Landing và tổng quan chủ trọ đã được áp dụng trong admin-web.

Đã kiểm tra vòng focus khi nhóm cuối của menu di động đang thu gọn, phím Escape và điều hướng bàn phím.

Phụ thuộc đọc dữ liệu: dashboardData sử dụng đầu đọc phòng và lưu trú trong src/features/room/index.ts, src/features/room/data/roomApi.ts và src/features/occupancy/data/datasources/occupancyApi.ts. Tận dụng GET qua gateway với bộ lọc nhà tùy chọn đã có sẵn. Tác vụ trang chủ gồm src/pages/LandingTrace.tsx và import CSS trong src/main.tsx.
Thanh công cụ trong src/app/Topbar.tsx chứa bộ chọn nhà và menu tài khoản trên desktop và mobile. Trang chủ dùng Link trong src/shared/ui/PublicChrome.tsx.

Tệp Figma Design ngoại tuyến: Figma/Web-Refresh/Dashboard-Mau/SmartLiving.fig, gồm trang Lối về và ba màn hình dashboard. Kiểm tra mở lại tệp, lớp chữ, vector và các thành phần dùng chung.

## Hoàn thiện Figma trước

Member: SmartLiving design team
Task: Bổ sung các màn hình theo danh mục đường dẫn và vai trò, bố cục điện thoại, bộ thành phần chung, liên kết nguyên mẫu và kiểm tra tệp Figma Design.
Feature scope: thiết kế Figma của các trang SmartLiving, tra cứu danh mục hiện có trong navigation.ts và App.tsx.
Allowed paths: Figma/Web-Refresh/Dashboard-Mau/SmartLiving.fig, Figma/Web-Refresh/Dashboard-Mau/Xem-truoc.jpg, Figma/Web-Refresh/Loi-ve và bản đăng ký này. Dữ liệu dựng tạm được tạo ngoài kho mã nguồn.
Verification: giải mã tệp thiết kế, kiểm tra màn hình, kích thước, font chữ, tài nguyên ảnh và liên kết component. Nhập tệp vào Drafts khi tài khoản Figma đã đăng nhập.
Status: Hoàn tất. Đã nhập bản thiết kế vào Figma Drafts và mở kiểm tra landing cùng ba màn tổng quan.

### Kết quả bàn giao thiết kế

- Tệp SmartLiving.fig có 65 khung giao diện, 3 khung chuyển động và 11 trang thiết kế. Có 52 màn hình theo vai trò cho các đường dẫn chuyên môn và xác thực, 4 khung mẫu desktop, 5 khung điện thoại, 4 khung tablet.
- Gồm 69 component gốc, 432 instance, 13 lớp Auto Layout và 20 biến màu/khoảng cách. Prototype có 13 điểm bắt đầu, 405 hành động chuyển cảnh, trong đó có chuyển động hero.
- Hai công cụ độc lập đã đọc lại tệp, kiểm tra ảnh, lớp chữ tiếng Việt và các tham chiếu. SHA-256 của bản bàn giao: a4dbda4a32dfaafb941918fd80be05834f8d65be85e29f6a7d4bf57458dbe41a.
- Ảnh xem nhanh: Figma/Web-Refresh/Dashboard-Mau/Xem-truoc.jpg. Tệp đã được nhập vào Drafts của tài khoản đã đăng nhập.
