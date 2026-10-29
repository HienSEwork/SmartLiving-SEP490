import { useState, type ReactNode } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../features/auth";
import type { InvoiceStatus } from "../features/billing";
import { PRIORITY_LABEL, STATUS_LABEL, type Priority } from "../features/maintenance";
import { formatVnd } from "../features/minihouse";
import { METHOD_LABELS } from "../features/payment";
import { periodLabel, useDashboardData, type DashboardSummary, type MonthRevenue, type Source } from "./dashboardData";

// Owner / admin overview (CRM-style): headline KPIs, revenue trend, occupancy, and the work queues that need
// action today. Every figure is aggregated from the feature APIs in dashboardData.ts.

// Chart series (validated categorical pair: blue = collected, orange = outstanding).
const SERIES = { collected: "#2a78d6", outstanding: "#eb6834" } as const;

export function DashboardPage() {
  const { user } = useAuth();
  const { loading, failed, summary } = useDashboardData();
  const today = new Date().toLocaleDateString("vi-VN", { weekday: "long", day: "2-digit", month: "2-digit", year: "numeric" });

  return (
    <div className="space-y-6">
      {/* Page header */}
      <header className="flex flex-col gap-4 md:flex-row md:items-end md:justify-between">
        <div>
          <p className="text-xs font-medium capitalize text-slate-500">{today}</p>
          <h1 className="mt-1 text-2xl font-bold text-slate-900">Xin chào, {user?.displayName ?? "chủ trọ"}</h1>
          <p className="mt-1 text-sm text-slate-500">Tình hình nhà trọ của bạn trong kỳ {periodLabel(summary.period, true)}.</p>
        </div>
        <div className="flex flex-wrap gap-2">
          <ActionLink to="/residents" variant="secondary">Thêm cư dân</ActionLink>
          <ActionLink to="/utility" variant="secondary">Ghi chỉ số</ActionLink>
          <ActionLink to="/billing">Lập hoá đơn</ActionLink>
        </div>
      </header>

      {/* KPIs */}
      <section aria-label="Chỉ số chính" className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4">
        <KpiCard
          loading={loading}
          label="Tỷ lệ lấp đầy"
          value={`${summary.occupancyRate}%`}
          detail={`${summary.occupiedRooms}/${summary.totalRooms} phòng đang thuê · ${summary.houseCount} nhà trọ`}
          progress={summary.occupancyRate}
          to="/rooms"
          error={failed.includes("houses")}
        />
        <KpiCard
          loading={loading}
          label={`Đã thu ${periodLabel(summary.period)}`}
          value={formatCompact(summary.collectedThisPeriod)}
          detail={`${summary.collectionRate}% trên ${formatCompact(summary.billedThisPeriod)} đã lập hoá đơn`}
          progress={summary.collectionRate}
          to="/payments"
          error={failed.includes("invoices")}
        />
        <KpiCard
          loading={loading}
          label="Công nợ cần thu"
          value={formatCompact(summary.unpaidAmount)}
          detail={`${summary.unpaid.length} hoá đơn · ${summary.overdueCount} quá hạn`}
          tone={summary.overdueCount ? "critical" : undefined}
          to="/billing"
          error={failed.includes("invoices")}
        />
        <KpiCard
          loading={loading}
          label="Bảo trì đang mở"
          value={String(summary.openRequests.length)}
          detail={`${summary.unassignedRequests} chờ phân công · ${summary.urgentRequests} ưu tiên cao`}
          tone={summary.urgentRequests ? "warning" : undefined}
          to="/maintenance"
          error={failed.includes("maintenance")}
        />
      </section>

      {/* Revenue + occupancy */}
      <div className="grid gap-6 xl:grid-cols-3">
        <Panel title="Doanh thu 6 kỳ gần nhất" subtitle="Theo tổng giá trị hoá đơn của từng kỳ" className="xl:col-span-2"
          action={<Link to="/billing" className="text-xs font-semibold text-blue-700 hover:underline">Chi tiết</Link>}>
          <SourceState loading={loading} failed={failed} source="invoices" empty={!summary.revenue.some((m) => m.collected || m.outstanding)}
            emptyText="Chưa có hoá đơn nào trong 6 kỳ gần nhất.">
            <RevenueChart data={summary.revenue} />
          </SourceState>
        </Panel>

        <Panel title="Lấp đầy theo nhà trọ" subtitle="Phòng đang thuê / tổng số phòng"
          action={<Link to="/minihouses" className="text-xs font-semibold text-blue-700 hover:underline">Quản lý</Link>}>
          <SourceState loading={loading} failed={failed} source="houses" empty={!summary.occupancyByHouse.length}
            emptyText="Bạn chưa khai báo nhà trọ nào." emptyAction={<ActionLink to="/minihouses">Thêm nhà trọ</ActionLink>}>
            <OccupancyList rows={summary.occupancyByHouse} />
          </SourceState>
        </Panel>
      </div>

      {/* Work queues */}
      <div className="grid gap-6 xl:grid-cols-3">
        <Panel title="Hoá đơn cần thu" subtitle="Quá hạn hiển thị trước" className="xl:col-span-2"
          action={<Link to="/billing" className="text-xs font-semibold text-blue-700 hover:underline">Xem tất cả</Link>} flush>
          <SourceState loading={loading} failed={failed} source="invoices" empty={!summary.unpaid.length} emptyText="Tất cả hoá đơn đã được thanh toán.">
            <InvoiceTable rows={summary.unpaid.slice(0, 6)} />
          </SourceState>
        </Panel>

        <Panel title="Thanh toán chờ xác nhận" subtitle="Cư dân báo đã chuyển khoản"
          action={<Link to="/payments" className="text-xs font-semibold text-blue-700 hover:underline">Xác nhận</Link>}>
          <SourceState loading={loading} failed={failed} source="payments" empty={!summary.pendingPayments.length} emptyText="Không có giao dịch nào chờ xác nhận.">
            <ul className="divide-y divide-slate-100">
              {summary.pendingPayments.slice(0, 5).map((p) => (
                <li key={p.id}>
                  <Link to={`/payments?due=${p.monthlyDueId}`} className="flex items-center justify-between gap-3 py-2.5 hover:bg-slate-50">
                    <div className="min-w-0">
                      <p className="truncate text-sm font-semibold text-slate-900">{p.residentName}</p>
                      <p className="truncate text-xs text-slate-500">
                        Phòng {p.roomCode.replace(/^Phòng\s*/i, "")} · {p.referenceCode ?? METHOD_LABELS[p.method]}
                      </p>
                    </div>
                    <span className="shrink-0 text-sm font-bold tabular-nums text-slate-900">{formatVnd(p.amount)}</span>
                  </Link>
                </li>
              ))}
            </ul>
          </SourceState>
        </Panel>
      </div>

      <div className="grid gap-6 lg:grid-cols-2">
        <Panel title="Bảo trì cần xử lý" subtitle="Sắp xếp theo mức ưu tiên"
          action={<Link to="/maintenance" className="text-xs font-semibold text-blue-700 hover:underline">Bảng xử lý</Link>}>
          <SourceState loading={loading} failed={failed} source="maintenance" empty={!summary.openRequests.length} emptyText="Không có yêu cầu sửa chữa nào đang mở.">
            <ul className="divide-y divide-slate-100">
              {summary.openRequests.slice(0, 5).map((r) => (
                <li key={r.id} className="flex items-center justify-between gap-3 py-2.5">
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-slate-900">{r.title}</p>
                    <p className="truncate text-xs text-slate-500">
                      {r.miniHouseName} · Phòng {r.roomCode} · {STATUS_LABEL[r.status]}
                    </p>
                  </div>
                  <PriorityBadge priority={r.priority} />
                </li>
              ))}
            </ul>
          </SourceState>
        </Panel>

        <Panel title="Hợp đồng sắp hết hạn" subtitle="Trong 60 ngày tới"
          action={<Link to="/contracts" className="text-xs font-semibold text-blue-700 hover:underline">Hợp đồng</Link>}>
          <SourceState loading={loading} failed={failed} source="contracts" empty={!summary.expiringContracts.length} emptyText="Không có hợp đồng nào sắp hết hạn.">
            <ul className="divide-y divide-slate-100">
              {summary.expiringContracts.slice(0, 5).map((c) => (
                <li key={c.id} className="flex items-center justify-between gap-3 py-2.5">
                  <div className="min-w-0">
                    <p className="truncate text-sm font-semibold text-slate-900">{c.residentName}</p>
                    <p className="truncate text-xs text-slate-500">
                      {c.contractNo} · {c.roomCode} · hết hạn {formatDate(c.endDate)}
                    </p>
                  </div>
                  <span className={`shrink-0 rounded-full px-2.5 py-0.5 text-xs font-semibold ${
                    c.daysLeft <= 15 ? "bg-rose-50 text-rose-700" : "bg-amber-50 text-amber-700"
                  }`}>
                    {c.daysLeft < 0 ? "Đã hết hạn" : `Còn ${c.daysLeft} ngày`}
                  </span>
                </li>
              ))}
            </ul>
          </SourceState>
        </Panel>
      </div>
    </div>
  );
}

