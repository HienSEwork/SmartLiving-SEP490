import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { MaintenanceRequestItem } from "../../domain/entities/maintenance";

const FALLBACK_REQUESTS: MaintenanceRequestItem[] = [
  {
    id: "req-001",
    requestNo: "MR-202610-001",
    roomId: "r104",
    roomCode: "104",
    miniHouseName: "SmartLiving Oasis Da Nang",
    residentName: "Nguyễn Văn An",
    residentPhone: "0905123456",
    category: "HVAC",
    title: "Điều hòa Daikin không phả hơi lạnh, nhấp nháy đèn cam",
    description: "Bật điều hòa khoảng 5 phút thì đèn TIMER chớp nháy và gió thổi chỉ là quạt thường.",
    priority: "HIGH",
    status: "ASSIGNED",
    createdAt: "2026-10-01 10:15:00",
    scheduledTime: "2026-10-02 14:00:00",
    assignedTechnicianId: "tech-01",
    assignedTechnicianName: "Trần Văn Bình (Chuyên gia Điện Lạnh)",
    aiDiagnosis: {
      faultLabel: "Mã lỗi U4 / Lỗi giao tiếp bo mạch dàn nóng",
      confidence: 0.94,
      suggestedFix: "Kiểm tra tín hiệu dây nối giữa dàn lạnh và dàn nóng hoặc thay thế tụ khởi động.",
    },
    costEstimate: 350000,
  },
  {
    id: "req-002",
    requestNo: "MR-202610-002",
    roomId: "r201",
    roomCode: "201",
    miniHouseName: "SmartLiving Oasis Da Nang",
    residentName: "Lê Hoàng Cường",
    residentPhone: "0988345678",
    category: "PLUMBING",
    title: "Vòi sen tắm bị rỉ nước liên tục dưới chân đế",
    description: "Khóa vòi chặt nhưng nước vẫn nhỏ giọt làm ướt sàn vệ sinh cả ngày.",
    priority: "MEDIUM",
    status: "IN_PROGRESS",
    createdAt: "2026-09-30 16:30:00",
    scheduledTime: "2026-10-02 09:30:00",
    assignedTechnicianId: "tech-02",
    assignedTechnicianName: "Nguyễn Hữu Dũng (Cơ điện & Cấp thoát nước)",
    aiDiagnosis: {
      faultLabel: "Hỏng gioăng cao su van lõi chia nước",
      confidence: 0.98,
      suggestedFix: "Thay thế lõi ceramic hoặc gioăng chịu nhiệt 21mm.",
    },
    costEstimate: 120000,
  },
  {
    id: "req-003",
    requestNo: "MR-202610-003",
    roomId: "r301",
    roomCode: "301",
    miniHouseName: "SmartLiving Oasis Da Nang",
    residentName: "Bùi Minh Phúc",
    residentPhone: "0977567890",
    category: "SMART_LOCK",
    title: "Khóa vân tay báo pin yếu và phản hồi chậm",
    description: "Đặt vân tay phải mất 3-4 lần mới nhận, khóa phát âm thanh tít tít báo động pin.",
    priority: "LOW",
    status: "SUBMITTED",
    createdAt: "2026-10-02 07:00:00",
    aiDiagnosis: {
      faultLabel: "Điện áp pin kiềm Alkaline < 4.2V",
      confidence: 0.99,
      suggestedFix: "Thay 4 viên pin AA Panasonic Eneloop / Alkaline mới.",
    },
    costEstimate: 80000,
  },
  {
    id: "req-004",
    requestNo: "MR-202609-044",
    roomId: "r102",
    roomCode: "102",
    miniHouseName: "SmartLiving Oasis Da Nang",
    residentName: "Trần Thị Bích",
    residentPhone: "0914234567",
    category: "ELECTRICAL",
    title: "Aptomat tổng bị nhảy khi bật ấm đun siêu tốc",
    description: "Đã kiểm tra ổ cắm khu vực bếp, có hiện tượng quá tải đường dây.",
    priority: "HIGH",
    status: "COMPLETED",
    createdAt: "2026-09-28 11:00:00",
    completedAt: "2026-09-28 15:30:00",
    assignedTechnicianId: "tech-02",
    assignedTechnicianName: "Nguyễn Hữu Dũng",
    aiDiagnosis: {
      faultLabel: "Quá dòng RCBO 16A bếp",
      confidence: 0.92,
      suggestedFix: "Thay thế RCBO Panasonic 25A chống giật và siết chặt đầu cosse.",
    },
    costEstimate: 220000,
  },
];

export async function fetchMaintenanceRequests(): Promise<MaintenanceRequestItem[]> {
  try {
    const res = await fetch(`${GATEWAY_API_URL}/maintenance`, { credentials: "omit" });
    if (!res.ok) throw new Error(`Gateway returned HTTP ${res.status}`);
    const data = await res.json();
    if (Array.isArray(data?.data) && data.data.length > 0) {
      return data.data.map((m: any) => ({
        id: m.id,
        requestNo: m.requestNo || `MR-${m.id.slice(0, 6)}`,
        roomId: m.roomId,
        roomCode: "Phòng " + (m.roomId ? m.roomId.slice(-3) : "101"),
        miniHouseName: "SmartLiving Oasis Da Nang",
        residentName: "Cư dân SmartLiving",
        residentPhone: "0900000000",
        category: (m.category?.toUpperCase() as any) || "ELECTRICAL",
        title: m.title || "Yêu cầu bảo trì phòng",
        description: "Yêu cầu kiểm tra xử lý sự cố thiết bị sinh hoạt.",
        priority: (m.priority?.toUpperCase() as any) || "MEDIUM",
        status: (m.status?.toUpperCase() as any) || "SUBMITTED",
        createdAt: m.createdAt || new Date().toISOString(),
      }));
    }
    return FALLBACK_REQUESTS;
  } catch {
    return FALLBACK_REQUESTS;
  }
}
