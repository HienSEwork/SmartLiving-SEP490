# Web and Figma screen refresh

Member: SmartLiving web project team (user-requested task)

Status: COMPLETE

Scope covers the existing admin-web presentation across public, account and role-specific workspaces and Figma screen delivery. Work packages are public landing and chrome, portal and account layout, shared visual tokens, and screen rendering/export. Preserve current working-tree changes and application workflows. Source entry points are LandingPage, PublicChrome, portal chrome, auth presentation and shared style/theme files. Use local demonstration data for design exports. Verify the admin-web build, screen inventory and responsive renders.

Production baseline b7d5cdb was matched against the live frontend. The workspace is isolated from ongoing local work. Feature presentation work is split by module to replace legacy hard-coded action and neutral utility classes with shared design tokens. Business logic, authorization and gateways stay in their existing modules.

- auth: 1 presentation file(s)
- discovery: 2 presentation file(s)
- maintenance: 7 presentation file(s)
- minihouse: 1 presentation file(s)
- occupancy: 1 presentation file(s)
- room: 1 presentation file(s)
- serviceprovider: 1 presentation file(s)
- technician: 2 presentation file(s)

## Áp dụng bản Figma đã nhập vào web

Member: SmartLiving web project team
Status: COMPLETE
Task: Đưa giao diện SmartLiving trong Figma Drafts lên các trang hiện hữu của admin-web. Kiểm tra trên điện thoại, tablet và desktop bằng dữ liệu thử ngoài ứng dụng.

Các gói công việc có phạm vi độc lập dưới Client/apps/admin-web.

| Gói | File dự kiến | Kết quả |
| --- | --- | --- |
| Hệ thống giao diện portal | tailwind.config.js, index.html, src/styles.css, src/app/App.tsx, src/shared/ui/Pagination.tsx, src/shared/ui/WorkspaceUi.tsx | Màu, typography, tiêu đề, bộ lọc, trạng thái chọn, bảng và phân trang dễ dùng trên màn hình nhỏ. |
| Phòng | src/features/room/presentation/pages/RoomManagementPage.tsx, src/features/room/presentation/widgets/RoomFloorPlan.tsx | Sơ đồ phòng theo tầng và bảng thông tin phòng đang chọn. Duy trì các thao tác hiện có. |
| Bảo trì | src/features/maintenance/presentation/pages/MaintenanceManagementPage.tsx, src/features/maintenance/presentation/components/MaintenanceBoard.tsx, src/features/maintenance/presentation/components/ui.tsx, src/features/maintenance/presentation/pages/TechnicianTasksPage.tsx | Bảng tiến độ theo trạng thái, các hàng đợi nghiệp vụ và giao việc thực. |
| Cư dân | src/features/resident/presentation/pages/ResidentHomePage.tsx, src/features/resident/presentation/pages/ResidentManagementPage.tsx | Thông tin phòng, hợp đồng và khoản cần thanh toán thật theo bố cục Figma. |
| Hóa đơn | src/features/billing/presentation/pages/BillingInvoicesPage.tsx | Danh sách hóa đơn theo kỳ và bảng chi tiết; giữ luồng tạo hóa đơn và đơn giá. |
| Trạm dịch vụ, quản trị | src/features/serviceprovider/presentation/pages/BusinessProfilePage.tsx, src/features/administration/presentation/pages/UserAdminPage.tsx | Đồng bộ tiêu đề, bố cục hồ sơ, trạng thái và hành động theo vai trò. |

Đầu vào là bản thiết kế SmartLiving.fig trong Dashboard-Mau cùng dữ liệu qua các feature API hiện có. Đối chiếu route/role, kiểm tra responsive, keyboard, trạng thái rỗng/lỗi và build admin-web. Tác vụ màn hình đăng nhập, tổng quan chủ trọ và kiểm tra toàn tuyến được đăng ký riêng.

Nhóm kiểm thử responsive phụ trách riêng `src/features/serviceprovider/presentation/pages/BusinessProfilePage.tsx` cho quản trị tại `/providers` và trạm tại `/provider-profile`. Đối chiếu danh sách, hồ sơ được chọn, lịch sử và biểu mẫu với thiết kế theo vai trò.

- Gói mã mời và dịch vụ đối chiếu `ProviderInvitationsPage.tsx`, `SponsoredServicesPage.tsx` và `LocalServiceManagementPage.tsx` trong `src/features/serviceprovider/presentation/pages/`. Giữ các quy tắc mã mời, xác nhận của chủ trọ và phê duyệt của quản trị viên.
- Gói quản trị tài khoản đối chiếu `src/features/administration/presentation/pages/UserAdminPage.tsx` và `src/features/administration/presentation/components/UsersTab.tsx`. Giữ quyền quản lý, lọc và thao tác xác nhận trên từng tài khoản.
Phần danh sách–chi tiết dùng riêng cho `/residents` của chủ trọ và `/my-tasks` của kỹ thuật viên. Các trang sử dụng chung `Client/apps/admin-web/src/shared/ui/record-directory.css` cho bảng chọn dòng, bố cục hồ sơ và ngăn tiến trình, giữ nguyên API, biểu mẫu và quyền thao tác. Entrypoint nạp CSS: `Client/apps/admin-web/src/main.tsx`. Đã hoàn thành hai route và kiểm tra tại 320, 390, 768, 1024, 1440 px. Đã thử nhận việc, gửi tiến độ, sửa hồ sơ cư dân, đổi bộ lọc và tải lại sau lỗi qua gateway giả lập trong trình duyệt.

