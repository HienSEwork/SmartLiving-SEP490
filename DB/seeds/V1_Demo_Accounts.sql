-- Seed V1: demo accounts for every role. DEMO ONLY - applied when Database:SeedDemoData = true (Development).
-- Every account's password is Demo@123 (PBKDF2-SHA512, same format as Pbkdf2PasswordHasher).

DECLARE @pwd NVARCHAR(255) = N'PBKDF2-SHA512$210000$VUFs2byQolQ7bI62Cgy6Pg==$kmu0azwOjXHb3Sb6MClwCYbU3S1J+c4wtmGeePFTe9A=';
DECLARE @t DATETIME2 = '2026-09-01T08:00:00';

INSERT INTO Users (Id, Email, DisplayName, Phone, Role, PasswordHash, Status, EmailVerifiedAt, LastLoginAt, LockedAt, LockReason, CreatedAt, UpdatedAt)
VALUES
    ('20000000-0000-0000-0000-000000000001', N'admin@smartliving.local',       N'Quản trị viên SmartLiving', N'0900000001', N'ADMIN',      @pwd, N'ACTIVE',     @t,   NULL, NULL, NULL, @t, @t),
    ('20000000-0000-0000-0000-000000000002', N'demo@smartliving.local',        N'Nguyễn Văn Chủ',            N'0900000002', N'OWNER',      @pwd, N'ACTIVE',     @t,   NULL, NULL, NULL, @t, @t),
    ('20000000-0000-0000-0000-000000000003', N'resident@smartliving.local',    N'Trần Thị Lan',              N'0900000003', N'RESIDENT',   @pwd, N'ACTIVE',     @t,   NULL, NULL, NULL, @t, @t),
    ('20000000-0000-0000-0000-000000000004', N'technician@smartliving.local',  N'Lê Văn Điện',               N'0900000004', N'TECHNICIAN', @pwd, N'ACTIVE',     @t,   NULL, NULL, NULL, @t, @t),
    ('20000000-0000-0000-0000-000000000005', N'provider@smartliving.local',    N'Phạm Thị Giặt',             N'0900000005', N'PROVIDER',   @pwd, N'ACTIVE',     @t,   NULL, NULL, NULL, @t, @t),
    ('20000000-0000-0000-0000-000000000006', N'owner2@smartliving.local',      N'Võ Minh Nhà',               N'0900000006', N'OWNER',      @pwd, N'ACTIVE',     @t,   NULL, NULL, NULL, @t, @t),
    ('20000000-0000-0000-0000-000000000007', N'resident2@smartliving.local',   N'Hoàng Minh Tuấn',           N'0900000007', N'RESIDENT',   @pwd, N'ACTIVE',     @t,   NULL, NULL, NULL, @t, @t),
    ('20000000-0000-0000-0000-000000000008', N'resident3@smartliving.local',   N'Đặng Thu Hà',               N'0900000008', N'RESIDENT',   @pwd, N'ACTIVE',     @t,   NULL, NULL, NULL, @t, @t),
    ('20000000-0000-0000-0000-000000000009', N'technician2@smartliving.local', N'Bùi Văn Nước',              N'0900000009', N'TECHNICIAN', @pwd, N'ACTIVE',     @t,   NULL, NULL, NULL, @t, @t),
    ('20000000-0000-0000-0000-00000000000a', N'provider2@smartliving.local',   N'Nhà thuốc An Khang',        N'0900000010', N'PROVIDER',   @pwd, N'ACTIVE',     @t,   NULL, NULL, NULL, @t, @t),
    -- Auth edge cases: login must answer EMAIL_NOT_VERIFIED / ACCOUNT_LOCKED.
    ('20000000-0000-0000-0000-00000000000b', N'unverified@smartliving.local',  N'Người dùng chưa xác thực',  NULL,          N'RESIDENT',   @pwd, N'UNVERIFIED', NULL, NULL, NULL, NULL, @t, @t),
    ('20000000-0000-0000-0000-00000000000c', N'locked@smartliving.local',      N'Người dùng bị khóa',        NULL,          N'RESIDENT',   @pwd, N'LOCKED',     @t,   NULL, @t,   N'Vi phạm điều khoản sử dụng (dữ liệu demo)', @t, @t);
GO

INSERT INTO UserProfiles (UserId, AvatarUrl, DateOfBirth, Gender, Address, UpdatedAt)
VALUES
    ('20000000-0000-0000-0000-000000000002', NULL, '1985-04-12', N'Male',   N'12 Nguyễn Văn Cừ, Ninh Kiều, Cần Thơ', '2026-09-01T08:00:00'),
    ('20000000-0000-0000-0000-000000000003', NULL, '2003-02-20', N'Female', N'Châu Thành, Hậu Giang',               '2026-09-01T08:00:00'),
    ('20000000-0000-0000-0000-000000000007', NULL, '2002-11-05', N'Male',   N'Long Xuyên, An Giang',                '2026-09-01T08:00:00'),
    ('20000000-0000-0000-0000-000000000008', NULL, '2004-07-30', N'Female', N'Vĩnh Long',                           '2026-09-01T08:00:00');
GO
