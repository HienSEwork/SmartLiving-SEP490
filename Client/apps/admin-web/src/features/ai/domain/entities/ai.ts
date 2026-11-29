import { t } from "../../../../shared/i18n/language";

export interface Diagnosis {
  id: string;
  residentId: string;
  roomId: string;
  requestId: string | null;
  equipmentType: string | null;
  faultLabel: string | null;
  confidence: number | null;
  steps: string[];
  needsTechnician: boolean;
  fallback: boolean;
  createdAt: string;
}

export interface DiagnoseInput {
  equipment: string;
  description: string;
  image: File | null;
}

export type DiagnoseErrors = Partial<Record<keyof DiagnoseInput, string>>;

export interface EscalateInput {
  title: string;
  description: string;
}

export const AI_RULES = {
  maxImageBytes: 5 * 1024 * 1024,
  imageTypes: ["image/jpeg", "image/png", "image/webp"],
  maxDescription: 500,
  maxTitle: 200,
  maxRequestDescription: 2000,
} as const;

export const EQUIPMENT: { value: string; category: string }[] = [
  { value: t("Máy lạnh / điều hoà"), category: "AirConditioner" },
  { value: t("Bình nóng lạnh"), category: "Appliance" },
  { value: t("Tủ lạnh / máy giặt"), category: "Appliance" },
  { value: t("Điện & chiếu sáng"), category: "Electrical" },
  { value: t("Vòi nước / bồn / ống nước"), category: "Plumbing" },
  { value: t("Internet & thiết bị mạng"), category: "Internet" },
  { value: t("Khác"), category: "Other" },
];

const FAULT_LABELS: Record<string, string> = {
  POSSIBLE_OVERHEATING: t("Có dấu hiệu quá nhiệt, chập cháy"),
  ELECTRICAL_FAULT: t("Sự cố điện (chập, nhảy cầu dao, rò điện)"),
  AC_NOT_COOLING: t("Máy lạnh không mát"),
  AC_WATER_DRIP: t("Máy lạnh chảy nước"),
  WATER_HEATER_NOT_HEATING: t("Bình nóng lạnh không nóng"),
  FRIDGE_NOT_COOLING: t("Tủ lạnh không lạnh"),
  WASHER_FAULT: t("Máy giặt hoạt động không bình thường"),
  LIGHT_FAULT: t("Đèn không sáng hoặc chập chờn"),
  FIBER_SIGNAL_LOSS: t("Mất tín hiệu cáp quang (đèn LOS đỏ)"),
  NETWORK_DOWN: t("Mất kết nối mạng"),
  CLOGGED_DRAIN: t("Tắc nghẽn đường thoát nước"),
  LOW_WATER_PRESSURE: t("Nước yếu hoặc mất nước"),
  POSSIBLE_WATER_LEAK: t("Rò rỉ nước"),
  DOOR_LOCK_FAULT: t("Cửa hoặc khoá bị kẹt, hỏng"),
  UNUSUAL_NOISE: t("Thiết bị kêu hoặc rung bất thường"),
  UNKNOWN: t("Chưa xác định được lỗi"),
  LOW_REFRIGERANT: t("Máy lạnh thiếu gas"),
};

export function isKnown(d: Diagnosis): boolean {
  return !d.fallback && !!d.faultLabel && d.faultLabel !== "UNKNOWN";
}

export function faultText(d: Diagnosis): string {
  if (d.fallback || !d.faultLabel) return t("Chưa chẩn đoán được tự động");
  return FAULT_LABELS[d.faultLabel.toUpperCase()] ?? (/^[A-Z0-9_]+$/.test(d.faultLabel) ? d.faultLabel.split("_").join(" ").toLowerCase() : d.faultLabel);
}

const OBSERVED = t("Quan sát: ");

export function observationOf(d: Diagnosis): string | null {
  return d.steps[0]?.startsWith(OBSERVED) ? d.steps[0].slice(OBSERVED.length) : null;
}

export function stepsOf(d: Diagnosis): string[] {
  return observationOf(d) ? d.steps.slice(1) : d.steps;
}

export function confidenceText(d: Diagnosis): string {
  return d.confidence == null ? "—" : `${Math.round(d.confidence * 100)}%`;
}

export function adviceText(d: Diagnosis): string | null {
  if (d.fallback) return t("Hệ thống AI tạm thời chưa phân tích được ảnh. Bạn vẫn có thể làm theo các bước an toàn dưới đây hoặc tạo yêu cầu sửa chữa.");
  if (!isKnown(d)) return t("AI chưa xác định được lỗi từ ảnh và mô tả. Hãy mô tả rõ hơn rồi chẩn đoán lại, hoặc tạo yêu cầu để kỹ thuật viên kiểm tra.");
  if ((d.confidence ?? 0) < 0.6) return t("AI chưa chắc chắn về kết quả này. Nên tạo yêu cầu sửa chữa để kỹ thuật viên kiểm tra.");
  if (d.needsTechnician) return t("Lỗi này cần kỹ thuật viên xử lý. Làm các bước an toàn bên dưới rồi tạo yêu cầu sửa chữa.");
  return null;
}

