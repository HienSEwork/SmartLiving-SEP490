// FE-23 Monthly Payment Management — domain types, labels and client-side validation (the Core API re-checks everything).

export type DueStatus = "Unpaid" | "PartiallyPaid" | "Paid" | "Overdue" | "Cancelled";
export type PaymentStatus = "Pending" | "Confirmed" | "Rejected";
export type PaymentMethod = "Cash" | "BankTransfer";

/** UC-107: amount due for a contract and billing period. */
export interface Due {
  id: string;
  periodMonth: string; // yyyy-MM
  contractNo: string;
  miniHouseId: string;
  miniHouseName: string;
  roomId: string;
  roomCode: string;
  residentName: string;
  rentAmount: number;
  utilityAmount: number;
  otherAmount: number;
  totalAmount: number;
  paidAmount: number;
  outstandingAmount: number;
  /** Reported by the resident, waiting for the owner's confirmation. */
  pendingAmount: number;
  /** What the resident can still report: outstanding − pending. */
  payableAmount: number;
  dueDate: string; // yyyy-MM-dd
  /** 0 unless the due date has passed with money still owed. */
  daysOverdue: number;
  status: DueStatus;
  /** Bank-transfer description that identifies the due, e.g. "SL A101 T10-2026". */
  transferNote: string;
}

/** UC-110: one payment event. Only confirmed payments count towards the paid amount. */
export interface PaymentRecord {
  id: string;
  monthlyDueId: string;
  periodMonth: string;
  miniHouseId: string;
  miniHouseName: string;
  roomCode: string;
  residentName: string;
  amount: number;
  method: PaymentMethod;
  referenceCode: string | null;
  /** A receipt (image or PDF) is attached. */
  hasEvidence: boolean;
  /** Reported by the resident (otherwise recorded by the owner). */
  reportedByResident: boolean;
  paidAt: string;
  status: PaymentStatus;
  confirmedAt: string | null;
  rejectReason: string | null;
}

export interface SkippedDue {
  contractNo: string;
  roomCode: string;
  miniHouseName: string;
  reason: string;
}

/** Result of generating the dues of a period (owner). */
export interface GenerateDuesResult {
  periodMonth: string;
  createdCount: number;
  created: Due[];
  skipped: SkippedDue[];
}

/** Resident payment report: the full payable amount or a part of it, by bank transfer or cash. */
export interface ReportPaymentInput {
  option: "full" | "partial";
  amount: string;
  method: PaymentMethod;
  referenceCode: string;
  paidAt: string; // datetime-local value or ""
  evidence: File | null;
}

export interface DueDetail {
  due: Due;
  payments: PaymentRecord[];
}

export interface DueFilter {
  period: string; // yyyy-MM or ""
  /** "open" (default): only dues that still need money — Unpaid, PartiallyPaid, Overdue; "" = every due. */
  status: DueStatus | "open" | "";
  miniHouseId: string;
}

/** Dues that still need money; paid and cancelled ones only show in the history or when filtered explicitly. */
export const OPEN_DUE_STATUSES: readonly DueStatus[] = ["Unpaid", "PartiallyPaid", "Overdue"];

export interface PaymentFilter {
  period: string;
  status: PaymentStatus | "";
  miniHouseId: string;
}

/** UC-108 form (strings as typed in the inputs). */
export interface RecordPaymentInput {
  amount: string;
  method: PaymentMethod;
  referenceCode: string;
  paidAt: string; // datetime-local value or ""
}

export const DUE_STATUS_LABELS: Record<DueStatus, string> = {
  Unpaid: "Chưa thanh toán",
  PartiallyPaid: "Thanh toán một phần",
  Paid: "Đã thanh toán",
  Overdue: "Quá hạn",
  Cancelled: "Đã hủy",
};

export const PAYMENT_STATUS_LABELS: Record<PaymentStatus, string> = {
  Pending: "Chờ xác nhận",
  Confirmed: "Đã xác nhận",
  Rejected: "Đã từ chối",
};

export const METHOD_LABELS: Record<PaymentMethod, string> = {
  Cash: "Tiền mặt",
  BankTransfer: "Chuyển khoản",
};

/** Same limits as PaymentRules on the server (BR-48). */
export const PAYMENT_RULES = {
  maxAmount: 1_000_000_000,
  reference: { min: 3, max: 100 },
  rejectReason: { min: 5, max: 300 },
  maxBackdateDays: 365,
  evidence: { maxBytes: 5 * 1024 * 1024, types: ["image/jpeg", "image/png", "application/pdf"] },
} as const;

