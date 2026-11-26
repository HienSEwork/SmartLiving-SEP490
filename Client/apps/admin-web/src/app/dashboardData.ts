import { useEffect, useMemo, useState } from "react";
import { useAuth } from "../features/auth";
import { fetchInvoices, type InvoiceItem } from "../features/billing";
import { fetchContracts, type RentalContractItem } from "../features/contract";
import { createMaintenanceApi, type RequestSummary } from "../features/maintenance";
import { fetchMiniHouses, type MiniHouse } from "../features/minihouse";
import { paymentApi, type PaymentRecord } from "../features/payment";

// Data of the owner dashboard. It reads each feature only through its public index and aggregates on the client;
// a source that fails is reported per section instead of failing the whole page.

export type Source = "houses" | "invoices" | "contracts" | "payments" | "maintenance";

export interface DashboardSources {
  houses: MiniHouse[];
  invoices: InvoiceItem[];
  contracts: RentalContractItem[];
  /** FE-23 payments waiting for the owner's confirmation. */
  payments: PaymentRecord[];
  requests: RequestSummary[];
}

export interface MonthRevenue {
  period: string; // "2026-10"
  collected: number;
  outstanding: number;
}

export const OPEN_REQUEST_STATUSES: readonly RequestSummary["status"][] = ["Pending", "Assigned", "Accepted", "InProgress"];
const PRIORITY_ORDER: Record<RequestSummary["priority"], number> = { Urgent: 0, High: 1, Medium: 2, Low: 3 };
const EXPIRY_WINDOW_DAYS = 60;
const DAY_MS = 86_400_000;

export function useDashboardData() {
  const { getAccessToken, authFetch } = useAuth();
  const [sources, setSources] = useState<DashboardSources>({ houses: [], invoices: [], contracts: [], payments: [], requests: [] });
  const [failed, setFailed] = useState<Source[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let mounted = true;
    (async () => {
      const token = (await getAccessToken()) ?? undefined;
      const maintenance = createMaintenanceApi(authFetch);
      const [houses, invoices, contracts, payments, requests] = await Promise.allSettled([
        fetchMiniHouses({ myHouses: true }, token),
        fetchInvoices(authFetch),
        token ? fetchContracts(token) : Promise.resolve([]),
        paymentApi.listPayments(authFetch, { period: "", status: "Pending", miniHouseId: "" }).then((r) => r.data),
        maintenance.listRequests(),
      ]);
      if (!mounted) return;
      const value = <T,>(r: PromiseSettledResult<T[]>) => (r.status === "fulfilled" ? r.value : []);
      setSources({
        houses: value(houses),
        invoices: value(invoices),
        contracts: value(contracts),
        payments: value(payments),
        requests: value(requests),
      });
      const names: [Source, PromiseSettledResult<unknown>][] = [
        ["houses", houses], ["invoices", invoices], ["contracts", contracts], ["payments", payments], ["maintenance", requests],
      ];
      setFailed(names.filter(([, r]) => r.status === "rejected").map(([n]) => n));
      setLoading(false);
    })();
    return () => {
      mounted = false;
    };
    // Load once per visit; the auth helpers are stable for the session.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  const summary = useMemo(() => summarize(sources), [sources]);
  return { loading, failed, sources, summary };
}

function summarize({ houses, invoices, contracts, payments, requests }: DashboardSources) {
  const today = new Date();
  const totalRooms = houses.reduce((sum, h) => sum + (h.roomCount || 0), 0);
  const occupiedRooms = houses.reduce((sum, h) => sum + (h.occupiedRooms || 0), 0);

  const billable = invoices.filter((i) => i.status !== "DRAFT");
  // The dashboard follows the latest billed period, so it stays meaningful between billing runs.
  const period = billable.map((i) => i.periodMonth).sort().at(-1) ?? monthKey(today);
  const inPeriod = billable.filter((i) => i.periodMonth === period);
  const billedThisPeriod = sum(inPeriod.map((i) => i.totalAmount));
  const collectedThisPeriod = sum(inPeriod.filter((i) => i.status === "PAID").map((i) => i.totalAmount));

  const unpaid = billable
    .filter((i) => i.status === "UNPAID" || i.status === "OVERDUE")
    .sort((a, b) => Number(b.status === "OVERDUE") - Number(a.status === "OVERDUE") || a.dueDate.localeCompare(b.dueDate));

  const revenue: MonthRevenue[] = lastPeriods(period, 6).map((p) => {
    const rows = billable.filter((i) => i.periodMonth === p);
    return {
      period: p,
      collected: sum(rows.filter((i) => i.status === "PAID").map((i) => i.totalAmount)),
      outstanding: sum(rows.filter((i) => i.status !== "PAID").map((i) => i.totalAmount)),
    };
  });

  const expiringContracts = contracts
    .map((c) => ({ ...c, daysLeft: Math.ceil((Date.parse(c.endDate) - today.getTime()) / DAY_MS) }))
    .filter((c) => c.status === "ACTIVE" && c.daysLeft >= 0 && c.daysLeft <= EXPIRY_WINDOW_DAYS)
    .sort((a, b) => a.daysLeft - b.daysLeft);

  const openRequests = requests
    .filter((r) => OPEN_REQUEST_STATUSES.includes(r.status))
    .sort((a, b) => PRIORITY_ORDER[a.priority] - PRIORITY_ORDER[b.priority] || b.createdAt.localeCompare(a.createdAt));

  return {
    houseCount: houses.length,
    totalRooms,
    occupiedRooms,
    occupancyRate: totalRooms ? Math.round((occupiedRooms / totalRooms) * 100) : 0,
    occupancyByHouse: [...houses]
      .map((h) => ({ id: h.id, name: h.name, total: h.roomCount || 0, occupied: h.occupiedRooms || 0 }))
      .sort((a, b) => b.total - a.total),
    period,
    billedThisPeriod,
    collectedThisPeriod,
    collectionRate: billedThisPeriod ? Math.round((collectedThisPeriod / billedThisPeriod) * 100) : 0,
    unpaid,
    unpaidAmount: sum(unpaid.map((i) => i.totalAmount)),
    overdueCount: unpaid.filter((i) => i.status === "OVERDUE").length,
    revenue,
    pendingPayments: payments.filter((p) => p.status === "Pending"),
    expiringContracts,
    openRequests,
    urgentRequests: openRequests.filter((r) => r.priority === "Urgent" || r.priority === "High").length,
    unassignedRequests: openRequests.filter((r) => r.status === "Pending").length,
  };
}

export type DashboardSummary = ReturnType<typeof summarize>;

const sum = (values: number[]) => values.reduce((total, v) => total + (Number(v) || 0), 0);

function monthKey(date: Date) {
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}`;
}

/** The `count` periods ending at `last` ("YYYY-MM"), oldest first. */
function lastPeriods(last: string, count: number) {
  const [year, month] = last.split("-").map(Number);
  return Array.from({ length: count }, (_, i) => monthKey(new Date(year, month - 1 - (count - 1 - i), 1)));
}

/** "2026-10" → "T10/26". */
export function periodLabel(period: string, long = false) {
  const [year, month] = period.split("-");
  return long ? `Tháng ${Number(month)}/${year}` : `T${Number(month)}/${year.slice(2)}`;
}
