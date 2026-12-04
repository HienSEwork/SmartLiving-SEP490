# Full Generator for V4_Large_Scale_Demo_Data.sql
# SmartLiving Capstone - Large-Scale Realistic Test Dataset

$outputFile = "c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Main App\DB\seeds\V4_Large_Scale_Demo_Data.sql"

$sb = [System.Text.StringBuilder]::new()

[void]$sb.AppendLine("-- ============================================================================")
[void]$sb.AppendLine("-- Seed V4: Large-Scale Realistic Test Dataset for SmartLiving")
[void]$sb.AppendLine("-- 40 Owners, 320 Residents, 15 Technicians, 10 Service Providers (385 Users)")
[void]$sb.AppendLine("-- 40 MiniHouses (Hà Nội, TP.HCM, Đà Nẵng, Cần Thơ)")
[void]$sb.AppendLine("-- 1,000 Rooms (280 Occupied with Active Contracts & Occupants, 700 Vacant, 20 Maintenance)")
[void]$sb.AppendLine("-- Utility Tariffs, Meter Readings, Invoices, Monthly Dues, Payments")
[void]$sb.AppendLine("-- Technicians, Service Providers, and Local Services")
[void]$sb.AppendLine("-- Password of the demo accounts: see the project documentation")
[void]$sb.AppendLine("-- ============================================================================")
[void]$sb.AppendLine("")
[void]$sb.AppendLine("SET NOCOUNT ON;")
[void]$sb.AppendLine("DECLARE @pwd NVARCHAR(255) = N'PBKDF2-SHA512$210000$VUFs2byQolQ7bI62Cgy6Pg==$kmu0azwOjXHb3Sb6MClwCYbU3S1J+c4wtmGeePFTe9A=';")
[void]$sb.AppendLine("DECLARE @adminId UNIQUEIDENTIFIER = '20000000-0000-0000-0000-000000000001';")
[void]$sb.AppendLine("DECLARE @t DATETIME2 = '2026-08-01T08:00:00';")
[void]$sb.AppendLine("DECLARE @now DATETIME2 = '2026-09-01T08:00:00';")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

# Realistic Names Data Pools
$ho = @('Nguyễn', 'Trần', 'Lê', 'Phạm', 'Hoàng', 'Huỳnh', 'Phan', 'Vũ', 'Võ', 'Đặng', 'Bùi', 'Đỗ', 'Hồ', 'Ngô', 'Dương', 'Lý')
$demNam = @('Văn', 'Đình', 'Quốc', 'Thành', 'Minh', 'Đức', 'Hữu', 'Hoàng', 'Công', 'Gia', 'Trọng', 'Bảo', 'Xuân', 'Đăng')
$tenNam = @('Nam', 'Hùng', 'Tuấn', 'Dũng', 'Hải', 'Thắng', 'Minh', 'Trọng', 'Huy', 'Quân', 'Sơn', 'Tùng', 'Hiếu', 'Bảo', 'Phúc', 'Việt', 'Khánh', 'Long', 'Thịnh', 'Khoa', 'Thành', 'Đạt', 'Kiên', 'Tài')

$demNu = @('Thị', 'Ngọc', 'Thu', 'Thanh', 'Phương', 'Mai', 'Khánh', 'Thùy', 'Hải', 'Diệu', 'Tú', 'Bích', 'Kim', 'Ánh')
$tenNu = @('Lan', 'Hoa', 'Trang', 'Hương', 'Linh', 'Thảo', 'Yến', 'Hằng', 'Dung', 'Trâm', 'Ngọc', 'Châu', 'Hân', 'Nhi', 'Mai', 'Giang', 'Tuyết', 'Hiền', 'Vy', 'Oanh', 'Hà', 'Phương', 'Tâm', 'Quỳnh')

function Get-Name([int]$idx, [string]$gender) {
    $h = $ho[$idx % $ho.Length]
    if ($gender -eq 'Male') {
        $m = $demNam[($idx * 5) % $demNam.Length]
        $t = $tenNam[($idx * 7) % $tenNam.Length]
    } else {
        $m = $demNu[($idx * 5) % $demNu.Length]
        $t = $tenNu[($idx * 7) % $tenNu.Length]
    }
    return "$h $m $t"
}