### Các màn nghiệp vụ còn lại

Member: SmartLiving web project team. Status: COMPLETE.
Các gói trình bày độc lập dưới `Client/apps/admin-web/src/features`. Kiểm tra bằng bản dựng và các route thực trong trình duyệt.

- Điện nước. Allowed paths: `utility/presentation/pages/UtilityMeterPage.tsx`. Sổ chỉ số, chi tiết đang chọn và thao tác ghi kỳ thật.
- Khám phá. Allowed paths: `discovery/presentation/pages/NearbyDiscoveryPage.tsx`. Bản đồ và danh sách theo bố cục đã duyệt, giữ điều hướng trên điện thoại.
- Hồ sơ nhà và lưu trú. Allowed paths: `minihouse/presentation/pages/MiniHouseManagementPage.tsx` và `occupancy/presentation/pages/OccupancyManagementPage.tsx` cùng component trình bày đang được các entry point này dùng nếu cần. Áp dụng bộ component cho phần chọn nhà/phòng và biểu mẫu.
- Hợp đồng và thu tiền. Allowed paths: `contract/presentation/pages/ContractManagementPage.tsx`, `payment/presentation/pages/PaymentConfirmationPage.tsx`. Áp dụng bố cục theo vai trò và component dùng chung.
- Hỗ trợ sự cố. Allowed paths: `ai/presentation/pages/AiDiagnosisPage.tsx`. Bố cục phiếu chẩn đoán và gợi ý theo quyền hiện hữu.

- Xác minh cư dân. Allowed path: `profile/presentation/pages/IdentityReviewsPage.tsx`. Danh sách hồ sơ, bảng đối chiếu và các thao tác xét duyệt hiện có.
- Danh bạ kỹ thuật và lịch sử. Allowed paths: `technician/presentation/pages/TechnicianRosterPage.tsx`, `maintenance/presentation/pages/MaintenanceHistoryPage.tsx`. Tiêu đề gọn, trạng thái và mở hồ sơ từ bàn phím.

Điều chỉnh gói hệ thống giao diện: thêm `postcss.config.js` để Vite từ workspace và bản phát hành cùng nạp Tailwind của admin-web theo vị trí file cấu hình.


### Bàn giao web

Landing Lối về và hệ thống giao diện theo vai trò đã được áp dụng trong admin-web. Bản build được kiểm tra tại http://127.0.0.1:5199. Các thay đổi trong thư mục web so với HEAD gồm 55 file đã có và 23 file mới, tính cả tài nguyên của các lượt thiết kế trước.

TypeScript, Vite và 29/29 kiểm thử Node đạt. 52 màn hình theo vai trò đã được kiểm tra ở 320, 390, 768 và 1440 px. Các luồng chọn phòng, mở phiếu bảo trì, đọc hóa đơn, mở biểu mẫu ghi chỉ số, bàn giao phòng ba bước và điều hướng tab bằng bàn phím được kiểm tra riêng trên bản build. Xem [biên bản kiểm thử](WEB_RESPONSIVE_FIGMA_QA.md).

Các phép thử dùng API giả lập trong Chromium. Luồng nhận/trả phòng tại /occupancy kế thừa cách lưu trong phiên của trang hiện tại. UI hiển thị giới hạn này ở cả hai biểu mẫu. Bản giao diện đã được phát hành lên smartlivinghome.online lúc 18:30 ngày 29/11/2026 (giờ Việt Nam).

Gợi ý commit cho thành viên:

```text
feat(web): apply SmartLiving Figma designs across the portal

- align the public landing page and role workspaces with shared design components
- adapt navigation, detail panels and forms for mobile and tablet screens
```

### Phát hành web ngày 29/11/2026

- Dịch vụ được cập nhật là `web` trong Compose project `smartliving`. Gateway dùng cùng tên miền tại `/api/v1`.
- Bản phát hành `ui-20261129-112616-be6a8` phục vụ `index-BhzvXQJ3.js` và `index-lDzr6T1g.css`. Hai tệp JS/CSS của bản trước cũng tiếp tục truy cập được cho các trình duyệt đang mở.
- Kiểm tra trên tên miền công khai đạt 20/20, gồm trang chủ, đường dẫn sâu, ảnh, font, JS/CSS, trạng thái web và phản hồi xác thực của Gateway.
- Image trước phát hành và bản sao tệp nguồn đã thay đổi được giữ trong phạm vi SmartLiving. Thư mục phát hành trên VPS là `/opt/smartliving/releases/ui-20261129-112616-be6a8`.
