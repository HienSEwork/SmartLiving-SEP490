import { GATEWAY_API_URL } from "../../../../shared/api/gateway";
import type { InvoiceItem, InvoiceStatus } from "../../domain/entities/billing";
import type { AuthFetch } from "./utilityBillApi";
import { t } from "../../../../shared/i18n/language";
import { todayInVietnam } from "../../../../shared/lib/format";

/** One line of a utility bill as returned by GET /invoices (FE-09 InvoiceLineResponse). */
interface InvoiceLineDto {
  itemType: string;
  quantity: number;
  amount: number;
}

/** A utility bill as returned by GET /invoices (FE-09 InvoiceResponse). */
interface InvoiceDto {
  id: string;
  invoiceNo: string;
  roomId: string;
  roomCode: string;
  miniHouseName: string;
  residentName: string | null;
  periodMonth: string;
  totalAmount: number;
  dueDate: string;
  status: string; // Draft | Issued | Paid | Void
  lines: InvoiceLineDto[];
}

/**
 * The utility bills in the caller's scope (owner: their Mini-Houses, resident: their room), newest period first.
 * Voided bills are left out. Throws when the server cannot answer, so the caller can show that section as failed
 * instead of figures that are not real.
 */
export async function fetchInvoices(authFetch: AuthFetch): Promise<InvoiceItem[]> {
  const res = await authFetch(`${GATEWAY_API_URL}/invoices`, { headers: { Accept: "application/json" } });
  if (!res.ok) throw new Error(t("Máy chủ trả về lỗi HTTP {0}", res.status));
  const body = (await res.json()) as { data?: InvoiceDto[] };
  const today = todayInVietnam();
  return (body.data ?? []).filter((inv) => inv.status !== "Void").map((inv) => toInvoiceItem(inv, today));
}

function toInvoiceItem(inv: InvoiceDto, today: string): InvoiceItem {
  const line = (type: string) => inv.lines.filter((l) => l.itemType === type);
  const total = (type: string, pick: (l: InvoiceLineDto) => number) => line(type).reduce((s, l) => s + Number(pick(l) || 0), 0);
  const electricityAmount = total("Electricity", (l) => l.amount);
  const waterAmount = total("Water", (l) => l.amount);
  return {
    id: inv.id,
    invoiceNo: inv.invoiceNo,
    roomId: inv.roomId,
    roomCode: `${inv.roomCode} · ${inv.miniHouseName}`,
    residentName: inv.residentName ?? "",
    residentPhone: "",
    periodMonth: inv.periodMonth,
    // Utility bills (FE-09) carry no rent; rent is collected through the monthly dues (FE-23).
    rentAmount: 0,
    electricityKwh: total("Electricity", (l) => l.quantity),
    electricityAmount,
    waterM3: total("Water", (l) => l.quantity),
    waterAmount,
    serviceFee: Number(inv.totalAmount) - electricityAmount - waterAmount,
    wifiFee: 0,
    totalAmount: Number(inv.totalAmount),
    dueDate: inv.dueDate,
    status: toStatus(inv.status, inv.dueDate, today),
  };
}

function toStatus(status: string, dueDate: string, today: string): InvoiceStatus {
  if (status === "Paid") return "PAID";
  if (status === "Draft") return "DRAFT";
  return dueDate < today ? "OVERDUE" : "UNPAID";
}
