-- Seed V5: Vietnamese names for the demo Mini-Houses of seeds V2 and V4 (the UI calls them "nhà trọ"). DEMO ONLY.
-- Seeds V1-V4 are not edited: the runner rejects a script whose checksum changed after it was applied, so the
-- names are corrected here and every existing local database picks them up on the next start.

UPDATE m SET Name = v.Name, UpdatedAt = SYSUTCDATETIME()
FROM MiniHouses m
JOIN (VALUES
    ('30000000-0000-0000-0000-000000000001', N'Nhà trọ Ven Sông Ninh Kiều'),
    ('30000000-0000-0000-0000-000000000002', N'Nhà trọ Sân Vườn Hưng Lợi'),
    ('32000000-0000-0000-0000-000000000001', N'Nhà trọ Duy Tân'),
    ('32000000-0000-0000-0000-000000000002', N'Nhà trọ Xuân Thủy'),
    ('32000000-0000-0000-0000-000000000003', N'Nhà trọ Sân Vườn Trần Thái Tông'),
    ('32000000-0000-0000-0000-000000000004', N'Nhà trọ Mễ Trì'),
    ('32000000-0000-0000-0000-000000000005', N'Nhà trọ Đình Thôn'),
    ('32000000-0000-0000-0000-000000000006', N'Nhà trọ Hàm Nghi'),
    ('32000000-0000-0000-0000-000000000007', N'Nhà trọ Chùa Bộc'),
    ('32000000-0000-0000-0000-000000000008', N'Nhà trọ Thái Hà'),
    ('32000000-0000-0000-0000-000000000009', N'Nhà trọ Tây Sơn'),
    ('32000000-0000-0000-0000-00000000000a', N'Nhà trọ Kim Mã'),
    ('32000000-0000-0000-0000-00000000000b', N'Nhà trọ Đội Cấn'),
    ('32000000-0000-0000-0000-00000000000c', N'Nhà trọ Nguyễn Trãi'),
    ('32000000-0000-0000-0000-00000000000d', N'Nhà trọ Vũ Tông Phan'),
    ('32000000-0000-0000-0000-00000000000e', N'Nhà trọ Bạch Mai'),
    ('32000000-0000-0000-0000-00000000000f', N'Nhà trọ Minh Khai'),
    ('32000000-0000-0000-0000-000000000010', N'Nhà trọ Điện Biên Phủ Bình Thạnh'),
    ('32000000-0000-0000-0000-000000000011', N'Nhà trọ Sinh Viên Gia Trí'),
    ('32000000-0000-0000-0000-000000000012', N'Nhà trọ Ven Sông Bạch Đằng'),
    ('32000000-0000-0000-0000-000000000013', N'Nhà trọ Đinh Tiên Hoàng'),
    ('32000000-0000-0000-0000-000000000014', N'Nhà trọ Nguyễn Thị Minh Khai'),
    ('32000000-0000-0000-0000-000000000015', N'Nhà trọ Sân Vườn Nam Sài Gòn'),
    ('32000000-0000-0000-0000-000000000016', N'Nhà trọ Lâm Văn Bền'),
    ('32000000-0000-0000-0000-000000000017', N'Nhà trọ Huỳnh Tấn Phát'),
    ('32000000-0000-0000-0000-000000000018', N'Nhà trọ Làng Đại Học Thủ Đức'),
    ('32000000-0000-0000-0000-000000000019', N'Nhà trọ Sinh Viên Võ Văn Ngân'),
    ('32000000-0000-0000-0000-00000000001a', N'Nhà trọ Lê Văn Việt'),
    ('32000000-0000-0000-0000-00000000001b', N'Nhà trọ Quang Trung'),
    ('32000000-0000-0000-0000-00000000001c', N'Nhà trọ Phan Văn Trị'),
    ('32000000-0000-0000-0000-00000000001d', N'Nhà trọ Cộng Hòa Gần Sân Bay'),
    ('32000000-0000-0000-0000-00000000001e', N'Nhà trọ Hoàng Hoa Thám'),
    ('32000000-0000-0000-0000-00000000001f', N'Nhà trọ Cầu Rồng'),
    ('32000000-0000-0000-0000-000000000020', N'Nhà trọ Nguyễn Văn Linh'),
    ('32000000-0000-0000-0000-000000000021', N'Nhà trọ Mỹ Khê Gần Biển'),
    ('32000000-0000-0000-0000-000000000022', N'Nhà trọ Ngũ Hành Sơn'),
    ('32000000-0000-0000-0000-000000000023', N'Nhà trọ Ven Sông Cẩm Lệ'),
    ('32000000-0000-0000-0000-000000000024', N'Nhà trọ Ninh Kiều'),
    ('32000000-0000-0000-0000-000000000025', N'Nhà trọ Mậu Thân'),
    ('32000000-0000-0000-0000-000000000026', N'Nhà trọ Đại Học Y Dược'),
    ('32000000-0000-0000-0000-000000000027', N'Nhà trọ Ven Sông Cái Răng'),
    ('32000000-0000-0000-0000-000000000028', N'Nhà trọ Bình Thủy')
) AS v (Id, Name) ON m.Id = CAST(v.Id AS UNIQUEIDENTIFIER);
GO

-- The water-cut announcement of seed V2 quotes the old English name.
UPDATE Notifications
SET Content = REPLACE(Content, N'SmartLiving Riverside', N'Nhà trọ Ven Sông Ninh Kiều')
WHERE Content LIKE N'%SmartLiving Riverside%';
GO