export function categoryOf(equipment: string | null): string {
  return EQUIPMENT.find((e) => e.value === equipment)?.category ?? "Other";
}

export function validateDiagnose(input: DiagnoseInput): DiagnoseErrors {
  const errors: DiagnoseErrors = {};
  const { image } = input;
  if (!image) errors.image = t("Vui lòng chọn ảnh thiết bị.");
  else if (!(AI_RULES.imageTypes as readonly string[]).includes(image.type)) errors.image = t("Ảnh phải là JPG, PNG hoặc WebP.");
  else if (image.size > AI_RULES.maxImageBytes) errors.image = t("Ảnh tối đa 5 MB.");
  if (input.description.trim().length > AI_RULES.maxDescription) errors.description = t("Mô tả tối đa {0} ký tự.", AI_RULES.maxDescription);
  return errors;
}

export function escalateDraft(d: Diagnosis, note: string): EscalateInput {
  const equipment = d.equipmentType ?? t("thiết bị");
  const lines = [
    note.trim() && t("Mô tả của cư dân: {0}", note.trim()),
    t("Kết quả AI: {0}{1}.", faultText(d), isKnown(d) ? t(" (độ tin cậy {0})", confidenceText(d)) : ""),
    observationOf(d) && t("AI quan sát được: {0}", observationOf(d)),
    stepsOf(d).length > 0 && t("Hướng dẫn đã gợi ý:\n{0}", stepsOf(d).map((s, i) => `${i + 1}. ${s}`).join("\n")),
  ].filter(Boolean);
  return { title: t("Sự cố {0}: {1}", equipment.toLowerCase(), faultText(d).toLowerCase()).slice(0, AI_RULES.maxTitle), description: lines.join("\n\n") };
}

export function validateEscalate(input: EscalateInput): Partial<Record<keyof EscalateInput, string>> {
  const errors: Partial<Record<keyof EscalateInput, string>> = {};
  if (!input.title.trim()) errors.title = t("Vui lòng nhập tiêu đề.");
  else if (input.title.trim().length > AI_RULES.maxTitle) errors.title = t("Tiêu đề tối đa {0} ký tự.", AI_RULES.maxTitle);
  if (!input.description.trim()) errors.description = t("Vui lòng nhập mô tả.");
  else if (input.description.trim().length > AI_RULES.maxRequestDescription) errors.description = t("Mô tả tối đa {0} ký tự.", AI_RULES.maxRequestDescription);
  return errors;
}

export const MSG01 = t("Không tìm thấy dữ liệu phù hợp.");

export const CLEAN_UP_OPTIONS = [
  { days: 30, label: t("cũ hơn 30 ngày") },
  { days: 90, label: t("cũ hơn 90 ngày") },
  { days: 0, label: t("tất cả") },
] as const;

export function monthOf(value: string): string {
  const date = new Date(value.endsWith("Z") ? value : `${value}Z`);
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}`;
}

export function monthsOf(items: Diagnosis[]): string[] {
  return [...new Set(items.map((d) => monthOf(d.createdAt)))].sort().reverse();
}

export function cleanUpTargets(items: Diagnosis[], days: number, now = Date.now()): Diagnosis[] {
  const limit = now - days * 24 * 60 * 60 * 1000;
  return items.filter((d) => !d.requestId && (days === 0 || new Date(d.createdAt.endsWith("Z") ? d.createdAt : `${d.createdAt}Z`).getTime() < limit));
}

export type AlertSeverity = "Low" | "Medium" | "High";

export interface AnomalyAlert {
  id: string;
  roomId: string;
  roomCode: string;
  miniHouseName: string;
  utilityType: "Electricity" | "Water";
  periodMonth: string;
  baselineValue: number;
  currentValue: number;
  deviationPercent: number;
  severity: AlertSeverity;
  status: string;
  createdAt: string;
}

export interface AnomalyFilter {
  utilityType: "" | "Electricity" | "Water";
  severity: "" | AlertSeverity;
  status: "" | "Dismissed";
}

export const SEVERITY_LABELS: Record<AlertSeverity, string> = { High: "Cao", Medium: t("Trung bình"), Low: t("Thấp") };

export const UTILITY_LABELS = { Electricity: t("Điện"), Water: t("Nước") } as const;

export const UTILITY_UNITS = { Electricity: "kWh", Water: "m³" } as const;

export function periodText(period: string): string {
  const [year, month] = period.split("-");
  return month ? `${month}/${year}` : period;
}

export function anomalyAdvice(a: AnomalyAlert): string {
  return a.utilityType === "Electricity"
    ? t("Kiểm tra thiết bị điện để quên bật, bình nóng lạnh hoặc máy lạnh chạy liên tục và dấu hiệu rò điện.")
    : t("Kiểm tra vòi nước, bồn cầu và đường ống xem có rò rỉ không; khoá van nếu thấy nước chảy liên tục.");
}