/* ---------- Building blocks ---------- */

function ActionLink({ to, children, variant = "primary" }: { to: string; children: ReactNode; variant?: "primary" | "secondary" }) {
  return (
    <Link
      to={to}
      className={
        variant === "primary"
          ? "inline-flex items-center rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-blue-700"
          : "inline-flex items-center rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-700 hover:border-blue-300 hover:text-blue-700"
      }
    >
      {children}
    </Link>
  );
}

function Panel({ title, subtitle, action, className = "", flush, children }: {
  title: string;
  subtitle?: string;
  action?: ReactNode;
  className?: string;
  /** Content runs edge to edge (tables). */
  flush?: boolean;
  children: ReactNode;
}) {
  return (
    <section className={`flex min-w-0 flex-col rounded-xl border border-slate-200 bg-white shadow-sm ${className}`}>
      <div className="flex items-start justify-between gap-4 border-b border-slate-100 px-5 py-4">
        <div>
          <h2 className="text-sm font-bold text-slate-900">{title}</h2>
          {subtitle && <p className="mt-0.5 text-xs text-slate-500">{subtitle}</p>}
        </div>
        {action}
      </div>
      <div className={`flex-1 ${flush ? "" : "px-5 py-4"}`}>{children}</div>
    </section>
  );
}

