import { formatPeriod, formatDate, formatDateTime, formatMoney, formatNumber } from "../../../../shared/lib/format";
import { language, t } from "../../../../shared/i18n/language";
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
  /** When the owner last reminded the resident by hand (one reminder per day). */
  lastRemindedAt: string | null;
  /** Days of the period the contract covers: a month started or ended midway is charged for those days only. */
  rentDays: number;
  daysInPeriod: number;
}

/** What "Tạo khoản thu" will do for one contract: create a due, add the utility bill to an existing one, or skip it. */
export interface DuePreview {
  contractNo: string;
  roomCode: string;
  miniHouseName: string;
  residentName: string;
  action: "Create" | "AddUtilities" | "Skip";
  rentAmount: number | null;
  rentDays: number;
  daysInPeriod: number;
  utilityAmount: number;
  invoiceNo: string | null;
  totalAmount: number;
  dueDate: string;
  note: string | null;
  /** Repair costs the resident bears that the new due will carry (FE-13), included in totalAmount. */
  otherAmount: number;
}

/** Same limits as DeleteDueHandler (and the reject reason). */
export const DELETE_REASON = { min: 5, max: 300 } as const;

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
  /** Owner who confirmed the payment (the collector printed on the receipt). */
  confirmedByName: string | null;
  rejectReason: string | null;
  /** Receipt number of a confirmed payment, e.g. "PT-20261027-1A2B3C4D". */
  receiptNo: string | null;
}

/** Bank account of a Mini-House shown to its residents (no QR, no gateway). */
export interface PaymentAccount {
  miniHouseId: string;
  miniHouseName: string;
  configured: boolean;
  bankName: string | null;
  accountNumber: string | null;
  accountHolder: string | null;
  note: string | null;
  updatedAt: string | null;
}

export interface PaymentAccountInput {
  bankName: string;
  accountNumber: string;
  accountHolder: string;
  note: string;
}

