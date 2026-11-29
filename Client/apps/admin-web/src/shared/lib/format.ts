// One way to show numbers, money, dates and codes on every screen (CR11: dd/MM/yyyy).

import { locale, t } from "../i18n/language";

const NUMBER = new Intl.NumberFormat(locale, { maximumFractionDigits: 2 });
const DATE: Intl.DateTimeFormatOptions = { day: "2-digit", month: "2-digit", year: "numeric" };
const DATE_TIME: Intl.DateTimeFormatOptions = { ...DATE, hour: "2-digit", minute: "2-digit" };
const HAS_ZONE = /[zZ]$|[+-]\d{2}:?\d{2}$/;

/** "4.130.000", "10,5". */
export const formatNumber = (value: number) => NUMBER.format(value);

/** "4.130.000 đ". The space is non-breaking so the unit never wraps onto its own line. */
export const formatMoney = (value: number | null | undefined) =>
  value === null || value === undefined ? "—" : t("{0} đ", NUMBER.format(value));

/**
 * The API stores UTC and returns date-times without a zone suffix, so a missing suffix means UTC.
 * A date without a time ("2026-11-29") is a calendar day and is never shifted by the time zone.
 */
export function parseApiDate(value: string | null | undefined): Date | null {
  if (!value) return null;
  const text = value.length === 10 ? `${value}T00:00:00` : HAS_ZONE.test(value) ? value : `${value}Z`;
  const date = new Date(text);
  return Number.isNaN(date.getTime()) ? null : date;
}

/**
 * Today in Vietnam (yyyy-mm-dd), the calendar the server uses. `toISOString` gives yesterday before 07:00, and the
 * browser's own zone may not be Vietnam's.
 */
export const todayInVietnam = () => new Intl.DateTimeFormat("en-CA", { timeZone: "Asia/Ho_Chi_Minh" }).format(new Date());

/** "29/11/2026". */
export function formatDate(value: string | null | undefined, empty = "—"): string {
  const date = parseApiDate(value);
  return date ? date.toLocaleDateString(locale, DATE) : value || empty;
}

/** "15:09 29/11/2026", in the viewer's time zone. */
export function formatDateTime(value: string | null | undefined, empty = "—"): string {
  const date = parseApiDate(value);
  return date ? date.toLocaleString(locale, DATE_TIME) : value || empty;
}

/** "2026-11" → "11/2026". */
export function formatPeriod(period: string): string {
  const [year, month] = period.split("-");
  return month && year ? `${month}/${year}` : period;
}

/** Technician specialties and equipment types are stored as English codes; free text is shown as typed. */
const CODE_LABEL: Record<string, string> = {
  Electrical: t("Điện"),
  Plumbing: t("Cấp thoát nước"),
  AirConditioner: t("Máy lạnh"),
  Appliance: t("Thiết bị gia dụng"),
  Furniture: t("Nội thất"),
  Internet: "Internet",
  General: t("Tổng hợp"),
  Other: t("Khác"),
};

export const codeLabel = (code: string) => CODE_LABEL[code] ?? code;