const VND = new Intl.NumberFormat("vi-VN");

export function formatMoney(amount: number): string {
  return `${VND.format(amount)} đ`;
}

/** "2026-08" -> "08/2026". */
export function formatPeriod(period: string): string {
  const [year, month] = period.split("-");
  return month && year ? `${month}/${year}` : period;
}

export function formatDate(value: string | null): string {
  if (!value) return "—";
  const date = new Date(value.length === 10 ? `${value}T00:00:00` : value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString("vi-VN");
}

export function formatDateTime(value: string | null): string {
  if (!value) return "—";
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" });
}

export type RecordPaymentErrors = Partial<Record<keyof RecordPaymentInput, string>>;

/** UC-108 rules, mirrored from RecordPaymentHandler. */
export function validateRecordPayment(input: RecordPaymentInput, outstanding: number, now = new Date()): RecordPaymentErrors {
  const errors: RecordPaymentErrors = {};
  const raw = input.amount.replace(/[.\s,]/g, "");
  const amount = Number(raw);
  if (!raw) errors.amount = "Vui lòng nhập số tiền.";
  else if (!/^\d+$/.test(raw) || amount <= 0) errors.amount = "Số tiền phải là số nguyên dương (VND).";
  else if (amount > PAYMENT_RULES.maxAmount) errors.amount = `Số tiền tối đa ${formatMoney(PAYMENT_RULES.maxAmount)}.`;
  else if (amount > outstanding) errors.amount = `Không được vượt số còn nợ ${formatMoney(outstanding)}.`;

  // Cash has no transaction code: the field is hidden and nothing is sent.
  const reference = input.method === "BankTransfer" ? input.referenceCode.trim() : "";
  const { min, max } = PAYMENT_RULES.reference;
  if (!reference) {
    if (input.method === "BankTransfer") errors.referenceCode = "Vui lòng nhập mã giao dịch chuyển khoản.";
  } else if (reference.length < min || reference.length > max || !/^[A-Za-z0-9._/-]+$/.test(reference)) {
    errors.referenceCode = `Mã giao dịch ${min}-${max} ký tự, chỉ gồm chữ, số và . _ / -`;
  }

  if (input.paidAt) {
    const paidAt = new Date(input.paidAt);
    const earliest = new Date(now.getTime() - PAYMENT_RULES.maxBackdateDays * 86_400_000);
    if (Number.isNaN(paidAt.getTime())) errors.paidAt = "Thời điểm thanh toán không hợp lệ.";
    else if (paidAt.getTime() > now.getTime() + 5 * 60_000) errors.paidAt = "Thời điểm thanh toán không được ở tương lai.";
    else if (paidAt < earliest) errors.paidAt = `Không được lùi quá ${PAYMENT_RULES.maxBackdateDays} ngày.`;
  }
  return errors;
}

export type ReportPaymentErrors = Partial<Record<keyof ReportPaymentInput, string>>;

/** Resident report rules, mirrored from SubmitPaymentReportHandler (amount limited to the payable balance). */
export function validateReportPayment(input: ReportPaymentInput, payable: number, now = new Date()): ReportPaymentErrors {
  const amount = input.option === "full" ? String(payable) : input.amount;
  const errors: ReportPaymentErrors = validateRecordPayment({ ...input, amount }, payable, now);
  if (input.option === "partial" && !errors.amount && parseAmount(input.amount) >= payable) {
    errors.amount = "Số tiền trả một phần phải nhỏ hơn số còn phải trả. Hãy chọn Trả toàn bộ.";
  }
  const file = input.evidence;
  if (file) {
    const { maxBytes, types } = PAYMENT_RULES.evidence;
    if (!(types as readonly string[]).includes(file.type)) errors.evidence = "Biên lai phải là ảnh JPG, PNG hoặc file PDF.";
    else if (file.size > maxBytes) errors.evidence = "Biên lai tối đa 5 MB.";
  }
  return errors;
}

/** "2026-10" for the given date (local time). */
export function currentPeriod(now = new Date()): string {
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
}

/** Whole VND amount typed with or without thousand separators. */
export function parseAmount(value: string): number {
  return Number(value.replace(/[.\s,]/g, ""));
}

export function validateRejectReason(reason: string): string | null {
  const trimmed = reason.trim();
  const { min, max } = PAYMENT_RULES.rejectReason;
  if (!trimmed) return "Vui lòng nhập lý do từ chối.";
  if (trimmed.length < min || trimmed.length > max || /[\r\n]/.test(trimmed)) return `Lý do gồm ${min}-${max} ký tự, trên một dòng.`;
  return null;
}
