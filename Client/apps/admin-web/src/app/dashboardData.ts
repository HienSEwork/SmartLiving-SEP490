import { useEffect, useMemo, useState } from "react";
import { useAuth } from "../features/auth";
import { fetchInvoices, type InvoiceItem } from "../features/billing";
import { fetchContracts, type RentalContractItem } from "../features/contract";
import { createMaintenanceApi, type RequestSummary } from "../features/maintenance";
import { fetchMiniHouses, type MiniHouse } from "../features/minihouse";
import { listOccupancies, type OccupancyRecord } from "../features/occupancy";
import { createRoomApi, type Room } from "../features/room";
import { paymentApi, type PaymentRecord } from "../features/payment";
import { t } from "../shared/i18n/language";

// Data of the owner dashboard. It reads each feature only through its public index and aggregates on the client;
// a source that fails is reported per section instead of failing the whole page.

export type Source = "houses" | "rooms" | "occupancies" | "invoices" | "contracts" | "payments" | "maintenance";

export interface DashboardSources {
  houses: MiniHouse[];
  rooms: Room[];
  occupancies: OccupancyRecord[];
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

export function useDashboardData(houseId?: string, selectedPeriod?: string) {
  const { getAccessToken, authFetch } = useAuth();
  const [portfolio, setPortfolio] = useState<DashboardSources>({
    houses: [], rooms: [], occupancies: [], invoices: [], contracts: [], payments: [], requests: [],
  });
  const [failed, setFailed] = useState<Source[]>([]);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let mounted = true;
    (async () => {
      const token = getAccessToken().then((value) => {
        if (!value) throw new Error(t("Phiên đăng nhập đã hết hạn."));
        return value;
      });
      const maintenance = createMaintenanceApi(authFetch);
      const [houses, invoices, contracts, payments, requests, rooms, occupancies] = await Promise.allSettled([
        token.then((accessToken) => fetchMiniHouses({ myHouses: true }, accessToken)),
        fetchInvoices(authFetch),
        token.then((accessToken) => fetchContracts(accessToken)),
        paymentApi.listPayments(authFetch, { period: "", status: "Pending", miniHouseId: "" }).then((r) => r.data),
        maintenance.listRequests(),
        createRoomApi(authFetch).list(),
        listOccupancies(authFetch),
      ]);
      if (!mounted) return;
      const value = <T,>(r: PromiseSettledResult<T[]>) => (r.status === "fulfilled" ? r.value : []);
      setPortfolio({
        rooms: value(rooms),
        occupancies: value(occupancies),
        houses: value(houses),
        invoices: value(invoices),
        contracts: value(contracts),
        payments: value(payments),
        requests: value(requests),
      });
      const names: [Source, PromiseSettledResult<unknown>][] = [
        ["houses", houses], ["rooms", rooms], ["occupancies", occupancies], ["invoices", invoices], ["contracts", contracts], ["payments", payments], ["maintenance", requests],
      ];
      setFailed(names.filter(([, r]) => r.status === "rejected").map(([n]) => n));
      setLoading(false);
    })();
    return () => {
      mounted = false;
    };
  }, [getAccessToken, authFetch]);

  const sources = useMemo(() => {
    if (!houseId) return portfolio;
    const inHouse = (row: { miniHouseId: string }) => row.miniHouseId === houseId;
    const rooms = portfolio.rooms.filter(inHouse);
    const roomIds = new Set(rooms.map((room) => room.id));
    return {
      houses: portfolio.houses.filter((house) => house.id === houseId),
      rooms,
      occupancies: portfolio.occupancies.filter(inHouse),
      invoices: portfolio.invoices.filter((invoice) => roomIds.has(invoice.roomId)),
      contracts: portfolio.contracts.filter(inHouse),
      payments: portfolio.payments.filter(inHouse),
      requests: portfolio.requests.filter(inHouse),
    };
  }, [houseId, portfolio]);

  const currentMonth = monthKey(new Date());
  const periods = useMemo(() => {
    const months = new Set([
      currentMonth,
      selectedPeriod ?? "",
      ...portfolio.invoices.map((invoice) => invoice.periodMonth),
      ...portfolio.payments.map((payment) => payment.periodMonth),
      ...portfolio.occupancies.map((record) => record.checkInDate.slice(0, 7)),
      ...portfolio.requests.map((request) => request.createdAt.slice(0, 7)),
    ]);
    return [...months].filter((month) => VALID_MONTH.test(month)).sort().reverse();
  }, [portfolio, currentMonth, selectedPeriod]);
  const summary = useMemo(() => summarize(sources, selectedPeriod), [sources, selectedPeriod]);
  // Invoice responses identify only the room. Without rooms a property's invoices cannot be attributed reliably.
  const sectionFailures = houseId && failed.includes("rooms") && !failed.includes("invoices")
    ? [...failed, "invoices" as const] : failed;
  return { loading, failed: sectionFailures, sources, summary, houses: portfolio.houses, periods };
}

const VALID_MONTH = /^\d{4}-(0[1-9]|1[0-2])$/;

function summarize({ houses, invoices, contracts, payments, requests }: DashboardSources, selectedPeriod?: string) {
  const today = new Date();
  const totalRooms = houses.reduce((sum, h) => sum + (h.roomCount || 0), 0);
  const occupiedRooms = houses.reduce((sum, h) => sum + (h.occupiedRooms || 0), 0);

  const billable = invoices.filter((i) => i.status !== "DRAFT");
  // The dashboard follows the latest billed period, so it stays meaningful between billing runs.
  const latestBilled = billable.map((invoice) => invoice.periodMonth).filter((month) => VALID_MONTH.test(month)).sort().at(-1);
  const period = selectedPeriod && VALID_MONTH.test(selectedPeriod) ? selectedPeriod : (latestBilled ?? monthKey(today));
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
  return long ? t("Tháng {0}/{1}", Number(month), year) : `T${Number(month)}/${year.slice(2)}`;
}
