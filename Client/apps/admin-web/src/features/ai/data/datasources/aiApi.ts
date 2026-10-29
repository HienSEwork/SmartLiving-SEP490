import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { AiDiagnosisItem, AiTriageScenario } from "../../domain/entities/ai";

export const SAMPLE_SCENARIOS: AiTriageScenario[] = [
  {
    id: "sc-01",
    name: "Điều hòa Daikin nháy đèn Timer sau 5 phút bật",
    equipment: "Điều hòa Daikin Inverter FTKC25",
    symptom: "Bật máy quạt dàn lạnh chạy nhưng không ra gió lạnh, sau 5 phút đèn Timer màu cam chớp liên tục.",
    faultLabel: "Mã lỗi U4 / Lỗi giao tiếp bo mạch dàn lạnh và dàn nóng",
    confidence: 0.94,
    rootCause: "Dây tín hiệu truyền thông 1-2-3 bị đứt ngầm hoặc chạm mass; hoặc tụ kích khởi động block bị phồng.",
    guidance: "1. Tắt CB nguồn 5 phút rồi bật lại để reset vi xử lý.\n2. Dùng đồng hồ đo điện áp DC giữa chân 2 và 3 xem có dao động 0-30V không.\n3. Nếu không dao động, thay thế cặp dây tín hiệu hoặc bo dàn nóng.",
    spareParts: ["Dây điện Cadivi 3x1.5mm", "Tụ đề 35uF 450V", "Cầu chì nhiệt 3.15A"],
    severity: "WARNING",
  },
  {
    id: "sc-02",
    name: "Bình nóng lạnh rỉ nước & nhảy chống giật ELCB",
    equipment: "Bình nước nóng Ariston 20L",
    symptom: "Nhấn nút test ELCB nhảy ngay lập tức; có giọt nước rỉ ra từ vị trí lắp thanh đốt magie dưới đáy bình.",
    faultLabel: "Rò điện thanh đốt (Heating Element Breakdown) & Hỏng gioăng bích",
    confidence: 0.98,
    rootCause: "Thanh đốt mayso bị thủng lớp vỏ đồng do nước cứng ăn mòn, gây rò dòng điện ra vỏ bình khiến rơ-le ELCB bảo vệ ngắt.",
    guidance: "1. NGẮT NGAY aptomat cấp nguồn cho bình nóng lạnh.\n2. Tháo nắp đáy, xả hết nước trong bình.\n3. Tháo cọc đốt cũ, thay thanh gia nhiệt tráng men mới kèm thanh magie khử cặn và gioăng silicon 10 lỗ.",
    spareParts: ["Thanh đốt Ariston 2.5kW nguyên bản", "Thanh Magie anode chống ăn mòn", "Gioăng đệm chịu nhiệt"],
    severity: "CRITICAL",
  },
  {
    id: "sc-03",
    name: "Khóa thông minh Smart Lock chớp đỏ & phát tiếng kêu",
    equipment: "Smart Lock vân tay Kaadas K9",
    symptom: "Chạm ngón tay vào cảm biến màn hình chớp đỏ 3 lần, phát tiếng tít cảnh báo liên tục, chốt cơ không thụt vào.",
    faultLabel: "Khóa bảo vệ chống dò mã hoặc Pin sụt áp nghiêm trọng (< 4.2V)",
    confidence: 0.99,
    rootCause: "Khối 4 viên pin tiểu AA đã cạn năng lượng không đủ ampe để cấp cho motor cuốn lẫy chốt cơ.",
    guidance: "1. Dùng pin vuông 9V hoặc sạc dự phòng cắm vào cổng micro-USB khẩn cấp dưới đáy tay nắm ngoài để cấp điện tạm.\n2. Mở cửa bằng chìa cơ dự phòng hoặc mở từ bên trong.\n3. Thay thế toàn bộ 4 pin kiềm AA Panasonic Eneloop / Alkaline (không dùng pin con thỏ).",
    spareParts: ["4x Pin kiềm AA Alkaline Panasonic", "Thẻ từ RFID 13.56MHz sao lưu"],
    severity: "WARNING",
  },
  {
    id: "sc-04",
    name: "Điện tiêu thụ tăng đột biến +85% kỳ này (Phòng 201)",
    equipment: "Đồng hồ điện tử thông minh EM-2024",
    symptom: "Chỉ số tiêu thụ nhảy vọt từ 175 kWh (tháng 9) lên 330 kWh (tháng 10), trong khi số người ở không đổi.",
    faultLabel: "Bất thường phụ tải cao liên tục / Thiết bị thất thoát năng lượng",
    confidence: 0.91,
    rootCause: "Điều hòa để chế độ làm mát 16°C liên tục 24/7 với dàn nóng bám bụi dày không giải nhiệt được, hoặc tủ lạnh bị hở gioăng cao su cánh cửa.",
    guidance: "1. Kiểm tra nhiệt độ cài đặt điều hòa và độ kín của cửa phòng.\n2. Kiểm tra dòng ampe thực tế tại CB nhánh bằng ampe kìm.\n3. Vệ sinh xịt rửa lưới lọc và dàn nóng.",
    spareParts: ["Túi bọc vệ sinh điều hòa", "Bình xịt khử khuẩn dàn lạnh"],
    severity: "WARNING",
  },
];

