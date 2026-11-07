// FE-09 Utility Billing Management — domain types, labels and client-side checks (the Core API re-checks everything).

export type UtilityType = "Electricity" | "Water";
export type BillStatus = "Issued" | "Paid" | "Void";
/** UC-41: whether a room's bill of a period can be generated. */
export type ChargeStatus = "Ready" | "Billed" | "NoReadings" | "MissingReading" | "MissingRate" | "NoResident";

/** One line of a bill: old → new index, consumption, unit, rate and amount. */
export interface BillLine {
  itemType: string;
  description: string;
  periodMonth: string | null;
  previousIndex: number | null;
  currentIndex: number | null;
  quantity: number;
  unit: string;
  unitPrice: number;
  amount: number;
}

/** UC-44: a utility bill of a room and period. */
export interface UtilityBill {
  id: string;
  invoiceNo: string;
  roomId: string;
  roomCode: string;
  miniHouseId: string;
  miniHouseName: string;
  residentName: string | null;
  periodMonth: string;
  totalAmount: number;
  dueDate: string;
  status: BillStatus;
  issuedAt: string | null;
  lines: BillLine[];
}

/** UC-41 / UC-42: the charges of a room for a period before its bill is generated. */
export interface RoomCharge {
  roomId: string;
  roomCode: string;
  miniHouseId: string;
  miniHouseName: string;
  residentName: string | null;
  periodMonth: string;
  status: ChargeStatus;
  reason: string | null;
  lines: BillLine[];
  totalAmount: number;
  invoiceId: string | null;
  invoiceNo: string | null;
}

export interface GenerateBillsResult {
  periodMonth: string;
  created: UtilityBill[];
  skipped: { roomId: string; roomCode: string; miniHouseName: string; status: ChargeStatus; reason: string }[];
}

/** UC-39 / UC-40: the rate in force and the next one already set (VND per kWh / m³). */
export interface UtilityRate {
  miniHouseId: string;
  miniHouseName: string;
  utilityType: UtilityType;
  unit: string;
  currentPrice: number | null;
  currentFrom: string | null;
  upcomingPrice: number | null;
  upcomingFrom: string | null;
}

export const UTILITY_LABELS: Record<UtilityType, string> = { Electricity: "Điện", Water: "Nước" };
export const UNITS: Record<UtilityType, string> = { Electricity: "kWh", Water: "m³" };

export const BILL_STATUS_LABELS: Record<BillStatus, string> = { Issued: "Chờ thanh toán", Paid: "Đã thanh toán", Void: "Đã hủy" };
export const BILL_STATUS_STYLE: Record<BillStatus, string> = {
  Issued: "bg-amber-50 text-amber-700 ring-amber-200",
  Paid: "bg-emerald-50 text-emerald-700 ring-emerald-200",
  Void: "bg-slate-100 text-slate-500 ring-slate-200",
};

export const CHARGE_STATUS_LABELS: Record<ChargeStatus, string> = {
  Ready: "Sẵn sàng tạo",
  Billed: "Đã có hóa đơn",
  NoReadings: "Chưa có chỉ số",
  MissingReading: "Thiếu chỉ số",
  MissingRate: "Thiếu đơn giá",
  NoResident: "Phòng trống",
};
export const CHARGE_STATUS_STYLE: Record<ChargeStatus, string> = {
  Ready: "bg-blue-50 text-blue-700 ring-blue-200",
  Billed: "bg-emerald-50 text-emerald-700 ring-emerald-200",
  NoReadings: "bg-slate-100 text-slate-500 ring-slate-200",
  MissingReading: "bg-amber-50 text-amber-700 ring-amber-200",
  MissingRate: "bg-rose-50 text-rose-700 ring-rose-200",
  NoResident: "bg-slate-100 text-slate-500 ring-slate-200",
};

/** Same limits as BillingRules on the server (an extra zero is refused). */
export const RATE_RULES = {
  maxPrice: { Electricity: 20_000, Water: 200_000 } as Record<UtilityType, number>,
  monthsAround: 12,
  monthsBack: 12,
} as const;

/** Report 3 §5.3 messages. */
export const MSG01 = "Không tìm thấy dữ liệu phù hợp.";
export const MSG15 = "Đã có lỗi xảy ra. Vui lòng thử lại sau.";

const NUMBER = new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 2 });

export const formatNumber = (value: number) => NUMBER.format(value);
export const formatMoney = (value: number) => `${NUMBER.format(value)} đ`;

/** "2026-10" → "10/2026". */
export function formatPeriod(period: string): string {
  const [year, month] = period.split("-");
  return month ? `${month}/${year}` : period;
}

export function formatDate(value: string): string {
  const [y, m, d] = value.slice(0, 10).split("-");
  return `${d}/${m}/${y}`;
}

export function currentPeriod(now = new Date()): string {
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
}

/** Days at the start of a month during which the month just ended is still the one being billed. */
export const BILLING_GRACE_DAYS = 10;

/**
 * The month the owner is most likely billing today: the month just ended during the first days of a month (meters are
 * read at the end of the month and the bill is sent at the start of the next one), otherwise the current month.
 */
export function billingPeriod(now = new Date()): string {
  const month = currentPeriod(now);
  return now.getDate() <= BILLING_GRACE_DAYS ? shiftPeriod(month, -1) : month;
}

export function shiftPeriod(period: string, months: number): string {
  const [y, m] = period.split("-").map(Number);
  const date = new Date(y, m - 1 + months, 1);
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}`;
}

/** "Vui lòng nhập ..." / range / whole VND, same as ConfigureUtilityRateHandler. */
export function ratePriceError(text: string, type: UtilityType): string | null {
  const label = type === "Water" ? "nước" : "điện";
  const raw = text.replace(/[.\s]/g, "").replace(/đ$/i, "");
  if (!raw) return `Vui lòng nhập đơn giá ${label}.`;
  if (!/^\d+$/.test(raw)) return "Đơn giá phải là số tiền nguyên (đồng), ví dụ 3500.";
  const value = Number(raw);
  const max = RATE_RULES.maxPrice[type];
  if (value <= 0 || value > max) return `Đơn giá ${label} phải lớn hơn 0 và không quá ${NUMBER.format(max)} đ/${UNITS[type]}.`;
  return null;
}

/** Whole VND typed with or without thousand separators ("3.500" → 3500). */
export function parsePrice(text: string): number {
  return Number(text.replace(/[.\s]/g, "").replace(/đ$/i, ""));
}

/** The rate of a house for a utility in force during the period (the next rate once its month is reached). */
export function rateFor(rates: UtilityRate[], houseId: string, type: UtilityType, period: string): number | null {
  const r = rates.find((x) => x.miniHouseId === houseId && x.utilityType === type);
  if (!r) return null;
  return r.upcomingFrom && r.upcomingFrom <= period ? r.upcomingPrice : r.currentPrice;
}