# 40 Mini-House specifications across 4 major regions
$miniHouseData = @(
    # Hanoi (15 buildings)
    @{ Name="SmartLiving Duy Tân Oasis"; Address="12 Duy Tân"; Ward="Dịch Vọng Hậu"; District="Cầu Giấy"; City="Hà Nội"; Lat=21.0315; Lng=105.7836; PriceAdj=300000 },
    @{ Name="SmartLiving Xuân Thủy Prime"; Address="165 Xuân Thủy"; Ward="Dịch Vọng Hậu"; District="Cầu Giấy"; City="Hà Nội"; Lat=21.0368; Lng=105.7821; PriceAdj=400000 },
    @{ Name="SmartLiving Trần Thái Tông Garden"; Address="88 Trần Thái Tông"; Ward="Dịch Vọng"; District="Cầu Giấy"; City="Hà Nội"; Lat=21.0289; Lng=105.7885; PriceAdj=300000 },
    @{ Name="SmartLiving Mễ Trì Sapphire"; Address="32 Mễ Trì Thượng"; Ward="Mễ Trì"; District="Nam Từ Liêm"; City="Hà Nội"; Lat=21.0112; Lng=105.7765; PriceAdj=200000 },
    @{ Name="SmartLiving Đình Thôn Residence"; Address="54 Đình Thôn"; Ward="Mỹ Đình 1"; District="Nam Từ Liêm"; City="Hà Nội"; Lat=21.0185; Lng=105.7720; PriceAdj=100000 },
    @{ Name="SmartLiving Hàm Nghi Luxury"; Address="10 Hàm Nghi"; Ward="Cầu Diễn"; District="Nam Từ Liêm"; City="Hà Nội"; Lat=21.0382; Lng=105.7654; PriceAdj=250000 },
    @{ Name="SmartLiving Chùa Bộc Corner"; Address="45 Chùa Bộc"; Ward="Quang Trung"; District="Đống Đa"; City="Hà Nội"; Lat=21.0089; Lng=105.8285; PriceAdj=350000 },
    @{ Name="SmartLiving Thái Hà Central"; Address="102 Thái Hà"; Ward="Trung Liệt"; District="Đống Đa"; City="Hà Nội"; Lat=21.0145; Lng=105.8198; PriceAdj=400000 },
    @{ Name="SmartLiving Tây Sơn Plaza"; Address="218 Tây Sơn"; Ward="Trung Liệt"; District="Đống Đa"; City="Hà Nội"; Lat=21.0104; Lng=105.8241; PriceAdj=300000 },
    @{ Name="SmartLiving Kim Mã Studio"; Address="280 Kim Mã"; Ward="Kim Mã"; District="Ba Đình"; City="Hà Nội"; Lat=21.0321; Lng=105.8210; PriceAdj=450000 },
    @{ Name="SmartLiving Đội Cấn Modern"; Address="142 Đội Cấn"; Ward="Đội Cấn"; District="Ba Đình"; City="Hà Nội"; Lat=21.0375; Lng=105.8252; PriceAdj=400000 },
    @{ Name="SmartLiving Nguyễn Trãi Hub"; Address="334 Nguyễn Trãi"; Ward="Thanh Xuân Trung"; District="Thanh Xuân"; City="Hà Nội"; Lat=20.9952; Lng=105.8083; PriceAdj=200000 },
    @{ Name="SmartLiving Vũ Tông Phan Green"; Address="95 Vũ Tông Phan"; Ward="Khương Đình"; District="Thanh Xuân"; City="Hà Nội"; Lat=20.9886; Lng=105.8175; PriceAdj=150000 },
    @{ Name="SmartLiving Bạch Mai Cozy"; Address="186 Bạch Mai"; Ward="Cầu Dền"; District="Hai Bà Trưng"; City="Hà Nội"; Lat=21.0031; Lng=105.8502; PriceAdj=250000 },
    @{ Name="SmartLiving Minh Khai Urban"; Address="458 Minh Khai"; Ward="Vĩnh Tuy"; District="Hai Bà Trưng"; City="Hà Nội"; Lat=20.9978; Lng=105.8672; PriceAdj=300000 },

    # TP. Hồ Chí Minh (15 buildings)
    @{ Name="SmartLiving Landmark Bình Thạnh"; Address="135 Điện Biên Phủ"; Ward="Phường 15"; District="Bình Thạnh"; City="Hồ Chí Minh"; Lat=10.7962; Lng=106.7085; PriceAdj=500000 },
    @{ Name="SmartLiving D2 Gia Trí Student"; Address="48 Nguyễn Gia Trí"; Ward="Phường 25"; District="Bình Thạnh"; City="Hồ Chí Minh"; Lat=10.8031; Lng=106.7142; PriceAdj=400000 },
    @{ Name="SmartLiving Bạch Đằng Riverview"; Address="215 Bạch Đằng"; Ward="Phường 24"; District="Bình Thạnh"; City="Hồ Chí Minh"; Lat=10.8015; Lng=106.7041; PriceAdj=400000 },
    @{ Name="SmartLiving Đinh Tiên Hoàng Corner"; Address="78 Đinh Tiên Hoàng"; Ward="Đa Kao"; District="Quận 1"; City="Hồ Chí Minh"; Lat=10.7892; Lng=106.6985; PriceAdj=700000 },
    @{ Name="SmartLiving Nguyễn Thị Minh Khai Hub"; Address="18B Nguyễn Thị Minh Khai"; Ward="Bến Nghé"; District="Quận 1"; City="Hồ Chí Minh"; Lat=10.7845; Lng=106.7012; PriceAdj=800000 },
    @{ Name="SmartLiving Nam Sài Gòn Garden"; Address="420 Nguyễn Thị Thập"; Ward="Tân Quy"; District="Quận 7"; City="Hồ Chí Minh"; Lat=10.7412; Lng=106.7118; PriceAdj=450000 },
    @{ Name="SmartLiving Lâm Văn Bền Suite"; Address="105 Lâm Văn Bền"; Ward="Tân Kiểng"; District="Quận 7"; City="Hồ Chí Minh"; Lat=10.7485; Lng=106.7162; PriceAdj=400000 },
    @{ Name="SmartLiving Huỳnh Tấn Phát Eco"; Address="523 Huỳnh Tấn Phát"; Ward="Tân Thuận Đông"; District="Quận 7"; City="Hồ Chí Minh"; Lat=10.7551; Lng=106.7289; PriceAdj=300000 },
    @{ Name="SmartLiving Làng Đại Học Thủ Đức"; Address="62 Hoàng Diệu 2"; Ward="Linh Trung"; District="TP. Thủ Đức"; City="Hồ Chí Minh"; Lat=10.8542; Lng=106.7712; PriceAdj=250000 },
    @{ Name="SmartLiving Võ Văn Ngân Campus"; Address="180 Võ Văn Ngân"; Ward="Bình Thọ"; District="TP. Thủ Đức"; City="Hồ Chí Minh"; Lat=10.8496; Lng=106.7681; PriceAdj=300000 },
    @{ Name="SmartLiving Lê Văn Việt HighTech"; Address="95 Lê Văn Việt"; Ward="Hiệp Phú"; District="TP. Thủ Đức"; City="Hồ Chí Minh"; Lat=10.8465; Lng=106.7820; PriceAdj=250000 },
    @{ Name="SmartLiving Quang Trung Center"; Address="350 Quang Trung"; Ward="Phường 10"; District="Gò Vấp"; City="Hồ Chí Minh"; Lat=10.8315; Lng=106.6654; PriceAdj=200000 },
    @{ Name="SmartLiving Phan Văn Trị Green"; Address="212 Phan Văn Trị"; Ward="Phường 11"; District="Gò Vấp"; City="Hồ Chí Minh"; Lat=10.8241; Lng=106.6852; PriceAdj=250000 },
    @{ Name="SmartLiving Cộng Hòa Airport View"; Address="158 Cộng Hòa"; Ward="Phường 12"; District="Tân Bình"; City="Hồ Chí Minh"; Lat=10.8021; Lng=106.6521; PriceAdj=350000 },
    @{ Name="SmartLiving Hoàng Hoa Thám Home"; Address="88 Hoàng Hoa Thám"; Ward="Phường 13"; District="Tân Bình"; City="Hồ Chí Minh"; Lat=10.8065; Lng=106.6489; PriceAdj=300000 },

    # Đà Nẵng (5 buildings)
    @{ Name="SmartLiving Dragon Bridge View"; Address="152 Bạch Đằng"; Ward="Hải Châu 1"; District="Hải Châu"; City="Đà Nẵng"; Lat=16.0645; Lng=108.2231; PriceAdj=150000 },
    @{ Name="SmartLiving Nguyễn Văn Linh Center"; Address="245 Nguyễn Văn Linh"; Ward="Vĩnh Trung"; District="Thanh Khê"; City="Đà Nẵng"; Lat=16.0592; Lng=108.2095; PriceAdj=100000 },
    @{ Name="SmartLiving Mỹ Khê Beach Home"; Address="36 Võ Nguyên Giáp"; Ward="Phước Mỹ"; District="Sơn Trà"; City="Đà Nẵng"; Lat=16.0612; Lng=108.2465; PriceAdj=200000 },
    @{ Name="SmartLiving Ngũ Hành Sơn Suite"; Address="89 Lê Văn Hiến"; Ward="Khuê Mỹ"; District="Ngũ Hành Sơn"; City="Đà Nẵng"; Lat=16.0245; Lng=108.2492; PriceAdj=0 },
    @{ Name="SmartLiving Cẩm Lệ Riverside"; Address="55 Cách Mạng Tháng 8"; Ward="Khuê Trung"; District="Cẩm Lệ"; City="Đà Nẵng"; Lat=16.0312; Lng=108.2054; PriceAdj=-100000 },

    # Cần Thơ (5 buildings)
    @{ Name="SmartLiving Ninh Kiều Heritage"; Address="75 Đường 30 Tháng 4"; Ward="An Phú"; District="Ninh Kiều"; City="Cần Thơ"; Lat=10.0321; Lng=105.7785; PriceAdj=-200000 },
    @{ Name="SmartLiving Mậu Thân Central"; Address="120 Mậu Thân"; Ward="Xuân Khánh"; District="Ninh Kiều"; City="Cần Thơ"; Lat=10.0354; Lng=105.7692; PriceAdj=-200000 },
    @{ Name="SmartLiving Đại Học Y Dược Home"; Address="90 Nguyễn Văn Cừ"; Ward="An Khánh"; District="Ninh Kiều"; City="Cần Thơ"; Lat=10.0412; Lng=105.7521; PriceAdj=-300000 },
    @{ Name="SmartLiving Cái Răng Riverview"; Address="45 Quang Trung"; Ward="Hưng Phú"; District="Cái Răng"; City="Cần Thơ"; Lat=10.0152; Lng=105.7895; PriceAdj=-350000 },
    @{ Name="SmartLiving Bình Thủy Eco"; Address="68 Lê Hồng Phong"; Ward="Bình Thủy"; District="Bình Thủy"; City="Cần Thơ"; Lat=10.0725; Lng=105.7381; PriceAdj=-400000 }
)

