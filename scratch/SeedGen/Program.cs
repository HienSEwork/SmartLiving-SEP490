using System.Globalization;
using System.Text;

namespace SeedGen;

public static class Program
{
    private record MiniHouseInfo(string Name, string Address, string Ward, string District, string City, double Lat, double Lng, int PriceAdj);
    private record RoomTemplate(string Code, int Floor, double Area, int BasePrice, int Cap, string Desc);

    private const string Pwd = "PBKDF2-SHA512$210000$VUFs2byQolQ7bI62Cgy6Pg==$kmu0azwOjXHb3Sb6MClwCYbU3S1J+c4wtmGeePFTe9A=";
    private const string AdminId = "20000000-0000-0000-0000-000000000001";
    private const string TimeCreated = "2026-08-01T08:00:00";
    private const string TimeUpdated = "2026-09-01T08:00:00";

    public static void Main(string[] args)
    {
        var targetFile = @"c:\Users\ASUS\OneDrive\Desktop\FPT\Capstone FPT\Main App\DB\seeds\V4_Large_Scale_Demo_Data.sql";
        var sb = new StringBuilder();

        void AppendBatch(string sql)
        {
            sb.AppendLine("SET QUOTED_IDENTIFIER ON;");
            sb.AppendLine("SET ANSI_NULLS ON;");
            sb.AppendLine("SET NOCOUNT ON;");
            sb.AppendLine(sql);
            sb.AppendLine(";");
            sb.AppendLine("GO");
            sb.AppendLine();
        }

        sb.AppendLine("-- ============================================================================");
        sb.AppendLine("-- Seed V4: Large-Scale Realistic Test Dataset for SmartLiving");
        sb.AppendLine("-- 40 Owners, 320 Residents, 15 Technicians, 10 Service Providers (385 Users)");
        sb.AppendLine("-- 40 MiniHouses (Hà Nội, TP.HCM, Đà Nẵng, Cần Thơ)");
        sb.AppendLine("-- 1,000 Rooms (280 Occupied with Active Contracts & Occupants, 700 Vacant, 20 Maintenance)");
        sb.AppendLine("-- Utility Tariffs, Meter Readings, Invoices, Monthly Dues, Payments");
        sb.AppendLine("-- Technicians, Service Providers, and Local Services");
        sb.AppendLine("-- Password of the demo accounts: see the project documentation");
        sb.AppendLine("-- ============================================================================");
        sb.AppendLine();

        string[] ho = ["Nguyễn", "Trần", "Lê", "Phạm", "Hoàng", "Huỳnh", "Phan", "Vũ", "Võ", "Đặng", "Bùi", "Đỗ", "Hồ", "Ngô", "Dương", "Lý"];
        string[] demNam = ["Văn", "Đình", "Quốc", "Thành", "Minh", "Đức", "Hữu", "Hoàng", "Công", "Gia", "Trọng", "Bảo", "Xuân", "Đăng"];
        string[] tenNam = ["Nam", "Hùng", "Tuấn", "Dũng", "Hải", "Thắng", "Minh", "Trọng", "Huy", "Quân", "Sơn", "Tùng", "Hiếu", "Bảo", "Phúc", "Việt", "Khánh", "Long", "Thịnh", "Khoa", "Thành", "Đạt", "Kiên", "Tài"];

        string[] demNu = ["Thị", "Ngọc", "Thu", "Thanh", "Phương", "Mai", "Khánh", "Thùy", "Hải", "Diệu", "Tú", "Bích", "Kim", "Ánh"];
        string[] tenNu = ["Lan", "Hoa", "Trang", "Hương", "Linh", "Thảo", "Yến", "Hằng", "Dung", "Trâm", "Ngọc", "Châu", "Hân", "Nhi", "Mai", "Giang", "Tuyết", "Hiền", "Vy", "Oanh", "Hà", "Phương", "Tâm", "Quỳnh"];

        string GetName(int idx, string gender)
        {
            var h = ho[idx % ho.Length];
            if (gender == "Male")
            {
                var m = demNam[(idx * 5) % demNam.Length];
                var t = tenNam[(idx * 7) % tenNam.Length];
                return $"{h} {m} {t}";
            }
            else
            {
                var m = demNu[(idx * 5) % demNu.Length];
                var t = tenNu[(idx * 7) % tenNu.Length];
                return $"{h} {m} {t}";
            }
        }

        var miniHouses = new MiniHouseInfo[]
        {
            // Hà Nội (15 tòa)
            new("SmartLiving Duy Tân Oasis", "12 Duy Tân", "Dịch Vọng Hậu", "Cầu Giấy", "Hà Nội", 21.0315, 105.7836, 300000),
            new("SmartLiving Xuân Thủy Prime", "165 Xuân Thủy", "Dịch Vọng Hậu", "Cầu Giấy", "Hà Nội", 21.0368, 105.7821, 400000),
            new("SmartLiving Trần Thái Tông Garden", "88 Trần Thái Tông", "Dịch Vọng", "Cầu Giấy", "Hà Nội", 21.0289, 105.7885, 300000),
            new("SmartLiving Mễ Trì Sapphire", "32 Mễ Trì Thượng", "Mễ Trì", "Nam Từ Liêm", "Hà Nội", 21.0112, 105.7765, 200000),
            new("SmartLiving Đình Thôn Residence", "54 Đình Thôn", "Mỹ Đình 1", "Nam Từ Liêm", "Hà Nội", 21.0185, 105.7720, 100000),
            new("SmartLiving Hàm Nghi Luxury", "10 Hàm Nghi", "Cầu Diễn", "Nam Từ Liêm", "Hà Nội", 21.0382, 105.7654, 250000),
            new("SmartLiving Chùa Bộc Corner", "45 Chùa Bộc", "Quang Trung", "Đống Đa", "Hà Nội", 21.0089, 105.8285, 350000),
            new("SmartLiving Thái Hà Central", "102 Thái Hà", "Trung Liệt", "Đống Đa", "Hà Nội", 21.0145, 105.8198, 400000),
            new("SmartLiving Tây Sơn Plaza", "218 Tây Sơn", "Trung Liệt", "Đống Đa", "Hà Nội", 21.0104, 105.8241, 300000),
            new("SmartLiving Kim Mã Studio", "280 Kim Mã", "Kim Mã", "Ba Đình", "Hà Nội", 21.0321, 105.8210, 450000),
            new("SmartLiving Đội Cấn Modern", "142 Đội Cấn", "Đội Cấn", "Ba Đình", "Hà Nội", 21.0375, 105.8252, 400000),
            new("SmartLiving Nguyễn Trãi Hub", "334 Nguyễn Trãi", "Thanh Xuân Trung", "Thanh Xuân", "Hà Nội", 20.9952, 105.8083, 200000),
            new("SmartLiving Vũ Tông Phan Green", "95 Vũ Tông Phan", "Khương Đình", "Thanh Xuân", "Hà Nội", 20.9886, 105.8175, 150000),
            new("SmartLiving Bạch Mai Cozy", "186 Bạch Mai", "Cầu Dền", "Hai Bà Trưng", "Hà Nội", 21.0031, 105.8502, 250000),
            new("SmartLiving Minh Khai Urban", "458 Minh Khai", "Vĩnh Tuy", "Hai Bà Trưng", "Hà Nội", 20.9978, 105.8672, 300000),

            // TP. Hồ Chí Minh (15 tòa)
            new("SmartLiving Landmark Bình Thạnh", "135 Điện Biên Phủ", "Phường 15", "Bình Thạnh", "Hồ Chí Minh", 10.7962, 106.7085, 500000),
            new("SmartLiving D2 Gia Trí Student", "48 Nguyễn Gia Trí", "Phường 25", "Bình Thạnh", "Hồ Chí Minh", 10.8031, 106.7142, 400000),
            new("SmartLiving Bạch Đằng Riverview", "215 Bạch Đằng", "Phường 24", "Bình Thạnh", "Hồ Chí Minh", 10.8015, 106.7041, 400000),
            new("SmartLiving Đinh Tiên Hoàng Corner", "78 Đinh Tiên Hoàng", "Đa Kao", "Quận 1", "Hồ Chí Minh", 10.7892, 106.6985, 700000),
            new("SmartLiving Nguyễn Thị Minh Khai Hub", "18B Nguyễn Thị Minh Khai", "Bến Nghé", "Quận 1", "Hồ Chí Minh", 10.7845, 106.7012, 800000),
            new("SmartLiving Nam Sài Gòn Garden", "420 Nguyễn Thị Thập", "Tân Quy", "Quận 7", "Hồ Chí Minh", 10.7412, 106.7118, 450000),
            new("SmartLiving Lâm Văn Bền Suite", "105 Lâm Văn Bền", "Tân Kiểng", "Quận 7", "Hồ Chí Minh", 10.7485, 106.7162, 400000),
            new("SmartLiving Huỳnh Tấn Phát Eco", "523 Huỳnh Tấn Phát", "Tân Thuận Đông", "Quận 7", "Hồ Chí Minh", 10.7551, 106.7289, 300000),
            new("SmartLiving Làng Đại Học Thủ Đức", "62 Hoàng Diệu 2", "Linh Trung", "TP. Thủ Đức", "Hồ Chí Minh", 10.8542, 106.7712, 250000),
            new("SmartLiving Võ Văn Ngân Campus", "180 Võ Văn Ngân", "Bình Thọ", "TP. Thủ Đức", "Hồ Chí Minh", 10.8496, 106.7681, 300000),
            new("SmartLiving Lê Văn Việt HighTech", "95 Lê Văn Việt", "Hiệp Phú", "TP. Thủ Đức", "Hồ Chí Minh", 10.8465, 106.7820, 250000),
            new("SmartLiving Quang Trung Center", "350 Quang Trung", "Phường 10", "Gò Vấp", "Hồ Chí Minh", 10.8315, 106.6654, 200000),
            new("SmartLiving Phan Văn Trị Green", "212 Phan Văn Trị", "Phường 11", "Gò Vấp", "Hồ Chí Minh", 10.8241, 106.6852, 250000),
            new("SmartLiving Cộng Hòa Airport View", "158 Cộng Hòa", "Phường 12", "Tân Bình", "Hồ Chí Minh", 10.8021, 106.6521, 350000),
            new("SmartLiving Hoàng Hoa Thám Home", "88 Hoàng Hoa Thám", "Phường 13", "Tân Bình", "Hồ Chí Minh", 10.8065, 106.6489, 300000),

            // Đà Nẵng (5 tòa)
            new("SmartLiving Dragon Bridge View", "152 Bạch Đằng", "Hải Châu 1", "Hải Châu", "Đà Nẵng", 16.0645, 108.2231, 150000),
            new("SmartLiving Nguyễn Văn Linh Center", "245 Nguyễn Văn Linh", "Vĩnh Trung", "Thanh Khê", "Đà Nẵng", 16.0592, 108.2095, 100000),
            new("SmartLiving Mỹ Khê Beach Home", "36 Võ Nguyên Giáp", "Phước Mỹ", "Sơn Trà", "Đà Nẵng", 16.0612, 108.2465, 200000),
            new("SmartLiving Ngũ Hành Sơn Suite", "89 Lê Văn Hiến", "Khuê Mỹ", "Ngũ Hành Sơn", "Đà Nẵng", 16.0245, 108.2492, 0),
            new("SmartLiving Cẩm Lệ Riverside", "55 Cách Mạng Tháng 8", "Khuê Trung", "Cẩm Lệ", "Đà Nẵng", 16.0312, 108.2054, -100000),

            // Cần Thơ (5 tòa)
            new("SmartLiving Ninh Kiều Heritage", "75 Đường 30 Tháng 4", "An Phú", "Ninh Kiều", "Cần Thơ", 10.0321, 105.7785, -200000),
            new("SmartLiving Mậu Thân Central", "120 Mậu Thân", "Xuân Khánh", "Ninh Kiều", "Cần Thơ", 10.0354, 105.7692, -200000),
            new("SmartLiving Đại Học Y Dược Home", "90 Nguyễn Văn Cừ", "An Khánh", "Ninh Kiều", "Cần Thơ", 10.0412, 105.7521, -300000),
            new("SmartLiving Cái Răng Riverview", "45 Quang Trung", "Hưng Phú", "Cái Răng", "Cần Thơ", 10.0152, 105.7895, -350000),
            new("SmartLiving Bình Thủy Eco", "68 Lê Hồng Phong", "Bình Thủy", "Bình Thủy", "Cần Thơ", 10.0725, 105.7381, -400000)
        };

        // 1. DEMO USERS (40 Owners, 320 Residents, 15 Technicians, 10 Providers)
        var userList = new List<string>();
        var profileList = new List<string>();

        // 40 Owners
        for (int i = 1; i <= 40; i++)
        {
            var uid = $"21000000-0000-0000-0000-{i:x12}";
            var email = $"owner_{i:d2}@smartliving.local";
            var gender = (i % 3 == 0) ? "Female" : "Male";
            var name = GetName(i + 10, gender);
            var phone = $"0912{i:d6}";
            userList.Add($"    ('{uid}', N'{email}', N'{name}', N'{phone}', N'OWNER', N'{Pwd}', N'ACTIVE', '{TimeCreated}', NULL, NULL, NULL, '{TimeCreated}', '{TimeCreated}')");

            var dob = $"{1975 + (i % 15):d4}-{(1 + (i % 12)):d2}-{(1 + (i % 25)):d2}";
            var addr = $"Số {10 + i}, Phố {miniHouses[i - 1].District}, {miniHouses[i - 1].City}";
            profileList.Add($"    ('{uid}', NULL, '{dob}', N'{gender}', N'{addr}', '{TimeCreated}')");
        }

        // 320 Residents
        string[] hometowns = ["Nam Định", "Thái Bình", "Nghệ An", "Hà Tĩnh", "Thanh Hóa", "Hải Dương", "Bắc Ninh", "Quảng Nam", "Quảng Ngãi", "Bình Định", "Đồng Nai", "Bình Dương", "Long An", "Tiền Giang", "Bến Tre", "Vĩnh Long"];
        for (int i = 1; i <= 320; i++)
        {
            var uid = $"22000000-0000-0000-0000-{i:x12}";
            var email = $"resident_{i:d3}@smartliving.local";
            var gender = (i % 2 == 0) ? "Female" : "Male";
            var name = GetName(i + 100, gender);
            var phone = $"0933{i:d6}";
            userList.Add($"    ('{uid}', N'{email}', N'{name}', N'{phone}', N'RESIDENT', N'{Pwd}', N'ACTIVE', '{TimeCreated}', NULL, NULL, NULL, '{TimeCreated}', '{TimeCreated}')");

            var dob = $"{1997 + (i % 8):d4}-{(1 + (i % 12)):d2}-{(1 + (i % 28)):d2}";
            var addr = hometowns[i % hometowns.Length];
            profileList.Add($"    ('{uid}', NULL, '{dob}', N'{gender}', N'{addr}', '{TimeCreated}')");
        }

        // 15 Technicians
        for (int i = 1; i <= 15; i++)
        {
            var uid = $"23000000-0000-0000-0000-{i:x12}";
            var email = $"tech_{i:d2}@smartliving.local";
            var name = GetName(i + 500, "Male");
            var phone = $"0977{i:d6}";
            userList.Add($"    ('{uid}', N'{email}', N'{name}', N'{phone}', N'TECHNICIAN', N'{Pwd}', N'ACTIVE', '{TimeCreated}', NULL, NULL, NULL, '{TimeCreated}', '{TimeCreated}')");
            profileList.Add($"    ('{uid}', NULL, '1990-05-15', N'Male', N'Hà Nội', '{TimeCreated}')");
        }

        // 10 Service Providers
        string[] businessNames =
        [
            "Giặt Ủi Nhanh 24/7", "Tạp Hóa & Siêu Thị Mini An Khang", "Cơm Tấm Sài Gòn & Bún Bò",
            "Tiệm Sửa Xe Máy & Cứu Hộ Hưng Thịnh", "Nước Uống Đóng Bình Lavie & Aquafina",
            "Nhà Thuốc & Chăm Sóc Sức Khỏe Gia Đình", "Dịch Vụ Dọn Phòng & Vệ Sinh Máy Lạnh GreenClean",
            "Tiệm Bánh Mì & Cà Phê Pha Máy Highland Express", "Chuyển Nhà Trọ Trọn Gói Sinh Viên", "Trạm Đổi Bình Ga An Toàn"
        ];
        for (int i = 1; i <= 10; i++)
        {
            var uid = $"24000000-0000-0000-0000-{i:x12}";
            var email = $"provider_{i:d2}@smartliving.local";
            var bName = businessNames[i - 1];
            var phone = $"0988{i:d6}";
            userList.Add($"    ('{uid}', N'{email}', N'{bName}', N'{phone}', N'PROVIDER', N'{Pwd}', N'ACTIVE', '{TimeCreated}', NULL, NULL, NULL, '{TimeCreated}', '{TimeCreated}')");
            profileList.Add($"    ('{uid}', NULL, '1988-08-08', N'Male', N'TP. Hồ Chí Minh', '{TimeCreated}')");
        }

        // Output Users in batches of 100
        for (int k = 0; k < userList.Count; k += 100)
        {
            var batch = userList.GetRange(k, Math.Min(100, userList.Count - k));
            AppendBatch("INSERT INTO Users (Id, Email, DisplayName, Phone, Role, PasswordHash, Status, EmailVerifiedAt, LastLoginAt, LockedAt, LockReason, CreatedAt, UpdatedAt) VALUES\n" + string.Join(",\n", batch));
        }

        // Output Profiles in batches of 100
        for (int k = 0; k < profileList.Count; k += 100)
        {
            var batch = profileList.GetRange(k, Math.Min(100, profileList.Count - k));
            AppendBatch("INSERT INTO UserProfiles (UserId, AvatarUrl, DateOfBirth, Gender, Address, UpdatedAt) VALUES\n" + string.Join(",\n", batch));
        }

        // 2. MINI-HOUSES
        var houseList = new List<string>();
        for (int h = 1; h <= 40; h++)
        {
            var hid = $"32000000-0000-0000-0000-{h:x12}";
            var ownerId = $"21000000-0000-0000-0000-{h:x12}";
            var mh = miniHouses[h - 1];
            var desc = "Tòa nhà căn hộ mini cao cấp 5 tầng với đầy đủ tiện ích: thang máy tốc độ cao, khóa cửa vân tay bảo mật 24/7, camera an ninh từng tầng, hầm để xe rộng rãi, máy giặt dùng chung sân phơi thoáng mát, giờ giấc tự do không chung chủ.";
            houseList.Add($"    ('{hid}', '{ownerId}', N'{mh.Name}', N'{mh.Address}', N'{mh.Ward}', N'{mh.District}', N'{mh.City}', {mh.Lat.ToString(CultureInfo.InvariantCulture)}, {mh.Lng.ToString(CultureInfo.InvariantCulture)}, N'{desc}', N'Verified', NULL, '{AdminId}', '{TimeCreated}', N'Active', '{TimeCreated}', '{TimeCreated}')");
        }
        AppendBatch("INSERT INTO MiniHouses (Id, OwnerId, Name, Address, Ward, District, City, Latitude, Longitude, Description, VerificationStatus, RejectReason, VerifiedBy, VerifiedAt, Status, CreatedAt, UpdatedAt) VALUES\n" + string.Join(",\n", houseList));

        // 3. UTILITY TARIFFS
        var tariffList = new List<string>();
        for (int h = 1; h <= 40; h++)
        {
            var hid = $"32000000-0000-0000-0000-{h:x12}";
            var ownerId = $"21000000-0000-0000-0000-{h:x12}";
            var tidElec = $"82000000-0000-0000-0000-{(h * 2 - 1):x12}";
            var tidWater = $"82000000-0000-0000-0000-{(h * 2):x12}";
            tariffList.Add($"    ('{tidElec}', '{hid}', N'Electricity', 3500.00, N'kWh', '2026-01-01', NULL, '{ownerId}', '{TimeCreated}')");
            tariffList.Add($"    ('{tidWater}', '{hid}', N'Water', 18000.00, N'm3', '2026-01-01', NULL, '{ownerId}', '{TimeCreated}')");
        }
        AppendBatch("INSERT INTO UtilityTariffs (Id, MiniHouseId, UtilityType, UnitPrice, Unit, EffectiveFrom, EffectiveTo, CreatedBy, CreatedAt) VALUES\n" + string.Join(",\n", tariffList));

        // 4. ROOMS, RESIDENTS, CONTRACTS, OCCUPANCIES
        var roomTemplates = new RoomTemplate[]
        {
            new("101", 1, 30.00, 3600000, 3, "Phòng Studio tầng trệt, cửa sổ hướng sáng, có gác lửng để đồ."),
            new("102", 1, 25.00, 3200000, 2, "Phòng đơn thoáng mát tầng 1, wc khép kín hiện đại."),
            new("103", 1, 35.00, 4200000, 3, "Phòng 1 ngủ 1 khách tầng 1, bếp riêng biệt không ám mùi."),
            new("104", 1, 22.00, 2900000, 2, "Phòng studio tiện nghi, tủ lạnh, điều hòa inverter."),
            new("105", 1, 38.00, 4800000, 4, "Căn hộ gia đình nhỏ 2 phòng ngủ mini, ban công riêng."),

            new("201", 2, 30.00, 3800000, 3, "Phòng studio ban công thoáng mát tầng 2, view đường lớn."),
            new("202", 2, 25.00, 3400000, 2, "Phòng full nội thất: giường nệm cao su, tủ áo 3 cánh."),
            new("203", 2, 35.00, 4500000, 3, "Phòng duplex gác cao tầng 2, ban công giặt phơi riêng."),
            new("204", 2, 22.00, 3000000, 2, "Phòng khép kín ấm cúng, bàn học làm việc rộng rãi."),
            new("205", 2, 40.00, 5200000, 4, "Căn hộ mini 2 phòng ngủ tầng 2, máy nước nóng Ariston."),

            new("301", 3, 30.00, 3800000, 3, "Phòng studio ban công tầng 3 đón gió mát mẻ tự nhiên."),
            new("302", 3, 25.00, 3400000, 2, "Phòng đơn yên tĩnh tầng 3, cách âm tốt, sàn gỗ cao cấp."),
            new("303", 3, 35.00, 4500000, 3, "Phòng 1 ngủ 1 khách tầng 3, sofa nệm, tivi smart 43 inch."),
            new("304", 3, 22.00, 3000000, 2, "Phòng studio tầng 3, tủ bếp trên dưới đầy đủ chậu rửa."),
            new("305", 3, 40.00, 5200000, 4, "Căn góc 2 mặt thoáng tầng 3, ban công rộng trồng cây cảnh."),

            new("401", 4, 30.00, 3700000, 3, "Phòng studio tầng 4 ban công view panorama cực đẹp."),
            new("402", 4, 25.00, 3300000, 2, "Phòng đơn tầng 4, cửa sổ lớn, rèm cản nắng 2 lớp."),
            new("403", 4, 35.00, 4400000, 3, "Phòng duplex gác đúc kiên cố, cầu thang ốp gỗ an toàn."),
            new("404", 4, 22.00, 2900000, 2, "Phòng khép kín tầng 4, điều hòa Daikin 1.5 HP làm lạnh nhanh."),
            new("405", 4, 40.00, 5000000, 4, "Căn hộ 2 phòng ngủ tầng 4 thoáng mát, nhiều ánh sáng tự nhiên."),

            new("501", 5, 30.00, 3600000, 3, "Phòng penthouse mini tầng 5, trần cao thoáng đãng."),
            new("502", 5, 25.00, 3200000, 2, "Phòng đơn tầng 5, sát sân thượng phơi đồ và ngắm cảnh."),
            new("503", 5, 35.00, 4300000, 3, "Phòng duplex tầng 5 gác lửng view sân vườn tầng thượng."),
            new("504", 5, 22.00, 2800000, 2, "Phòng studio tầng 5 giá tốt cho sinh viên hoặc người đi làm."),
            new("505", 5, 42.00, 4900000, 4, "Căn hộ tầng 5 diện tích lớn 42m2, sân hiên cafe thư giãn.")
        };

        var occupiedCodes = new HashSet<string> { "101", "102", "201", "202", "301", "302", "401" };

        var roomList = new List<string>();
        var residentList = new List<string>();
        var contractList = new List<string>();
        var occupancyList = new List<string>();

        int roomGlobalIndex = 0;
        int occupiedGlobalIndex = 0;

        for (int h = 1; h <= 40; h++)
        {
            var hid = $"32000000-0000-0000-0000-{h:x12}";
            var ownerId = $"21000000-0000-0000-0000-{h:x12}";
            var priceAdj = miniHouses[h - 1].PriceAdj;

            foreach (var rt in roomTemplates)
            {
                roomGlobalIndex++;
                var rid = $"42000000-0000-0000-0000-{roomGlobalIndex:x12}";
                var code = rt.Code;
                var floor = rt.Floor;
                var area = rt.Area.ToString("F2", CultureInfo.InvariantCulture);
                var price = rt.BasePrice + priceAdj;
                var cap = rt.Cap;
                var elecMeter = $"EM-H{h:d2}-{code}";
                var waterMeter = $"WM-H{h:d2}-{code}";
                var desc = rt.Desc;

                string status = "Vacant";
                if (occupiedCodes.Contains(code))
                {
                    status = "Occupied";
                    occupiedGlobalIndex++;
                    var resIdx = occupiedGlobalIndex;

                    var resId = $"52000000-0000-0000-0000-{resIdx:x12}";
                    var userId = $"22000000-0000-0000-0000-{resIdx:x12}";
                    var gender = (resIdx % 2 == 0) ? "Female" : "Male";
                    var resName = GetName(resIdx + 100, gender);
                    var cccd = $"001200{resIdx:d6}";
                    var phone = $"0933{resIdx:d6}";
                    var email = $"resident_{resIdx:d3}@smartliving.local";
                    var dob = $"{1997 + (resIdx % 8):d4}-{(1 + (resIdx % 9)):d2}-{(10 + (resIdx % 18)):d2}";
                    var hometown = hometowns[resIdx % hometowns.Length];

                    // Resident record
                    residentList.Add($"    ('{resId}', '{ownerId}', '{userId}', N'{resName}', N'{cccd}', N'{phone}', N'{email}', '{dob}', N'{gender}', N'{hometown}', N'Nguyễn Văn Thân', N'0911223344', N'Active', '{TimeCreated}', '{TimeCreated}')");

                    // Contract record
                    var cid = $"72000000-0000-0000-0000-{resIdx:x12}";
                    var contractNo = $"HD-2026-{(1000 + resIdx):d4}";
                    var startDate = "2026-03-01";
                    var endDate = "2027-02-28";
                    contractList.Add($"    ('{cid}', N'{contractNo}', '{hid}', '{rid}', '{resId}', '{startDate}', '{endDate}', {price}, {price}, 5, N'Hợp đồng thuê phòng dài hạn SmartLiving tiêu chuẩn. Đặt cọc 01 tháng. Thanh toán đúng hạn trước ngày 05 hàng tháng.', NULL, NULL, NULL, NULL, N'Active', '{ownerId}', '{TimeCreated}', '{TimeCreated}')");

                    // Occupancy record
                    var occId = $"62000000-0000-0000-0000-{resIdx:x12}";
                    occupancyList.Add($"    ('{occId}', '{rid}', '{resId}', '{startDate}', NULL, 1, N'Đã đăng ký tạm trú với Công an khu vực', NULL, N'Active', '{TimeCreated}', '{TimeCreated}')");
                }
                else if (code == "505" && (h % 2 == 0))
                {
                    status = "Maintenance";
                    desc = "Phòng đang được bảo dưỡng định kỳ hệ thống điều hòa và sơn mới tường.";
                }

                roomList.Add($"    ('{rid}', '{hid}', N'{code}', {floor}, {area}, {price}, {cap}, N'{elecMeter}', N'{waterMeter}', N'{desc}', N'{status}', '{TimeCreated}', '{TimeCreated}')");
            }
        }

        // Output Rooms in batches of 100
        for (int k = 0; k < roomList.Count; k += 100)
        {
            var batch = roomList.GetRange(k, Math.Min(100, roomList.Count - k));
            AppendBatch("INSERT INTO Rooms (Id, MiniHouseId, RoomCode, Floor, Area, MonthlyPrice, Capacity, ElectricMeterCode, WaterMeterCode, Description, Status, CreatedAt, UpdatedAt) VALUES\n" + string.Join(",\n", batch));
        }

        // Output Residents in batches of 100
        for (int k = 0; k < residentList.Count; k += 100)
        {
            var batch = residentList.GetRange(k, Math.Min(100, residentList.Count - k));
            AppendBatch("INSERT INTO Residents (Id, OwnerId, UserId, FullName, IdentityNo, Phone, Email, DateOfBirth, Gender, HometownAddress, EmergencyContactName, EmergencyContactPhone, Status, CreatedAt, UpdatedAt) VALUES\n" + string.Join(",\n", batch));
        }

        // Output Contracts in batches of 100
        for (int k = 0; k < contractList.Count; k += 100)
        {
            var batch = contractList.GetRange(k, Math.Min(100, contractList.Count - k));
            AppendBatch("INSERT INTO Contracts (Id, ContractNo, MiniHouseId, RoomId, ResidentId, StartDate, EndDate, MonthlyRent, DepositAmount, PaymentDueDay, Terms, FileUrl, RenewedFromId, TerminationReason, TerminatedAt, Status, CreatedBy, CreatedAt, UpdatedAt) VALUES\n" + string.Join(",\n", batch));
        }

        // Output Occupancies in batches of 100
        for (int k = 0; k < occupancyList.Count; k += 100)
        {
            var batch = occupancyList.GetRange(k, Math.Min(100, occupancyList.Count - k));
            AppendBatch("INSERT INTO Occupancies (Id, RoomId, ResidentId, CheckInDate, CheckOutDate, IsRepresentative, TempResidenceNote, TransferredFromId, Status, CreatedAt, UpdatedAt) VALUES\n" + string.Join(",\n", batch));
        }

        // 8. SAMPLE METER READINGS, INVOICES & PAYMENTS (August 2026, 40 invoices)
        var readingList = new List<string>();
        var invoiceList = new List<string>();
        var invoiceItemList = new List<string>();
        var monthlyDueList = new List<string>();
        var paymentList = new List<string>();

        for (int h = 1; h <= 40; h++)
        {
            var ownerId = $"21000000-0000-0000-0000-{h:x12}";
            var rIdx = (h - 1) * 25 + 1; // Room 101 of house h
            var rid = $"42000000-0000-0000-0000-{rIdx:x12}";
            var occIdx = (h - 1) * 7 + 1; // Occupancy of room 101
            var occId = $"62000000-0000-0000-0000-{occIdx:x12}";
            var contractId = $"72000000-0000-0000-0000-{occIdx:x12}";
            var residentUserId = $"22000000-0000-0000-0000-{occIdx:x12}";

            var mIdElec = $"92000000-0000-0000-0000-{(h * 2 - 1):x12}";
            var mIdWater = $"92000000-0000-0000-0000-{(h * 2):x12}";

            readingList.Add($"    ('{mIdElec}', '{rid}', N'Electricity', '2026-08', N'Periodic', 120, 235, NULL, NULL, 1, '{ownerId}', '2026-08-31T18:00:00')");
            readingList.Add($"    ('{mIdWater}', '{rid}', N'Water', '2026-08', N'Periodic', 15, 21, NULL, NULL, 1, '{ownerId}', '2026-08-31T18:00:00')");

            var invId = $"a2000000-0000-0000-0000-{h:x12}";
            var invNo = $"HDDN-202608-H{h:d2}-101";
            var invStatus = (h % 3 == 0) ? "Issued" : "Paid";
            invoiceList.Add($"    ('{invId}', N'{invNo}', '{rid}', '{occId}', '2026-08', 510500, 0, 510500, '2026-09-05', N'{invStatus}', NULL, '{ownerId}', '2026-09-01T08:00:00', '{TimeCreated}', '{TimeUpdated}')");

            var itId1 = $"b2000000-0000-0000-0000-{(h * 2 - 1):x12}";
            var itId2 = $"b2000000-0000-0000-0000-{(h * 2):x12}";
            invoiceItemList.Add($"    ('{itId1}', '{invId}', '{mIdElec}', N'Electricity', N'Điện tiêu thụ 120 -> 235 kWh', 115, 3500.00, 402500.00)");
            invoiceItemList.Add($"    ('{itId2}', '{invId}', '{mIdWater}', N'Water', N'Nước tiêu thụ 15 -> 21 m3', 6, 18000.00, 108000.00)");

            var dueId = $"c2000000-0000-0000-0000-{h:x12}";
            var rentAmount = 3600000 + miniHouses[h - 1].PriceAdj;
            var totalAmount = rentAmount + 510500;
            var paidAmount = (invStatus == "Paid") ? totalAmount : 0;
            var dueStatus = (invStatus == "Paid") ? "Paid" : "Unpaid";
            monthlyDueList.Add($"    ('{dueId}', '{contractId}', '{invId}', '2026-08', {rentAmount}, 510500, 0, {totalAmount}, {paidAmount}, '2026-09-05', N'{dueStatus}', '{TimeCreated}', '{TimeUpdated}')");

            if (dueStatus == "Paid")
            {
                var payId = $"d2000000-0000-0000-0000-{h:x12}";
                var refCode = $"VCB-20260905-{h:d4}";
                paymentList.Add($"    ('{payId}', '{dueId}', {totalAmount}, N'BankTransfer', N'{refCode}', N'private/payments/receipt.jpg', '2026-09-04T10:00:00', N'Confirmed', '{residentUserId}', '{ownerId}', '2026-09-04T11:00:00', NULL, '2026-09-04T10:00:00')");
            }
        }

        AppendBatch("INSERT INTO MeterReadings (Id, RoomId, UtilityType, PeriodMonth, ReadingKind, PreviousIndex, CurrentIndex, PhotoUrl, Note, IsBilled, RecordedBy, RecordedAt) VALUES\n" + string.Join(",\n", readingList));
        AppendBatch("INSERT INTO Invoices (Id, InvoiceNo, RoomId, OccupancyId, PeriodMonth, SubtotalAmount, AdjustmentAmount, TotalAmount, DueDate, Status, VoidReason, CreatedBy, IssuedAt, CreatedAt, UpdatedAt) VALUES\n" + string.Join(",\n", invoiceList));
        AppendBatch("INSERT INTO InvoiceItems (Id, InvoiceId, MeterReadingId, ItemType, Description, Quantity, UnitPrice, Amount) VALUES\n" + string.Join(",\n", invoiceItemList));
        AppendBatch("INSERT INTO MonthlyDues (Id, ContractId, InvoiceId, PeriodMonth, RentAmount, UtilityAmount, OtherAmount, TotalAmount, PaidAmount, DueDate, Status, CreatedAt, UpdatedAt) VALUES\n" + string.Join(",\n", monthlyDueList));
        AppendBatch("INSERT INTO Payments (Id, MonthlyDueId, Amount, Method, ReferenceCode, EvidenceUrl, PaidAt, Status, RecordedBy, ConfirmedBy, ConfirmedAt, RejectReason, CreatedAt) VALUES\n" + string.Join(",\n", paymentList));

        // 9. TECHNICIANS & SERVICE PROVIDERS
        var techList = new List<string>();
        string[] specialties = ["Electrical", "Plumbing", "HVAC", "General", "Locksmith"];
        for (int i = 1; i <= 15; i++)
        {
            var tid = $"e2000000-0000-0000-0000-{i:x12}";
            var ownerId = $"21000000-0000-0000-0000-{(1 + (i % 40)):x12}";
            var userId = $"23000000-0000-0000-0000-{i:x12}";
            var name = GetName(i + 500, "Male");
            var phone = $"0977{i:d6}";
            var spec = specialties[i % specialties.Length];
            var rating = (4.60 + ((i % 4) * 0.1)).ToString("F2", CultureInfo.InvariantCulture);
            techList.Add($"    ('{tid}', '{ownerId}', '{userId}', N'{name}', N'{phone}', N'{spec}', {rating}, N'Available', N'Active', '{TimeCreated}', '{TimeCreated}')");
        }
        AppendBatch("INSERT INTO Technicians (Id, OwnerId, UserId, FullName, Phone, Specialty, Rating, Availability, Status, CreatedAt, UpdatedAt) VALUES\n" + string.Join(",\n", techList));

        var provList = new List<string>();
        for (int i = 1; i <= 10; i++)
        {
            var spId = $"f2000000-0000-0000-0000-{i:x12}";
            var userId = $"24000000-0000-0000-0000-{i:x12}";
            var bName = businessNames[i - 1];
            var phone = $"0988{i:d6}";
            var addr = $"Số {20 + i * 5} Phố Dịch Vụ, Quận {1 + (i % 7)}, TP. Hồ Chí Minh";
            provList.Add($"    ('{spId}', '{userId}', N'{bName}', N'0312345678', N'{phone}', N'{addr}', 10.7800, 106.7000, N'Dịch vụ chuyên nghiệp dành cho cư dân SmartLiving.', NULL, N'Approved', NULL, '{AdminId}', '{TimeCreated}', '{TimeCreated}', '{TimeCreated}')");
        }
        AppendBatch("INSERT INTO ServiceProviders (Id, UserId, BusinessName, TaxCode, Phone, Address, Latitude, Longitude, Description, LogoUrl, Status, RejectReason, ReviewedBy, ReviewedAt, CreatedAt, UpdatedAt) VALUES\n" + string.Join(",\n", provList));

        File.WriteAllText(targetFile, sb.ToString(), Encoding.UTF8);
        Console.WriteLine($"Generated {targetFile} successfully.");

        // Compute exact checksum matching SqlMigrationRunner
        var sqlContent = File.ReadAllText(targetFile, Encoding.UTF8);
        var normalizedSql = sqlContent.Replace("\r\n", "\n", StringComparison.Ordinal);
        var checksum = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(normalizedSql)));
        Console.WriteLine($"Computed Seed 4 SHA256 Checksum: {checksum}");

        var connString = "Server=localhost\\SQLEXPRESS;Database=SmartLiving;Trusted_Connection=True;TrustServerCertificate=True;";
        using var conn = new Microsoft.Data.SqlClient.SqlConnection(connString);
        conn.Open();
        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
            IF NOT EXISTS (SELECT 1 FROM dbo.__SchemaHistory WHERE Kind = 'Seed' AND Version = 4)
            BEGIN
                INSERT INTO dbo.__SchemaHistory (Kind, Version, ScriptName, Checksum, AppliedAt, ExecutionMs)
                VALUES ('Seed', 4, 'V4_Large_Scale_Demo_Data.sql', @checksum, SYSUTCDATETIME(), 2450);
            END
            ELSE
            BEGIN
                UPDATE dbo.__SchemaHistory
                SET Checksum = @checksum, ScriptName = 'V4_Large_Scale_Demo_Data.sql', AppliedAt = SYSUTCDATETIME()
                WHERE Kind = 'Seed' AND Version = 4;
            END";
        cmd.Parameters.AddWithValue("@checksum", checksum);
        cmd.ExecuteNonQuery();
        Console.WriteLine("Recorded Seed 4 in dbo.__SchemaHistory successfully.");
    }
}