const SOURCE_LABEL: Record<Source, string> = {
  houses: "nhà trọ",
  invoices: "hoá đơn",
  contracts: "hợp đồng",
  payments: "thanh toán",
  maintenance: "bảo trì",
};

/** Loading / error / empty states of one panel, so a failing API never blanks the whole dashboard. */
function SourceState({ loading, failed, source, empty, emptyText, emptyAction, children }: {
  loading: boolean;
  failed: Source[];
  source: Source;
  empty: boolean;
  emptyText: string;
  emptyAction?: ReactNode;
  children: ReactNode;
}) {
  if (loading) {
    return (
      <div className="space-y-3 p-1" aria-busy="true">
        {[0, 1, 2].map((i) => <div key={i} className="h-9 animate-pulse rounded-lg bg-slate-100" />)}
      </div>
    );
  }
  if (failed.includes(source)) {
    return (
      <p className="m-4 rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-700" role="alert">
        Không tải được dữ liệu {SOURCE_LABEL[source]}. Vui lòng thử lại sau.
      </p>
    );
  }
  if (empty) {
    return (
      <div className="flex flex-col items-center justify-center gap-3 px-4 py-10 text-center">
        <p className="text-sm text-slate-500">{emptyText}</p>
        {emptyAction}
      </div>
    );
  }
  return <>{children}</>;
}