const FALLBACK_LOGS: AiDiagnosisItem[] = [
  {
    id: "ai-log-1",
    roomCode: "104",
    residentName: "Nguyễn Văn An",
    equipmentType: "Điều hòa Daikin",
    faultLabel: "Mã lỗi U4 / Lỗi bo mạch dàn nóng",
    confidence: 0.94,
    guidance: "Kiểm tra tín hiệu dây nối hoặc tụ khởi động.",
    spareParts: ["Dây điện Cadivi", "Tụ đề 35uF"],
    severity: "WARNING",
    createdAt: "2026-10-01 10:16",
  },
  {
    id: "ai-log-2",
    roomCode: "201",
    residentName: "Lê Hoàng Cường",
    equipmentType: "Vòi sen tắm đứng",
    faultLabel: "Hỏng gioăng cao su van lõi chia nước",
    confidence: 0.98,
    guidance: "Thay thế lõi ceramic hoặc gioăng chịu nhiệt 21mm.",
    spareParts: ["Lõi van sen tắm", "Gioăng cao su 21mm"],
    severity: "NORMAL",
    createdAt: "2026-09-30 16:32",
  },
  {
    id: "ai-log-3",
    roomCode: "301",
    residentName: "Bùi Minh Phúc",
    equipmentType: "Smart Lock Kaadas",
    faultLabel: "Điện áp pin kiềm Alkaline < 4.2V",
    confidence: 0.99,
    guidance: "Thay thế 4 viên pin AA Panasonic mới.",
    spareParts: ["4x Pin AA Alkaline"],
    severity: "NORMAL",
    createdAt: "2026-10-02 07:05",
  },
];

export async function fetchAiDiagnoses(): Promise<AiDiagnosisItem[]> {
  try {
    const res = await fetch(`${GATEWAY_API_URL}/ai/diagnoses`, { credentials: "omit" });
    if (!res.ok) throw new Error(`Máy chủ trả về lỗi HTTP ${res.status}`);
    const data = await res.json();
    if (Array.isArray(data?.data) && data.data.length > 0) {
      return data.data.map((a: any) => ({
        id: a.id,
        roomCode: "Phòng " + (a.roomId ? a.roomId.slice(-3) : "101"),
        residentName: "Cư dân SmartLiving",
        equipmentType: a.equipmentType || "Thiết bị sinh hoạt",
        faultLabel: a.faultLabel || "Chẩn đoán phân tích AI",
        confidence: Number(a.confidence) || 0.9,
        guidance: a.guidance || "Kiểm tra hiện trường theo quy trình.",
        spareParts: ["Linh kiện tiêu chuẩn"],
        severity: "WARNING",
        createdAt: a.createdAt || new Date().toISOString(),
      }));
    }
    return FALLBACK_LOGS;
  } catch {
    return FALLBACK_LOGS;
  }
}
