-- Seed V6: move the demo data of seed V4 to the Mekong Delta and the South, where SmartLiving is used. DEMO ONLY.
-- Seeds V1-V5 are not edited (the runner rejects a changed checksum), so the 20 houses V4 placed in Hà Nội and
-- Đà Nẵng, their owners' addresses and the northern / central hometowns are rewritten here.

-- ---------------------------------------------------------------- Mini-Houses: name, address and map position
UPDATE m SET Name = v.Name, Address = v.Address, Ward = v.Ward, District = v.District, City = v.City,
             Latitude = v.Latitude, Longitude = v.Longitude, UpdatedAt = SYSUTCDATETIME()
FROM MiniHouses m
JOIN (VALUES
    ('32000000-0000-0000-0000-000000000001', N'Nhà trọ Phạm Thái Bường',      N'45 Phạm Thái Bường',     N'Phường 4',     N'TP. Vĩnh Long',   N'Vĩnh Long',         10.2537, 105.9722),
    ('32000000-0000-0000-0000-000000000002', N'Nhà trọ Nguyễn Huệ',           N'73 Nguyễn Huệ',          N'Phường 2',     N'TP. Vĩnh Long',   N'Vĩnh Long',         10.2490, 105.9600),
    ('32000000-0000-0000-0000-000000000003', N'Nhà trọ Ven Sông Cổ Chiên',    N'12 Đường 2 Tháng 9',     N'Phường 1',     N'TP. Vĩnh Long',   N'Vĩnh Long',         10.2563, 105.9771),
    ('32000000-0000-0000-0000-000000000004', N'Nhà trọ Trần Hưng Đạo',        N'210 Trần Hưng Đạo',      N'Mỹ Bình',      N'TP. Long Xuyên',  N'An Giang',          10.3864, 105.4352),
    ('32000000-0000-0000-0000-000000000005', N'Nhà trọ Đại Học An Giang',     N'18 Ung Văn Khiêm',       N'Đông Xuyên',   N'TP. Long Xuyên',  N'An Giang',          10.3718, 105.4325),
    ('32000000-0000-0000-0000-000000000006', N'Nhà trọ Châu Đốc',             N'35 Thủ Khoa Nghĩa',      N'Châu Phú A',   N'TP. Châu Đốc',    N'An Giang',          10.7062, 105.1176),
    ('32000000-0000-0000-0000-000000000007', N'Nhà trọ Nguyễn Trung Trực',    N'120 Nguyễn Trung Trực',  N'Vĩnh Lạc',     N'TP. Rạch Giá',    N'Kiên Giang',        10.0125, 105.0809),
    ('32000000-0000-0000-0000-000000000008', N'Nhà trọ Lấn Biển Rạch Giá',    N'56 Lạc Hồng',            N'Vĩnh Lạc',     N'TP. Rạch Giá',    N'Kiên Giang',        10.0031, 105.0866),
    ('32000000-0000-0000-0000-000000000009', N'Nhà trọ Lê Hồng Phong',        N'88 Lê Hồng Phong',       N'Phường 3',     N'TP. Sóc Trăng',   N'Sóc Trăng',          9.6025, 105.9739),
    ('32000000-0000-0000-0000-00000000000a', N'Nhà trọ Hồ Nước Ngọt',         N'14 Phú Lợi',             N'Phường 2',     N'TP. Sóc Trăng',   N'Sóc Trăng',          9.5994, 105.9701),
    ('32000000-0000-0000-0000-00000000000b', N'Nhà trọ Đại Học Đồng Tháp',    N'25 Phạm Hữu Lầu',        N'Phường 6',     N'TP. Cao Lãnh',    N'Đồng Tháp',         10.4600, 105.6333),
    ('32000000-0000-0000-0000-00000000000c', N'Nhà trọ Sa Đéc',               N'67 Nguyễn Sinh Sắc',     N'Phường 1',     N'TP. Sa Đéc',      N'Đồng Tháp',         10.2919, 105.7600),
    ('32000000-0000-0000-0000-00000000000d', N'Nhà trọ Vị Thanh',             N'30 Trần Hưng Đạo',       N'Phường 5',     N'TP. Vị Thanh',    N'Hậu Giang',          9.7840, 105.4700),
    ('32000000-0000-0000-0000-00000000000e', N'Nhà trọ Đồng Khởi',            N'150 Đồng Khởi',          N'Phú Khương',   N'TP. Bến Tre',     N'Bến Tre',           10.2434, 106.3756),
    ('32000000-0000-0000-0000-00000000000f', N'Nhà trọ Ven Sông Bến Tre',     N'22 Hùng Vương',          N'An Hội',       N'TP. Bến Tre',     N'Bến Tre',           10.2375, 106.3740),
    ('32000000-0000-0000-0000-00000000001f', N'Nhà trọ Thủ Dầu Một',          N'45 Yersin',              N'Phú Cường',    N'TP. Thủ Dầu Một', N'Bình Dương',        10.9804, 106.6519),
    ('32000000-0000-0000-0000-000000000020', N'Nhà trọ Làng Đại Học Dĩ An',   N'12 Trần Hưng Đạo',       N'Đông Hòa',     N'TP. Dĩ An',       N'Bình Dương',        10.9060, 106.7690),
    ('32000000-0000-0000-0000-000000000021', N'Nhà trọ Khu Công Nghiệp Biên Hòa', N'88 Phạm Văn Thuận',  N'Tân Mai',      N'TP. Biên Hòa',    N'Đồng Nai',          10.9574, 106.8427),
    ('32000000-0000-0000-0000-000000000022', N'Nhà trọ Ven Sông Đồng Nai',    N'36 Cách Mạng Tháng 8',   N'Quyết Thắng',  N'TP. Biên Hòa',    N'Đồng Nai',          10.9450, 106.8240),
    ('32000000-0000-0000-0000-000000000023', N'Nhà trọ Bãi Sau Vũng Tàu',     N'102 Thùy Vân',           N'Thắng Tam',    N'TP. Vũng Tàu',    N'Bà Rịa - Vũng Tàu', 10.3460, 107.0843)
) AS v (Id, Name, Address, Ward, District, City, Latitude, Longitude) ON m.Id = CAST(v.Id AS UNIQUEIDENTIFIER);
GO