export interface RemindResult {
  remindedCount: number;
  skippedCount: number;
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
  /** Dues created before the meters were read that now include the electricity and water. */
  updated: Due[];
  skipped: SkippedDue[];
  /** Created but worth checking: meters not read yet, due date already passed. */
  warnings: string[];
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

/** One electricity or water line of a due: old → new index × unit price (index fields null for other lines). */
export interface UtilityLine {
  utilityType: "Electricity" | "Water" | string;
  description: string;
  periodMonth: string | null;
  previousIndex: number | null;
  currentIndex: number | null;
  quantity: number;
  unitPrice: number;
  amount: number;
}

export interface DueDetail {
  due: Due;
  payments: PaymentRecord[];
  /** Where the resident transfers to; null while the owner has not set it. */
  receivingAccount: PaymentAccount | null;
  /** Electricity and water charged with the rent (empty when the due has no utilities). */
  utilityLines: UtilityLine[];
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
  Unpaid: t("Chưa thanh toán"),
  PartiallyPaid: t("Thanh toán một phần"),
  Paid: t("Đã thanh toán"),
  Overdue: t("Quá hạn"),
  Cancelled: t("Đã hủy"),
};

export const PAYMENT_STATUS_LABELS: Record<PaymentStatus, string> = {
  Pending: t("Chờ xác nhận"),
  Confirmed: t("Đã xác nhận"),
  Rejected: t("Đã từ chối"),
};

export const METHOD_LABELS: Record<PaymentMethod, string> = {
  Cash: t("Tiền mặt"),
  BankTransfer: t("Chuyển khoản"),
};

/** Same limits as PaymentRules on the server (BR-48). */
export const PAYMENT_RULES = {
  maxAmount: 1_000_000_000,
  reference: { min: 3, max: 100 },
  rejectReason: { min: 5, max: 300 },
  maxBackdateDays: 365,
  evidence: { maxBytes: 5 * 1024 * 1024, types: ["image/jpeg", "image/png", "application/pdf"] },
  bankName: { min: 2, max: 100 },
  accountNumber: { min: 6, max: 20 },
  accountHolder: { min: 2, max: 100 },
  accountNote: { max: 200 },
  remindCooldownHours: 24,
} as const;

/** Report 3 §5.3 messages used by the payment screens. */
export const MSG01 = t("Không tìm thấy dữ liệu phù hợp.");
export const MSG15 = t("Đã có lỗi xảy ra. Vui lòng thử lại sau.");

/** Vietnamese text of the Core API error codes of FE-23 (the API answers in English). */
const ERROR_TEXT: Record<string, string> = {
  MSG10: t("Bạn không có quyền thực hiện thao tác này."),
  PAYMENT_NOT_PENDING: t("Khoản thanh toán này đã được xử lý trước đó."),
  PAYMENT_EXCEEDS_OUTSTANDING: t("Số tiền lớn hơn số còn nợ. Hãy từ chối và ghi nhận đúng số tiền."),
  DUE_ALREADY_PAID: t("Khoản này đã được thanh toán đủ."),
  DUE_CANCELLED: t("Khoản này đã bị hủy."),
  CONCURRENCY_CONFLICT: t("Dữ liệu vừa được người khác thay đổi. Vui lòng tải lại và thử lại."),
  ALREADY_REMINDED: t("Bạn đã nhắc cư dân này trong 24 giờ qua."),
  RESIDENT_HAS_NO_ACCOUNT: t("Cư dân chưa có tài khoản SmartLiving để nhận thông báo. Vui lòng liên hệ trực tiếp."),
};

const FIELD_TEXT: Record<string, string> = {
  amount: t("Số tiền không hợp lệ hoặc vượt quá số còn phải trả."),
  method: t("Hình thức thanh toán không hợp lệ."),
  referenceCode: t("Mã giao dịch không hợp lệ (3-100 ký tự, chỉ gồm chữ, số và . _ / -)."),
  paidAt: t("Thời điểm thanh toán không hợp lệ (không ở tương lai, không quá 365 ngày trước)."),
  evidence: t("Biên lai phải là ảnh JPG, PNG hoặc PDF, tối đa 5 MB."),
  reason: t("Lý do từ chối không hợp lệ."),
  period: t("Kỳ thu không hợp lệ."),
  bankName: t("Tên ngân hàng không hợp lệ (2-100 ký tự)."),
  accountNumber: t("Số tài khoản phải gồm 6-20 chữ số."),
  accountHolder: t("Tên chủ tài khoản chỉ gồm chữ cái (2-100 ký tự)."),
  note: t("Ghi chú tối đa 200 ký tự."),
};

const FIELD_LABEL: Record<string, string> = {
  amount: t("số tiền"),
  method: t("hình thức thanh toán"),
  referenceCode: t("mã giao dịch chuyển khoản"),
  reason: t("lý do từ chối"),
  period: t("kỳ thu"),
  bankName: t("tên ngân hàng"),
  accountNumber: t("số tài khoản"),
  accountHolder: t("tên chủ tài khoản"),
};

/** User-facing Vietnamese message for an API error code (and field for MSG02 / MSG03). */
export function paymentErrorText(code: string, field: string | null, fallback: string): string {
  if (code === "MSG02") return field && FIELD_LABEL[field] ? t("Vui lòng nhập {0}.", FIELD_LABEL[field]) : t("Vui lòng nhập đủ thông tin bắt buộc.");
  // Generating dues explains the problem in Vietnamese (allowed range of periods), so that message is kept as is.
  if (code === "MSG03" && field === "period" && fallback) return fallback;
  if (code === "MSG03") return (field && FIELD_TEXT[field]) || t("Dữ liệu không hợp lệ. Vui lòng kiểm tra lại.");
  return ERROR_TEXT[code] ?? fallback;
}

export { formatPeriod, formatDate, formatDateTime, formatMoney, formatNumber };


export type RecordPaymentErrors = Partial<Record<keyof RecordPaymentInput, string>>;

/** UC-108 rules, mirrored from RecordPaymentHandler. */
export function validateRecordPayment(input: RecordPaymentInput, outstanding: number, now = new Date()): RecordPaymentErrors {
  const errors: RecordPaymentErrors = {};
  const raw = input.amount.replace(/[.\s,]/g, "");
  const amount = Number(raw);
  if (!raw) errors.amount = t("Vui lòng nhập số tiền.");
  else if (!/^\d+$/.test(raw) || amount <= 0) errors.amount = t("Số tiền phải là số nguyên dương (VND).");
  else if (amount > PAYMENT_RULES.maxAmount) errors.amount = t("Số tiền tối đa {0}.", formatMoney(PAYMENT_RULES.maxAmount));
  else if (amount > outstanding) errors.amount = t("Không được vượt số còn nợ {0}.", formatMoney(outstanding));

  // Cash has no transaction code: the field is hidden and nothing is sent.
  const reference = input.method === "BankTransfer" ? input.referenceCode.trim() : "";
  const { min, max } = PAYMENT_RULES.reference;
  if (!reference) {
    if (input.method === "BankTransfer") errors.referenceCode = t("Vui lòng nhập mã giao dịch chuyển khoản.");
  } else if (reference.length < min || reference.length > max || !/^[A-Za-z0-9._/-]+$/.test(reference)) {
    errors.referenceCode = t("Mã giao dịch {0}-{1} ký tự, chỉ gồm chữ, số và . _ / -", min, max);
  }

  if (input.paidAt) {
    const paidAt = new Date(input.paidAt);
    const earliest = new Date(now.getTime() - PAYMENT_RULES.maxBackdateDays * 86_400_000);
    if (Number.isNaN(paidAt.getTime())) errors.paidAt = t("Thời điểm thanh toán không hợp lệ.");
    else if (paidAt.getTime() > now.getTime() + 5 * 60_000) errors.paidAt = t("Thời điểm thanh toán không được ở tương lai.");
    else if (paidAt < earliest) errors.paidAt = t("Không được lùi quá {0} ngày.", PAYMENT_RULES.maxBackdateDays);
  }
  return errors;
}

export type ReportPaymentErrors = Partial<Record<keyof ReportPaymentInput, string>>;

/** Resident report rules, mirrored from SubmitPaymentReportHandler (amount limited to the payable balance). */
export function validateReportPayment(input: ReportPaymentInput, payable: number, now = new Date()): ReportPaymentErrors {
  const amount = input.option === "full" ? String(payable) : input.amount;
  const errors: ReportPaymentErrors = validateRecordPayment({ ...input, amount }, payable, now);
  if (input.option === "partial" && !errors.amount && parseAmount(input.amount) >= payable) {
    errors.amount = t("Số tiền trả một phần phải nhỏ hơn số còn phải trả. Hãy chọn Trả toàn bộ.");
  }
  const file = input.evidence;
  if (input.method === "BankTransfer" && !input.referenceCode.trim()) {
    if (file) delete errors.referenceCode;
    else errors.referenceCode = t("Gửi ảnh biên lai hoặc nhập mã giao dịch để chủ nhà xác nhận.");
  }
  if (file) {
    const { maxBytes, types } = PAYMENT_RULES.evidence;
    if (!(types as readonly string[]).includes(file.type)) errors.evidence = t("Biên lai phải là ảnh JPG, PNG hoặc file PDF.");
    else if (file.size > maxBytes) errors.evidence = t("Biên lai tối đa 5 MB.");
  }
  return errors;
}

/** "2026-10" for the given date (local time). */
export function currentPeriod(now = new Date()): string {
  return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, "0")}`;
}

/** "2026-10" moved by `months` (e.g. -12 … +1). */
export function shiftPeriod(period: string, months: number): string {
  const [year, month] = period.split("-").map(Number);
  const date = new Date(year, month - 1 + months, 1);
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}`;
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