# 1. GENERATE USERS & PROFILES
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("-- 1. DEMO USERS (40 Owners, 320 Residents, 15 Technicians, 10 Providers)")
[void]$sb.AppendLine("-- ----------------------------------------------------------------")

# 40 Owners
[void]$sb.AppendLine("INSERT INTO Users (Id, Email, DisplayName, Phone, Role, PasswordHash, Status, EmailVerifiedAt, LastLoginAt, LockedAt, LockReason, CreatedAt, UpdatedAt)")
[void]$sb.AppendLine("VALUES")
$userValues = [System.Collections.Generic.List[string]]::new()
$profileValues = [System.Collections.Generic.List[string]]::new()

for ($i = 1; $i -le 40; $i++) {
    $uid = ("21000000-0000-0000-0000-{0:x12}" -f $i)
    $email = ("owner_{0:d2}@smartliving.local" -f $i)
    $gender = if ($i % 3 -eq 0) { "Female" } else { "Male" }
    $name = Get-Name -idx ($i + 10) -gender $gender
    $phone = ("0912{0:d6}" -f $i)
    $userValues.Add("    ('$uid', N'$email', N'$name', N'$phone', N'OWNER', @pwd, N'ACTIVE', @t, NULL, NULL, NULL, @t, @t)")

    $dobYear = 1975 + ($i % 15)
    $dobMonth = 1 + ($i % 12)
    $dobDay = 1 + ($i % 25)
    $dob = ("{0:d4}-{1:d2}-{2:d2}" -f $dobYear, $dobMonth, $dobDay)
    $addr = ("Số {0}, Phố {1}, {2}" -f (10 + $i), $miniHouseData[$i - 1].District, $miniHouseData[$i - 1].City)
    $profileValues.Add("    ('$uid', NULL, '$dob', N'$gender', N'$addr', @t)")
}
[void]$sb.AppendLine(($userValues -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

# 320 Residents
[void]$sb.AppendLine("INSERT INTO Users (Id, Email, DisplayName, Phone, Role, PasswordHash, Status, EmailVerifiedAt, LastLoginAt, LockedAt, LockReason, CreatedAt, UpdatedAt)")
[void]$sb.AppendLine("VALUES")
$resUserValues = [System.Collections.Generic.List[string]]::new()
for ($i = 1; $i -le 320; $i++) {
    $uid = ("22000000-0000-0000-0000-{0:x12}" -f $i)
    $email = ("resident_{0:d3}@smartliving.local" -f $i)
    $gender = if ($i % 2 -eq 0) { "Female" } else { "Male" }
    $name = Get-Name -idx ($i + 100) -gender $gender
    $phone = ("0933{0:d6}" -f $i)
    $resUserValues.Add("    ('$uid', N'$email', N'$name', N'$phone', N'RESIDENT', @pwd, N'ACTIVE', @t, NULL, NULL, NULL, @t, @t)")

    $dobYear = 1997 + ($i % 8)
    $dobMonth = 1 + ($i % 12)
    $dobDay = 1 + ($i % 28)
    $dob = ("{0:d4}-{1:d2}-{2:d2}" -f $dobYear, $dobMonth, $dobDay)
    $hometowns = @('Nam Định', 'Thái Bình', 'Nghệ An', 'Hà Tĩnh', 'Thanh Hóa', 'Hải Dương', 'Bắc Ninh', 'Quảng Nam', 'Quảng Ngãi', 'Bình Định', 'Đồng Nai', 'Bình Dương', 'Long An', 'Tiền Giang', 'Bến Tre', 'Vĩnh Long')
    $addr = $hometowns[$i % $hometowns.Length]
    $profileValues.Add("    ('$uid', NULL, '$dob', N'$gender', N'$addr', @t)")

    if ($resUserValues.Count -eq 100 -or $i -eq 320) {
        [void]$sb.AppendLine(($resUserValues -join ",`n"))
        [void]$sb.AppendLine(";")
        [void]$sb.AppendLine("GO")
        [void]$sb.AppendLine("")
        $resUserValues.Clear()
        if ($i -lt 320) {
            [void]$sb.AppendLine("INSERT INTO Users (Id, Email, DisplayName, Phone, Role, PasswordHash, Status, EmailVerifiedAt, LastLoginAt, LockedAt, LockReason, CreatedAt, UpdatedAt) VALUES")
        }
    }
}

# 15 Technicians
[void]$sb.AppendLine("INSERT INTO Users (Id, Email, DisplayName, Phone, Role, PasswordHash, Status, EmailVerifiedAt, LastLoginAt, LockedAt, LockReason, CreatedAt, UpdatedAt)")
[void]$sb.AppendLine("VALUES")
$techUserValues = [System.Collections.Generic.List[string]]::new()
for ($i = 1; $i -le 15; $i++) {
    $uid = ("23000000-0000-0000-0000-{0:x12}" -f $i)
    $email = ("tech_{0:d2}@smartliving.local" -f $i)
    $name = Get-Name -idx ($i + 500) -gender "Male"
    $phone = ("0977{0:d6}" -f $i)
    $techUserValues.Add("    ('$uid', N'$email', N'$name', N'$phone', N'TECHNICIAN', @pwd, N'ACTIVE', @t, NULL, NULL, NULL, @t, @t)")
    $profileValues.Add("    ('$uid', NULL, '1990-05-15', N'Male', N'Hà Nội', @t)")
}
[void]$sb.AppendLine(($techUserValues -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

# 10 Service Providers
[void]$sb.AppendLine("INSERT INTO Users (Id, Email, DisplayName, Phone, Role, PasswordHash, Status, EmailVerifiedAt, LastLoginAt, LockedAt, LockReason, CreatedAt, UpdatedAt)")
[void]$sb.AppendLine("VALUES")
$provUserValues = [System.Collections.Generic.List[string]]::new()
$businessNames = @(
    'Giặt Ủi Nhanh 24/7', 'Tạp Hóa & Siêu Thị Mini An Khang', 'Cơm Tấm Sài Gòn & Bún Bò',
    'Tiệm Sửa Xe Máy & Cứu Hộ Hưng Thịnh', 'Nước Uống Đóng Bình Lavie & Aquafina',
    'Nhà Thuốc & Chăm Sóc Sức Khỏe Gia Đình', 'Dịch Vụ Dọn Phòng & Vệ Sinh Máy Lạnh GreenClean',
    'Tiệm Bánh Mì & Cà Phê Pha Máy Highland Express', 'Chuyển Nhà Trọ Trọn Gói Sinh Viên', 'Trạm Đổi Bình Ga An Toàn'
)
for ($i = 1; $i -le 10; $i++) {
    $uid = ("24000000-0000-0000-0000-{0:x12}" -f $i)
    $email = ("provider_{0:d2}@smartliving.local" -f $i)
    $bName = $businessNames[$i - 1]
    $phone = ("0988{0:d6}" -f $i)
    $provUserValues.Add("    ('$uid', N'$email', N'$bName', N'$phone', N'PROVIDER', @pwd, N'ACTIVE', @t, NULL, NULL, NULL, @t, @t)")
    $profileValues.Add("    ('$uid', NULL, '1988-08-08', N'Male', N'TP. Hồ Chí Minh', @t)")
}
[void]$sb.AppendLine(($provUserValues -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

# Insert UserProfiles in batches of 100
[void]$sb.AppendLine("-- User Profiles")
for ($k = 0; $k -lt $profileValues.Count; $k += 100) {
    $batch = $profileValues.GetRange($k, [Math]::Min(100, $profileValues.Count - $k))
    [void]$sb.AppendLine("INSERT INTO UserProfiles (UserId, AvatarUrl, DateOfBirth, Gender, Address, UpdatedAt) VALUES")
    [void]$sb.AppendLine(($batch -join ",`n"))
    [void]$sb.AppendLine(";")
    [void]$sb.AppendLine("GO")
    [void]$sb.AppendLine("")
}

# 2. GENERATE 40 MINI HOUSES
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("-- 2. 40 MINI-HOUSES (1 Per Owner, Verified & Active)")
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("INSERT INTO MiniHouses (Id, OwnerId, Name, Address, Ward, District, City, Latitude, Longitude, Description, VerificationStatus, RejectReason, VerifiedBy, VerifiedAt, Status, CreatedAt, UpdatedAt)")
[void]$sb.AppendLine("VALUES")
$houseValues = [System.Collections.Generic.List[string]]::new()
for ($h = 1; $h -le 40; $h++) {
    $hid = ("32000000-0000-0000-0000-{0:x12}" -f $h)
    $ownerId = ("21000000-0000-0000-0000-{0:x12}" -f $h)
    $mh = $miniHouseData[$h - 1]
    $name = $mh.Name
    $addr = $mh.Address
    $ward = $mh.Ward
    $dist = $mh.District
    $city = $mh.City
    $lat = $mh.Lat
    $lng = $mh.Lng
    $desc = "Tòa nhà căn hộ mini cao cấp 5 tầng với đầy đủ tiện ích: thang máy tốc độ cao, khóa cửa vân tay bảo mật 24/7, camera an ninh từng tầng, hầm để xe rộng rãi, máy giặt dùng chung sân phơi thoáng mát, giờ giấc tự do không chung chủ."
    $houseValues.Add("    ('$hid', '$ownerId', N'$name', N'$addr', N'$ward', N'$dist', N'$city', $lat, $lng, N'$desc', N'Verified', NULL, @adminId, @t, N'Active', @t, @t)")
}
[void]$sb.AppendLine(($houseValues -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

# 3. UTILITY TARIFFS FOR ALL 40 MINI HOUSES
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("-- 3. UTILITY TARIFFS (Electricity & Water for 40 MiniHouses)")
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("INSERT INTO UtilityTariffs (Id, MiniHouseId, UtilityType, UnitPrice, Unit, EffectiveFrom, EffectiveTo, CreatedBy, CreatedAt)")
[void]$sb.AppendLine("VALUES")
$tariffValues = [System.Collections.Generic.List[string]]::new()
for ($h = 1; $h -le 40; $h++) {
    $hid = ("32000000-0000-0000-0000-{0:x12}" -f $h)
    $ownerId = ("21000000-0000-0000-0000-{0:x12}" -f $h)
    $tidElec = ("82000000-0000-0000-0000-{0:x12}" -f ($h * 2 - 1))
    $tidWater = ("82000000-0000-0000-0000-{0:x12}" -f ($h * 2))
    $tariffValues.Add("    ('$tidElec', '$hid', N'Electricity', 3500.00, N'kWh', '2026-01-01', NULL, '$ownerId', @t)")
    $tariffValues.Add("    ('$tidWater', '$hid', N'Water', 18000.00, N'm3', '2026-01-01', NULL, '$ownerId', @t)")
}
[void]$sb.AppendLine(($tariffValues -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

# 4. GENERATE 1,000 ROOMS, 280 RESIDENTS, 280 CONTRACTS, 280 OCCUPANCIES
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("-- 4. 1,000 ROOMS (25 rooms/house x 40 houses)")
[void]$sb.AppendLine("-- 280 Occupied, 700 Vacant, 20 Maintenance")
[void]$sb.AppendLine("-- ----------------------------------------------------------------")

$roomTemplates = @(
    @{ Code="101"; Floor=1; Area=30.00; BasePrice=3600000; Cap=3; Desc="Phòng Studio tầng trệt, cửa sổ hướng sáng, có gác lửng để đồ." },
    @{ Code="102"; Floor=1; Area=25.00; BasePrice=3200000; Cap=2; Desc="Phòng đơn thoáng mát tầng 1, wc khép kín hiện đại." },
    @{ Code="103"; Floor=1; Area=35.00; BasePrice=4200000; Cap=3; Desc="Phòng 1 ngủ 1 khách tầng 1, bếp riêng biệt không ám mùi." },
    @{ Code="104"; Floor=1; Area=22.00; BasePrice=2900000; Cap=2; Desc="Phòng studio tiện nghi, tủ lạnh, điều hòa inverter." },
    @{ Code="105"; Floor=1; Area=38.00; BasePrice=4800000; Cap=4; Desc="Căn hộ gia đình nhỏ 2 phòng ngủ mini, ban công riêng." },

    @{ Code="201"; Floor=2; Area=30.00; BasePrice=3800000; Cap=3; Desc="Phòng studio ban công thoáng mát tầng 2, view đường lớn." },
    @{ Code="202"; Floor=2; Area=25.00; BasePrice=3400000; Cap=2; Desc="Phòng full nội thất: giường nệm cao su, tủ áo 3 cánh." },
    @{ Code="203"; Floor=2; Area=35.00; BasePrice=4500000; Cap=3; Desc="Phòng duplex gác cao tầng 2, ban công giặt phơi riêng." },
    @{ Code="204"; Floor=2; Area=22.00; BasePrice=3000000; Cap=2; Desc="Phòng khép kín ấm cúng, bàn học làm việc rộng rãi." },
    @{ Code="205"; Floor=2; Area=40.00; BasePrice=5200000; Cap=4; Desc="Căn hộ mini 2 phòng ngủ tầng 2, máy nước nóng Ariston." },

    @{ Code="301"; Floor=3; Area=30.00; BasePrice=3800000; Cap=3; Desc="Phòng studio ban công tầng 3 đón gió mát mẻ tự nhiên." },
    @{ Code="302"; Floor=3; Area=25.00; BasePrice=3400000; Cap=2; Desc="Phòng đơn yên tĩnh tầng 3, cách âm tốt, sàn gỗ cao cấp." },
    @{ Code="303"; Floor=3; Area=35.00; BasePrice=4500000; Cap=3; Desc="Phòng 1 ngủ 1 khách tầng 3, sofa nệm, tivi smart 43 inch." },
    @{ Code="304"; Floor=3; Area=22.00; BasePrice=3000000; Cap=2; Desc="Phòng studio tầng 3, tủ bếp trên dưới đầy đủ chậu rửa." },
    @{ Code="305"; Floor=3; Area=40.00; BasePrice=5200000; Cap=4; Desc="Căn góc 2 mặt thoáng tầng 3, ban công rộng trồng cây cảnh." },

    @{ Code="401"; Floor=4; Area=30.00; BasePrice=3700000; Cap=3; Desc="Phòng studio tầng 4 ban công view panorama cực đẹp." },
    @{ Code="402"; Floor=4; Area=25.00; BasePrice=3300000; Cap=2; Desc="Phòng đơn tầng 4, cửa sổ lớn, rèm cản nắng 2 lớp." },
    @{ Code="403"; Floor=4; Area=35.00; BasePrice=4400000; Cap=3; Desc="Phòng duplex gác đúc kiên cố, cầu thang ốp gỗ an toàn." },
    @{ Code="404"; Floor=4; Area=22.00; BasePrice=2900000; Cap=2; Desc="Phòng khép kín tầng 4, điều hòa Daikin 1.5 HP làm lạnh nhanh." },
    @{ Code="405"; Floor=4; Area=40.00; BasePrice=5000000; Cap=4; Desc="Căn hộ 2 phòng ngủ tầng 4 thoáng mát, nhiều ánh sáng tự nhiên." },

    @{ Code="501"; Floor=5; Area=30.00; BasePrice=3600000; Cap=3; Desc="Phòng penthouse mini tầng 5, trần cao thoáng đãng." },
    @{ Code="502"; Floor=5; Area=25.00; BasePrice=3200000; Cap=2; Desc="Phòng đơn tầng 5, sát sân thượng phơi đồ và ngắm cảnh." },
    @{ Code="503"; Floor=5; Area=35.00; BasePrice=4300000; Cap=3; Desc="Phòng duplex tầng 5 gác lửng view sân vườn tầng thượng." },
    @{ Code="504"; Floor=5; Area=22.00; BasePrice=2800000; Cap=2; Desc="Phòng studio tầng 5 giá tốt cho sinh viên hoặc người đi làm." },
    @{ Code="505"; Floor=5; Area=42.00; BasePrice=4900000; Cap=4; Desc="Căn hộ tầng 5 diện tích lớn 42m2, sân hiên cafe thư giãn." }
)

# Codes of the 7 occupied rooms per house:
$occupiedCodes = @('101', '102', '201', '202', '301', '302', '401')

$allRooms = [System.Collections.Generic.List[string]]::new()
$allResidents = [System.Collections.Generic.List[string]]::new()
$allContracts = [System.Collections.Generic.List[string]]::new()
$allOccupancies = [System.Collections.Generic.List[string]]::new()

$roomGlobalIndex = 0
$occupiedGlobalIndex = 0

for ($h = 1; $h -le 40; $h++) {
    $hid = ("32000000-0000-0000-0000-{0:x12}" -f $h)
    $ownerId = ("21000000-0000-0000-0000-{0:x12}" -f $h)
    $priceAdj = $miniHouseData[$h - 1].PriceAdj

    foreach ($rt in $roomTemplates) {
        $roomGlobalIndex++
        $rid = ("42000000-0000-0000-0000-{0:x12}" -f $roomGlobalIndex)
        $code = $rt.Code
        $floor = $rt.Floor
        $area = $rt.Area
        $price = $rt.BasePrice + $priceAdj
        $cap = $rt.Cap
        $elecMeter = ("EM-H{0:d2}-{1}" -f $h, $code)
        $waterMeter = ("WM-H{0:d2}-{1}" -f $h, $code)
        $desc = $rt.Desc

        # Determine status
        $status = "Vacant"
        if ($occupiedCodes -contains $code) {
            $status = "Occupied"
            $occupiedGlobalIndex++
            $resIdx = $occupiedGlobalIndex # from 1 to 280

            $resId = ("52000000-0000-0000-0000-{0:x12}" -f $resIdx)
            $userId = ("22000000-0000-0000-0000-{0:x12}" -f $resIdx)
            $gender = if ($resIdx % 2 -eq 0) { "Female" } else { "Male" }
            $resName = Get-Name -idx ($resIdx + 100) -gender $gender
            $cccd = ("001200{0:d6}" -f $resIdx)
            $phone = ("0933{0:d6}" -f $resIdx)
            $email = ("resident_{0:d3}@smartliving.local" -f $resIdx)
            $dob = ("199{0}-0{1}-{2:d2}" -f (7 + ($resIdx % 8)), (1 + ($resIdx % 9)), (10 + ($resIdx % 18)))
            $hometown = "Hà Nội"

            # Resident record
            $allResidents.Add("    ('$resId', '$ownerId', '$userId', N'$resName', N'$cccd', N'$phone', N'$email', '$dob', N'$gender', N'$hometown', N'Nguyễn Văn Thân', N'0911223344', N'Active', @t, @t)")

            # Contract record
            $cid = ("72000000-0000-0000-0000-{0:x12}" -f $resIdx)
            $contractNo = ("HD-2026-{0:d4}" -f $resIdx)
            $startDate = "2026-03-01"
            $endDate = "2027-02-28"
            $allContracts.Add("    ('$cid', N'$contractNo', '$hid', '$rid', '$resId', '$startDate', '$endDate', $price, $price, 5, N'Hợp đồng thuê phòng dài hạn SmartLiving tiêu chuẩn. Tiền cọc 01 tháng. Thanh toán đúng hạn trước ngày 05 hàng tháng.', NULL, NULL, NULL, NULL, N'Active', '$ownerId', @t, @t)")

            # Occupancy record
            $occId = ("62000000-0000-0000-0000-{0:x12}" -f $resIdx)
            $allOccupancies.Add("    ('$occId', '$rid', '$resId', '$startDate', NULL, 1, N'Đã đăng ký tạm trú với Công an khu vực', NULL, N'Active', @t, @t)")
        } elseif ($code -eq '505' -and ($h % 2 -eq 0)) {
            $status = "Maintenance"
            $desc = "Phòng đang được bảo dưỡng định kỳ hệ thống điều hòa và sơn mới tường."
        }

        $allRooms.Add("    ('$rid', '$hid', N'$code', $floor, $area, $price, $cap, N'$elecMeter', N'$waterMeter', N'$desc', N'$status', @t, @t)")
    }
}

# Output Rooms in batches of 100
for ($k = 0; $k -lt $allRooms.Count; $k += 100) {
    $batch = $allRooms.GetRange($k, [Math]::Min(100, $allRooms.Count - $k))
    [void]$sb.AppendLine("INSERT INTO Rooms (Id, MiniHouseId, RoomCode, Floor, Area, MonthlyPrice, Capacity, ElectricMeterCode, WaterMeterCode, Description, Status, CreatedAt, UpdatedAt) VALUES")
    [void]$sb.AppendLine(($batch -join ",`n"))
    [void]$sb.AppendLine(";")
    [void]$sb.AppendLine("GO")
    [void]$sb.AppendLine("")
}

# Output Residents in batches of 100
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("-- 5. 280 RESIDENTS (Linked to 280 Real Resident Users)")
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
for ($k = 0; $k -lt $allResidents.Count; $k += 100) {
    $batch = $allResidents.GetRange($k, [Math]::Min(100, $allResidents.Count - $k))
    [void]$sb.AppendLine("INSERT INTO Residents (Id, OwnerId, UserId, FullName, IdentityNo, Phone, Email, DateOfBirth, Gender, HometownAddress, EmergencyContactName, EmergencyContactPhone, Status, CreatedAt, UpdatedAt) VALUES")
    [void]$sb.AppendLine(($batch -join ",`n"))
    [void]$sb.AppendLine(";")
    [void]$sb.AppendLine("GO")
    [void]$sb.AppendLine("")
}

# Output Contracts in batches of 100
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("-- 6. 280 RENTAL CONTRACTS (Active, Valid Dates & Amounts)")
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
for ($k = 0; $k -lt $allContracts.Count; $k += 100) {
    $batch = $allContracts.GetRange($k, [Math]::Min(100, $allContracts.Count - $k))
    [void]$sb.AppendLine("INSERT INTO Contracts (Id, ContractNo, MiniHouseId, RoomId, ResidentId, StartDate, EndDate, MonthlyRent, DepositAmount, PaymentDueDay, Terms, FileUrl, RenewedFromId, TerminationReason, TerminatedAt, Status, CreatedBy, CreatedAt, UpdatedAt) VALUES")
    [void]$sb.AppendLine(($batch -join ",`n"))
    [void]$sb.AppendLine(";")
    [void]$sb.AppendLine("GO")
    [void]$sb.AppendLine("")
}

# Output Occupancies in batches of 100
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("-- 7. 280 OCCUPANCIES (Active, 1 Representative per Occupied Room)")
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
for ($k = 0; $k -lt $allOccupancies.Count; $k += 100) {
    $batch = $allOccupancies.GetRange($k, [Math]::Min(100, $allOccupancies.Count - $k))
    [void]$sb.AppendLine("INSERT INTO Occupancies (Id, RoomId, ResidentId, CheckInDate, CheckOutDate, IsRepresentative, TempResidenceNote, TransferredFromId, Status, CreatedAt, UpdatedAt) VALUES")
    [void]$sb.AppendLine(($batch -join ",`n"))
    [void]$sb.AppendLine(";")
    [void]$sb.AppendLine("GO")
    [void]$sb.AppendLine("")
}

# 8. METER READINGS & INVOICES & PAYMENTS SAMPLE (For room 101 of each house, 40 invoices)
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("-- 8. SAMPLE METER READINGS, INVOICES & PAYMENTS (August 2026)")
[void]$sb.AppendLine("-- ----------------------------------------------------------------")

$allReadings = [System.Collections.Generic.List[string]]::new()
$allInvoices = [System.Collections.Generic.List[string]]::new()
$allInvoiceItems = [System.Collections.Generic.List[string]]::new()
$allMonthlyDues = [System.Collections.Generic.List[string]]::new()
$allPayments = [System.Collections.Generic.List[string]]::new()

for ($h = 1; $h -le 40; $h++) {
    $ownerId = ("21000000-0000-0000-0000-{0:x12}" -f $h)
    # Room 101 global index: ($h - 1) * 25 + 1
    $rIdx = ($h - 1) * 25 + 1
    $rid = ("42000000-0000-0000-0000-{0:x12}" -f $rIdx)
    # Occupancy for room 101 of house h: occupied index is ($h - 1) * 7 + 1
    $occIdx = ($h - 1) * 7 + 1
    $occId = ("62000000-0000-0000-0000-{0:x12}" -f $occIdx)
    $contractId = ("72000000-0000-0000-0000-{0:x12}" -f $occIdx)
    $residentUserId = ("22000000-0000-0000-0000-{0:x12}" -f $occIdx)

    $mIdElec = ("92000000-0000-0000-0000-{0:x12}" -f ($h * 2 - 1))
    $mIdWater = ("92000000-0000-0000-0000-{0:x12}" -f ($h * 2))

    $allReadings.Add("    ('$mIdElec', '$rid', N'Electricity', '2026-08', N'Periodic', 120, 235, NULL, NULL, 1, '$ownerId', '2026-08-31T18:00:00')")
    $allReadings.Add("    ('$mIdWater', '$rid', N'Water', '2026-08', N'Periodic', 15, 21, NULL, NULL, 1, '$ownerId', '2026-08-31T18:00:00')")

    # Electricity: (235 - 120) * 3500 = 115 * 3500 = 402,500
    # Water: (21 - 15) * 18000 = 6 * 18000 = 108,000
    # Subtotal = 510,500
    $invId = ("a2000000-0000-0000-0000-{0:x12}" -f $h)
    $invNo = ("HDDN-202608-H{0:d2}-101" -f $h)
    $invStatus = if ($h % 3 -eq 0) { "Issued" } else { "Paid" }
    $allInvoices.Add("    ('$invId', N'$invNo', '$rid', '$occId', '2026-08', 510500, 0, 510500, '2026-09-05', N'$invStatus', NULL, '$ownerId', '2026-09-01T08:00:00', @t, @now)")

    # InvoiceItems
    $itId1 = ("b2000000-0000-0000-0000-{0:x12}" -f ($h * 2 - 1))
    $itId2 = ("b2000000-0000-0000-0000-{0:x12}" -f ($h * 2))
    $allInvoiceItems.Add("    ('$itId1', '$invId', '$mIdElec', N'Electricity', N'Điện tiêu thụ 120 -> 235 kWh', 115, 3500.00, 402500.00)")
    $allInvoiceItems.Add("    ('$itId2', '$invId', '$mIdWater', N'Water', N'Nước tiêu thụ 15 -> 21 m3', 6, 18000.00, 108000.00)")

    # MonthlyDue
    $dueId = ("c2000000-0000-0000-0000-{0:x12}" -f $h)
    $rentAmount = 3600000 + $miniHouseData[$h - 1].PriceAdj
    $totalAmount = $rentAmount + 510500
    $paidAmount = if ($invStatus -eq "Paid") { $totalAmount } else { 0 }
    $dueStatus = if ($invStatus -eq "Paid") { "Paid" } else { "Unpaid" }
    $allMonthlyDues.Add("    ('$dueId', '$contractId', '$invId', '2026-08', $rentAmount, 510500, 0, $totalAmount, $paidAmount, '2026-09-05', N'$dueStatus', @t, @now)")

    # Payment (if Paid)
    if ($dueStatus -eq "Paid") {
        $payId = ("d2000000-0000-0000-0000-{0:x12}" -f $h)
        $ref = ("VCB-20260905-{0:d4}" -f $h)
        $allPayments.Add("    ('$payId', '$dueId', $totalAmount, N'BankTransfer', N'$ref', N'private/payments/receipt.jpg', '2026-09-04T10:00:00', N'Confirmed', '$residentUserId', '$ownerId', '2026-09-04T11:00:00', NULL, '2026-09-04T10:00:00')")
    }
}

[void]$sb.AppendLine("INSERT INTO MeterReadings (Id, RoomId, UtilityType, PeriodMonth, ReadingKind, PreviousIndex, CurrentIndex, PhotoUrl, Note, IsBilled, RecordedBy, RecordedAt) VALUES")
[void]$sb.AppendLine(($allReadings -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

[void]$sb.AppendLine("INSERT INTO Invoices (Id, InvoiceNo, RoomId, OccupancyId, PeriodMonth, SubtotalAmount, AdjustmentAmount, TotalAmount, DueDate, Status, VoidReason, CreatedBy, IssuedAt, CreatedAt, UpdatedAt) VALUES")
[void]$sb.AppendLine(($allInvoices -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

[void]$sb.AppendLine("INSERT INTO InvoiceItems (Id, InvoiceId, MeterReadingId, ItemType, Description, Quantity, UnitPrice, Amount) VALUES")
[void]$sb.AppendLine(($allInvoiceItems -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

[void]$sb.AppendLine("INSERT INTO MonthlyDues (Id, ContractId, InvoiceId, PeriodMonth, RentAmount, UtilityAmount, OtherAmount, TotalAmount, PaidAmount, DueDate, Status, CreatedAt, UpdatedAt) VALUES")
[void]$sb.AppendLine(($allMonthlyDues -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

[void]$sb.AppendLine("INSERT INTO Payments (Id, MonthlyDueId, Amount, Method, ReferenceCode, EvidenceUrl, PaidAt, Status, RecordedBy, ConfirmedBy, ConfirmedAt, RejectReason, CreatedAt) VALUES")
[void]$sb.AppendLine(($allPayments -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

# 9. TECHNICIANS & SERVICE PROVIDERS
[void]$sb.AppendLine("-- ----------------------------------------------------------------")
[void]$sb.AppendLine("-- 9. TECHNICIANS & SERVICE PROVIDERS")
[void]$sb.AppendLine("-- ----------------------------------------------------------------")

$allTechs = [System.Collections.Generic.List[string]]::new()
$specialties = @('Electrical', 'Plumbing', 'HVAC', 'General', 'Locksmith')
for ($i = 1; $i -le 15; $i++) {
    $tid = ("e2000000-0000-0000-0000-{0:x12}" -f $i)
    $ownerId = ("21000000-0000-0000-0000-{0:x12}" -f (1 + ($i % 40)))
    $userId = ("23000000-0000-0000-0000-{0:x12}" -f $i)
    $name = Get-Name -idx ($i + 500) -gender "Male"
    $phone = ("0977{0:d6}" -f $i)
    $spec = $specialties[$i % $specialties.Length]
    $rating = 4.60 + (($i % 4) * 0.1)
    $allTechs.Add("    ('$tid', '$ownerId', '$userId', N'$name', N'$phone', N'$spec', $rating, N'Available', N'Active', @t, @t)")
}
[void]$sb.AppendLine("INSERT INTO Technicians (Id, OwnerId, UserId, FullName, Phone, Specialty, Rating, Availability, Status, CreatedAt, UpdatedAt) VALUES")
[void]$sb.AppendLine(($allTechs -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

# 10 Service Providers
$allProviders = [System.Collections.Generic.List[string]]::new()
for ($i = 1; $i -le 10; $i++) {
    $spId = ("f2000000-0000-0000-0000-{0:x12}" -f $i)
    $userId = ("24000000-0000-0000-0000-{0:x12}" -f $i)
    $bName = $businessNames[$i - 1]
    $phone = ("0988{0:d6}" -f $i)
    $addr = ("Số {0} Phố Dịch Vụ, Quận {1}, TP. Hồ Chí Minh" -f (20 + $i * 5), (1 + ($i % 7)))
    $allProviders.Add("    ('$spId', '$userId', N'$bName', N'0312345678', N'$phone', N'$addr', 10.7800, 106.7000, N'Dịch vụ chuyên nghiệp dành cho cư dân SmartLiving.', NULL, N'Approved', NULL, @adminId, @t, @t, @t)")
}
[void]$sb.AppendLine("INSERT INTO ServiceProviders (Id, UserId, BusinessName, TaxCode, Phone, Address, Latitude, Longitude, Description, LogoUrl, Status, RejectReason, ReviewedBy, ReviewedAt, CreatedAt, UpdatedAt) VALUES")
[void]$sb.AppendLine(($allProviders -join ",`n"))
[void]$sb.AppendLine(";")
[void]$sb.AppendLine("GO")
[void]$sb.AppendLine("")

[System.IO.File]::WriteAllText($outputFile, $sb.ToString(), [System.Text.Encoding]::UTF8)
Write-Host "Generated $outputFile successfully."
Write-Host "Summary: 40 Owners, 320 Residents, 15 Technicians, 10 Providers (385 Users)"
Write-Host "         40 MiniHouses, 1000 Rooms (280 Occupied, 700 Vacant, 20 Maintenance)"
Write-Host "         280 Contracts, 280 Occupancies, 80 Tariffs, 40 Monthly Invoices & Payments"