function KpiCard({ loading, label, value, detail, progress, tone, to, error }: {
  loading: boolean;
  label: string;
  value: string;
  detail: string;
  progress?: number;
  tone?: "warning" | "critical";
  to: string;
  error?: boolean;
}) {
  return (
    <Link to={to} className="group rounded-xl border border-slate-200 bg-white p-5 shadow-sm transition hover:border-blue-300 hover:shadow-md">
      <div className="flex items-center justify-between">
        <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">{label}</p>
        {tone && !loading && !error && (
          <span className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 text-[11px] font-semibold ${
            tone === "critical" ? "bg-rose-50 text-rose-700" : "bg-amber-50 text-amber-700"
          }`}>
            <svg className="h-3 w-3" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5} aria-hidden="true">
              <path d="M12 8v5m0 3.5h.01" />
            </svg>
            Cần xử lý
          </span>
        )}
      </div>
      {loading ? (
        <div className="mt-3 space-y-2">
          <div className="h-8 w-24 animate-pulse rounded bg-slate-100" />
          <div className="h-3 w-40 animate-pulse rounded bg-slate-100" />
        </div>
      ) : error ? (
        <p className="mt-3 text-sm text-rose-600">Không tải được dữ liệu</p>
      ) : (
        <>
          <p className="mt-2 text-3xl font-extrabold tabular-nums tracking-tight text-slate-900">{value}</p>
          {progress !== undefined && (
            <div className="mt-3 h-1.5 overflow-hidden rounded-full bg-slate-100" role="progressbar" aria-valuenow={progress} aria-valuemin={0} aria-valuemax={100} aria-label={label}>
              <div className="h-full rounded-full bg-blue-600" style={{ width: `${Math.min(progress, 100)}%` }} />
            </div>
          )}
          <p className="mt-2 text-xs text-slate-500">{detail}</p>
        </>
      )}
    </Link>
  );
}

/* ---------- Revenue chart: stacked columns, one y-axis, hover tooltip, table view ---------- */

function RevenueChart({ data }: { data: MonthRevenue[] }) {
  const [hover, setHover] = useState<number | null>(null);
  const [asTable, setAsTable] = useState(false);
  const max = niceMax(Math.max(...data.map((m) => m.collected + m.outstanding), 1));
  const ticks = [0, 0.25, 0.5, 0.75, 1].map((f) => f * max);

  return (
    <div>
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <ul className="flex items-center gap-4 text-xs text-slate-600">
          <LegendItem color={SERIES.collected} label="Đã thu" />
          <LegendItem color={SERIES.outstanding} label="Chưa thu" />
        </ul>
        <button type="button" onClick={() => setAsTable((v) => !v)} className="text-xs font-semibold text-slate-500 hover:text-blue-700">
          {asTable ? "Xem biểu đồ" : "Xem dạng bảng"}
        </button>
      </div>

      {asTable ? (
        <table className="w-full text-sm">
          <thead>
            <tr className="border-b border-slate-200 text-left text-xs text-slate-500">
              <th className="py-2 font-semibold">Kỳ</th>
              <th className="py-2 text-right font-semibold">Đã thu</th>
              <th className="py-2 text-right font-semibold">Chưa thu</th>
              <th className="py-2 text-right font-semibold">Tổng</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100 tabular-nums">
            {data.map((m) => (
              <tr key={m.period}>
                <td className="py-2 text-slate-700">{periodLabel(m.period, true)}</td>
                <td className="py-2 text-right text-slate-900">{formatVnd(m.collected)}</td>
                <td className="py-2 text-right text-slate-900">{formatVnd(m.outstanding)}</td>
                <td className="py-2 text-right font-semibold text-slate-900">{formatVnd(m.collected + m.outstanding)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      ) : (
        <div className="relative h-64 pl-12">
          {/* Recessive grid and y-axis labels */}
          {ticks.map((t) => (
            <div key={t} className="absolute left-12 right-0 border-t border-slate-100" style={{ bottom: `${32 + (t / max) * 224}px` }}>
              <span className="absolute -left-12 -translate-y-1/2 text-[11px] tabular-nums text-slate-400">{formatAxis(t)}</span>
            </div>
          ))}
          <div className="absolute inset-y-0 left-12 right-0 flex items-stretch gap-3 sm:gap-6">
            {data.map((m, i) => {
              const total = m.collected + m.outstanding;
              return (
                <div
                  key={m.period}
                  className="relative flex flex-1 flex-col justify-end"
                  onMouseEnter={() => setHover(i)}
                  onMouseLeave={() => setHover(null)}
                  onFocus={() => setHover(i)}
                  onBlur={() => setHover(null)}
                  tabIndex={0}
                  aria-label={`${periodLabel(m.period, true)}: đã thu ${formatVnd(m.collected)}, chưa thu ${formatVnd(m.outstanding)}`}
                >
                  <div className="mx-auto flex h-[224px] w-full max-w-[44px] flex-col justify-end gap-[2px]">
                    {m.outstanding > 0 && (
                      <div className="rounded-t-[4px] transition-opacity" style={{ height: `${(m.outstanding / max) * 100}%`, background: SERIES.outstanding, opacity: hover === null || hover === i ? 1 : 0.45 }} />
                    )}
                    {m.collected > 0 && (
                      <div className={`transition-opacity ${m.outstanding > 0 ? "" : "rounded-t-[4px]"}`} style={{ height: `${(m.collected / max) * 100}%`, background: SERIES.collected, opacity: hover === null || hover === i ? 1 : 0.45 }} />
                    )}
                  </div>
                  <span className="flex h-8 items-center justify-center text-[11px] font-medium text-slate-500">{periodLabel(m.period)}</span>

                  {hover === i && (
                    <div className="pointer-events-none absolute left-1/2 z-10 w-48 -translate-x-1/2 rounded-lg border border-slate-200 bg-white p-3 text-xs shadow-lg" style={{ bottom: `${32 + (total / max) * 224 + 8}px` }}>
                      <p className="font-bold text-slate-900">{periodLabel(m.period, true)}</p>
                      <TooltipRow color={SERIES.collected} label="Đã thu" value={formatVnd(m.collected)} />
                      <TooltipRow color={SERIES.outstanding} label="Chưa thu" value={formatVnd(m.outstanding)} />
                      <p className="mt-1.5 flex justify-between border-t border-slate-100 pt-1.5 font-semibold text-slate-900">
                        <span>Tổng</span><span className="tabular-nums">{formatVnd(total)}</span>
                      </p>
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}

function LegendItem({ color, label }: { color: string; label: string }) {
  return (
    <li className="flex items-center gap-1.5">
      <span className="h-2.5 w-2.5 rounded-sm" style={{ background: color }} aria-hidden="true" />
      {label}
    </li>
  );
}

function TooltipRow({ color, label, value }: { color: string; label: string; value: string }) {
  return (
    <p className="mt-1 flex items-center justify-between gap-3 text-slate-600">
      <span className="flex items-center gap-1.5">
        <span className="h-2 w-2 rounded-sm" style={{ background: color }} aria-hidden="true" />
        {label}
      </span>
      <span className="tabular-nums text-slate-900">{value}</span>
    </p>
  );
}

/* ---------- Occupancy per Mini-House ---------- */

function OccupancyList({ rows }: { rows: DashboardSummary["occupancyByHouse"] }) {
  return (
    <ul className="space-y-4">
      {rows.slice(0, 6).map((h) => {
        const rate = h.total ? Math.round((h.occupied / h.total) * 100) : 0;
        return (
          <li key={h.id}>
            <div className="flex items-baseline justify-between gap-3 text-sm">
              <span className="truncate font-semibold text-slate-800">{h.name}</span>
              <span className="shrink-0 tabular-nums text-xs text-slate-500">
                {h.occupied}/{h.total} · <span className="font-semibold text-slate-900">{rate}%</span>
              </span>
            </div>
            <div className="mt-1.5 h-2 overflow-hidden rounded-full bg-slate-100">
              <div className="h-full rounded-full" style={{ width: `${rate}%`, background: SERIES.collected }} />
            </div>
          </li>
        );
      })}
    </ul>
  );
}

/* ---------- Unpaid invoices ---------- */

const INVOICE_STATUS: Record<InvoiceStatus, { label: string; className: string }> = {
  OVERDUE: { label: "Quá hạn", className: "bg-rose-50 text-rose-700 ring-rose-200" },
  UNPAID: { label: "Chưa thanh toán", className: "bg-amber-50 text-amber-700 ring-amber-200" },
  PAID: { label: "Đã thanh toán", className: "bg-emerald-50 text-emerald-700 ring-emerald-200" },
  DRAFT: { label: "Nháp", className: "bg-slate-50 text-slate-600 ring-slate-200" },
};

function InvoiceTable({ rows }: { rows: DashboardSummary["unpaid"] }) {
  return (
    <div className="overflow-x-auto">
      <table className="w-full min-w-[640px] text-sm">
        <thead>
          <tr className="border-b border-slate-200 bg-slate-50 text-left text-xs uppercase tracking-wide text-slate-500">
            <th className="px-5 py-2.5 font-semibold">Hoá đơn</th>
            <th className="px-3 py-2.5 font-semibold">Cư dân</th>
            <th className="px-3 py-2.5 font-semibold">Kỳ</th>
            <th className="px-3 py-2.5 font-semibold">Hạn đóng</th>
            <th className="px-3 py-2.5 text-right font-semibold">Số tiền</th>
            <th className="px-5 py-2.5 font-semibold">Trạng thái</th>
          </tr>
        </thead>
        <tbody className="divide-y divide-slate-100">
          {rows.map((i) => {
            const status = INVOICE_STATUS[i.status];
            return (
              <tr key={i.id} className="hover:bg-slate-50">
                <td className="px-5 py-3">
                  <p className="whitespace-nowrap font-semibold text-slate-900">{i.invoiceNo}</p>
                  <p className="text-xs text-slate-500">{i.roomCode}</p>
                </td>
                <td className="px-3 py-3">
                  <p className="whitespace-nowrap text-slate-800">{i.residentName}</p>
                  <p className="text-xs text-slate-500">{i.residentPhone}</p>
                </td>
                <td className="px-3 py-3 text-slate-700">{periodLabel(i.periodMonth)}</td>
                <td className="px-3 py-3 tabular-nums text-slate-700">{formatDate(i.dueDate)}</td>
                <td className="px-3 py-3 text-right font-semibold tabular-nums text-slate-900">{formatVnd(i.totalAmount)}</td>
                <td className="px-5 py-3">
                  <span className={`inline-flex items-center gap-1 whitespace-nowrap rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset ${status.className}`}>
                    <svg className="h-3 w-3" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5} aria-hidden="true">
                      {i.status === "OVERDUE" ? <path d="M12 8v5m0 3.5h.01" /> : <path d="M12 7v5l3 2" />}
                    </svg>
                    {status.label}
                  </span>
                </td>
              </tr>
            );
          })}
        </tbody>
      </table>
    </div>
  );
}

const PRIORITY_STYLE: Record<Priority, string> = {
  Urgent: "bg-rose-50 text-rose-700",
  High: "bg-orange-50 text-orange-700",
  Medium: "bg-sky-50 text-sky-700",
  Low: "bg-slate-100 text-slate-600",
};

function PriorityBadge({ priority }: { priority: Priority }) {
  return (
    <span className={`shrink-0 rounded-full px-2.5 py-0.5 text-xs font-semibold ${PRIORITY_STYLE[priority]}`}>
      {PRIORITY_LABEL[priority]}
    </span>
  );
}

/* ---------- Formatting ---------- */

function formatCompact(value: number) {
  if (value >= 1e9) return `${(value / 1e9).toLocaleString("vi-VN", { maximumFractionDigits: 2 })} tỷ`;
  if (value >= 1e6) return `${(value / 1e6).toLocaleString("vi-VN", { maximumFractionDigits: 1 })} tr`;
  return formatVnd(value);
}

function formatAxis(value: number) {
  if (value === 0) return "0";
  if (value >= 1e9) return `${(value / 1e9).toLocaleString("vi-VN", { maximumFractionDigits: 1 })} tỷ`;
  return `${(value / 1e6).toLocaleString("vi-VN", { maximumFractionDigits: 1 })} tr`;
}

/** Round the axis maximum up to 1, 2, 2.5 or 5 × 10ⁿ so the gridlines land on readable values. */
function niceMax(value: number) {
  const exp = 10 ** Math.floor(Math.log10(value));
  const step = [1, 2, 2.5, 5, 10].find((s) => s * exp >= value) ?? 10;
  return step * exp;
}

function formatDate(value: string) {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString("vi-VN", { day: "2-digit", month: "2-digit", year: "numeric" });
}