export type PaymentAccountErrors = Partial<Record<keyof PaymentAccountInput, string>>;

/** Same rules as PaymentRules.BankName / AccountNumber / AccountHolder / AccountNote on the server. */
export function validatePaymentAccount(input: PaymentAccountInput): PaymentAccountErrors {
  const errors: PaymentAccountErrors = {};
  const { bankName, accountNumber, accountHolder, accountNote } = PAYMENT_RULES;
  const bank = input.bankName.trim();
  if (!bank) errors.bankName = t("Vui lòng nhập tên ngân hàng.");
  else if (bank.length < bankName.min || bank.length > bankName.max) errors.bankName = FIELD_TEXT.bankName;
  const number = input.accountNumber.replace(/[\s.-]/g, "");
  if (!number) errors.accountNumber = t("Vui lòng nhập số tài khoản.");
  else if (!/^\d+$/.test(number) || number.length < accountNumber.min || number.length > accountNumber.max) errors.accountNumber = FIELD_TEXT.accountNumber;
  const holder = toAccountHolder(input.accountHolder);
  if (!holder) errors.accountHolder = t("Vui lòng nhập tên chủ tài khoản.");
  else if (!/^[A-Z ]+$/.test(holder) || holder.length < accountHolder.min || holder.length > accountHolder.max) errors.accountHolder = FIELD_TEXT.accountHolder;
  if (input.note.trim().length > accountNote.max) errors.note = FIELD_TEXT.note;
  return errors;
}

/** "Nguyễn Văn Đông" → "NGUYEN VAN DONG", as banks print the holder (the server applies the same rule). */
export function toAccountHolder(value: string): string {
  return value
    .replace(/đ/g, "d")
    .replace(/Đ/g, "D")
    .normalize("NFD")
    .replace(/[̀-ͯ]/g, "")
    .toUpperCase()
    .trim()
    .replace(/\s+/g, " ");
}