-- ---------------------------------------------------------------- Owners of those houses live where they rent out
UPDATE p SET Address = CONCAT(m.District, N', ', m.City), UpdatedAt = SYSUTCDATETIME()
FROM UserProfiles p
JOIN MiniHouses m ON m.OwnerId = p.UserId
WHERE m.Id IN (
    '32000000-0000-0000-0000-000000000001', '32000000-0000-0000-0000-000000000002', '32000000-0000-0000-0000-000000000003',
    '32000000-0000-0000-0000-000000000004', '32000000-0000-0000-0000-000000000005', '32000000-0000-0000-0000-000000000006',
    '32000000-0000-0000-0000-000000000007', '32000000-0000-0000-0000-000000000008', '32000000-0000-0000-0000-000000000009',
    '32000000-0000-0000-0000-00000000000a', '32000000-0000-0000-0000-00000000000b', '32000000-0000-0000-0000-00000000000c',
    '32000000-0000-0000-0000-00000000000d', '32000000-0000-0000-0000-00000000000e', '32000000-0000-0000-0000-00000000000f',
    '32000000-0000-0000-0000-00000000001f', '32000000-0000-0000-0000-000000000020', '32000000-0000-0000-0000-000000000021',
    '32000000-0000-0000-0000-000000000022', '32000000-0000-0000-0000-000000000023');
GO

-- ---------------------------------------------------------------- Northern / central provinces -> southern ones
-- Applied to the profile address and the resident hometown (both hold just the province name in seed V4).
DECLARE @Provinces TABLE (OldName NVARCHAR(100) PRIMARY KEY, NewName NVARCHAR(100) NOT NULL);
INSERT INTO @Provinces (OldName, NewName) VALUES
    (N'Hà Nội',     N'Cần Thơ'),
    (N'Đà Nẵng',    N'Bình Dương'),
    (N'Bắc Ninh',   N'Kiên Giang'),
    (N'Bình Định',  N'An Giang'),
    (N'Hà Tĩnh',    N'Sóc Trăng'),
    (N'Hải Dương',  N'Đồng Tháp'),
    (N'Nam Định',   N'Hậu Giang'),
    (N'Nghệ An',    N'Bạc Liêu'),
    (N'Quảng Nam',  N'Cà Mau'),
    (N'Quảng Ngãi', N'Trà Vinh'),
    (N'Thanh Hóa',  N'Tây Ninh'),
    (N'Thái Bình',  N'Bà Rịa - Vũng Tàu');

UPDATE p SET Address = r.NewName, UpdatedAt = SYSUTCDATETIME()
FROM UserProfiles p JOIN @Provinces r ON p.Address = r.OldName;

UPDATE res SET HometownAddress = r.NewName, UpdatedAt = SYSUTCDATETIME()
FROM Residents res JOIN @Provinces r ON res.HometownAddress = r.OldName;
GO
