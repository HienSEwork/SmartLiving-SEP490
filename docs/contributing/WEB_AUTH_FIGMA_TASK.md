# Triển khai thiết kế Figma cho đăng nhập và tài khoản SmartLiving

## Khung giao diện công khai

- Member: Nhóm giao diện web SmartLiving
- Task: Dùng khung Lối về cho sáu trang truy cập công khai. Hỗ trợ bàn phím và điện thoại.
- Feature scope: FE-01, phần trình bày của admin-web.
- Allowed paths: Client/apps/admin-web/src/shared/ui/PublicFormLayout.tsx, Client/apps/admin-web/src/shared/ui/account-access.css, Client/apps/admin-web/src/features/auth/presentation/components.tsx, Client/apps/admin-web/src/main.tsx
- Expected files: 4 tệp mã nguồn.
- Verification: form, liên kết điều hướng, trạng thái OTP và build admin-web.
- Status: COMPLETE

## Luồng xác thực và lời mời kỹ thuật viên

- Member: Nhóm giao diện web SmartLiving
- Task: Áp dụng mẫu Figma cho sáu luồng xác thực đang có.
- Feature scope: FE-01 xác thực và FE-14 nhận lời mời kỹ thuật viên.
- Allowed paths: Client/apps/admin-web/src/features/auth/presentation/pages/{LoginPage,RegisterPage,ForgotPasswordPage,ResetPasswordPage,VerifyEmailPage}.tsx, Client/apps/admin-web/src/features/technician/presentation/pages/AcceptInvitationPage.tsx
- Expected files: 6 tệp mã nguồn.
- Verification: thử đăng ký, đăng nhập, kích hoạt, khôi phục và kiểm tra chuyển trang với Gateway giả lập.
- Status: COMPLETE

## Hồ sơ, bảo mật và thông báo

- Member: Nhóm giao diện web SmartLiving
- Task: Đồng bộ các trang tài khoản với thiết kế đã duyệt, dùng dữ liệu tài khoản thật theo vai trò.
- Feature scope: FE-01, FE-02, FE-19, phần trình bày của cổng tài khoản.
- Allowed paths: Client/apps/admin-web/src/features/auth/presentation/pages/ChangePasswordPage.tsx, Client/apps/admin-web/src/features/profile/presentation/pages/UserProfilePage.tsx, Client/apps/admin-web/src/features/notification/presentation/pages/NotificationCenterPage.tsx, Client/apps/admin-web/src/shared/ui/AccountSummary.tsx, Client/apps/admin-web/src/shared/ui/account-access.css
- Expected files: 5 tệp mã nguồn.
- Verification: hồ sơ, đổi mật khẩu, hộp thông báo và kiểm tra bố cục ở 320/390/768/1440 px.
- Status: COMPLETE

Build TypeScript/Vite đạt, 29 kiểm thử có sẵn đạt. Playwright Chromium đã kiểm tra 52 trạng thái với Gateway giả lập riêng, gồm tất cả vai trò và bốn chiều rộng từ 320 đến 1440 px.