/** True while the owner cannot remind this due again (one reminder per 24 hours). */
export function remindedRecently(due: Due, now = new Date()): boolean {
  if (!due.lastRemindedAt) return false;
  const last = new Date(due.lastRemindedAt).getTime();
  return now.getTime() - last < PAYMENT_RULES.remindCooldownHours * 3_600_000;
}

const DIGITS = ["không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín"];

/** Reads a group of three digits; `full` keeps "không trăm" / "lẻ" for groups after the first one. */
function readTriple(n: number, full: boolean): string {
  const hundreds = Math.floor(n / 100);
  const tens = Math.floor((n % 100) / 10);
  const units = n % 10;
  const words: string[] = [];
  if (hundreds > 0 || full) words.push(`${DIGITS[hundreds]} trăm`);
  if (tens > 1) {
    words.push(`${DIGITS[tens]} mươi`);
    if (units === 1) words.push("mốt");
    else if (units === 5) words.push("lăm");
    else if (units === 4) words.push("tư");
    else if (units > 0) words.push(DIGITS[units]);
  } else if (tens === 1) {
    words.push("mười");
    if (units === 5) words.push("lăm");
    else if (units > 0) words.push(DIGITS[units]);
  } else if (units > 0) {
    if (hundreds > 0 || full) words.push("lẻ");
    words.push(DIGITS[units]);
  }
  return words.join(" ");
}

/** Amount in Vietnamese words for the receipt: 4112000 → "Bốn triệu một trăm mười hai nghìn đồng". */
export function amountInWords(amount: number): string {
  let n = Math.round(Math.abs(amount));
  if (language === "en") return englishAmountInWords(n);
  if (n === 0) return "Không đồng";
  const units = ["", " nghìn", " triệu", " tỷ"];
  const groups: number[] = [];
  while (n > 0) {
    groups.push(n % 1000);
    n = Math.floor(n / 1000);
  }
  const parts: string[] = [];
  for (let i = groups.length - 1; i >= 0; i--) {
    if (groups[i] === 0) continue;
    parts.push(readTriple(groups[i], i < groups.length - 1) + units[i]); // amounts stay below 10^12 (cap 10^9)
  }
  const text = parts.join(" ").replace(/\s+/g, " ").trim();
  return t("{0}{1} đồng", text.charAt(0).toUpperCase(), text.slice(1));
}

/** Whole VND amount typed with or without thousand separators. */
export function parseAmount(value: string): number {
  return Number(value.replace(/[.\s,]/g, ""));
}

export function validateRejectReason(reason: string): string | null {
  const trimmed = reason.trim();
  const { min, max } = PAYMENT_RULES.rejectReason;
  if (!trimmed) return t("Vui lòng nhập lý do từ chối.");
  if (trimmed.length < min || trimmed.length > max || /[\r\n]/.test(trimmed)) return t("Lý do gồm {0}-{1} ký tự, trên một dòng.", min, max);
  return null;
}

const EN_ONES = ["zero", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "ten", "eleven", "twelve",
  "thirteen", "fourteen", "fifteen", "sixteen", "seventeen", "eighteen", "nineteen"];
const EN_TENS = ["", "", "twenty", "thirty", "forty", "fifty", "sixty", "seventy", "eighty", "ninety"];

function englishBelowThousand(n: number): string {
  const hundreds = Math.floor(n / 100);
  const rest = n % 100;
  const words: string[] = [];
  if (hundreds > 0) words.push(`${EN_ONES[hundreds]} hundred`);
  if (rest > 0) {
    if (hundreds > 0) words.push("and");
    words.push(rest < 20 ? EN_ONES[rest] : EN_TENS[Math.floor(rest / 10)] + (rest % 10 ? `-${EN_ONES[rest % 10]}` : ""));
  }
  return words.join(" ");
}

/** English reading of the receipt amount: 4112000 → "Four million one hundred and twelve thousand dong". */
function englishAmountInWords(n: number): string {
  if (n === 0) return "Zero dong";
  const scales = ["", " thousand", " million", " billion"];
  const parts: string[] = [];
  for (let i = 0; n > 0; i++, n = Math.floor(n / 1000)) {
    const group = n % 1000;
    if (group > 0) parts.unshift(englishBelowThousand(group) + scales[i]);
  }
  const text = parts.join(" ");
  return `${text.charAt(0).toUpperCase()}${text.slice(1)} dong`;
}
