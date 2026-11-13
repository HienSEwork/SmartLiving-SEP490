import { useCallback, useEffect, useMemo, useState, type ReactNode } from "react";
import { Link } from "react-router-dom";
import { Droplets, FileText, Home, Receipt, Wallet, Zap } from "lucide-react";
import { useAuth } from "../../../auth";
import { formatVnd } from "../../../minihouse";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { myHomeApi } from "../../data/datasources/myHomeApi";
import {
  CONTRACT_STATUS_LABEL_TEXT,
  DUE_STATUS_LABEL,
  DUE_STATUS_STYLE,
  INVOICE_STATUS_LABEL,
  PAYMENT_METHOD_LABEL,
  PAYMENT_STATUS_LABEL,
  UTILITY_LABEL,
  UTILITY_UNIT,
  periodText,
  type MyDue,
  type MyHome,
  type MyUtilities,
} from "../../domain/entities/myHome";

export type ResidentHomeTab = "overview" | "bills" | "payments" | "utilities";

const TABS: { id: ResidentHomeTab; label: string; icon: typeof Home }[] = [
  { id: "overview", label: "Tổng quan", icon: Home },
  { id: "bills", label: "Hoá đơn cần thanh toán", icon: Receipt },
  { id: "payments", label: "Lịch sử thanh toán", icon: Wallet },
  { id: "utilities", label: "Điện nước", icon: Zap },
];

const date = (value: string | null) => (value ? new Date(`${value.slice(0, 10)}T00:00:00`).toLocaleDateString("vi-VN") : "—");
const dateTime = (value: string) => new Date(value.endsWith("Z") ? value : `${value}Z`).toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" });
const OWING = ["Unpaid", "PartiallyPaid", "Overdue"];

/** Resident home: my room, the bills still to pay, my payment history and the electricity and water of my room. */
export function ResidentHomePage({ initialTab = "overview" }: { initialTab?: ResidentHomeTab }) {
  const { getAccessToken } = useAuth();
  const [tab, setTab] = useState<ResidentHomeTab>(initialTab);
  const [home, setHome] = useState<MyHome>();
  const [dues, setDues] = useState<MyDue[]>([]);
  const [utilities, setUtilities] = useState<MyUtilities>({ readings: [], invoices: [] });
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>();

  useEffect(() => setTab(initialTab), [initialTab]);

  const load = useCallback(async () => {
    setLoading(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      const [h, d, u] = await Promise.all([myHomeApi.home(token), myHomeApi.dues(token), myHomeApi.utilities(token)]);
      setHome(h);
      setDues(d);
      setUtilities(u);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, [getAccessToken]);

  useEffect(() => { void load(); }, [load]);

  const toPay = useMemo(() => dues.filter((d) => OWING.includes(d.status)).sort((a, b) => a.dueDate.localeCompare(b.dueDate)), [dues]);
  const payments = useMemo(
    () => dues.flatMap((d) => d.payments.map((p) => ({ ...p, period: d.periodMonth, roomCode: d.roomCode }))).sort((a, b) => b.paidAt.localeCompare(a.paidAt)),
    [dues],
  );

  return (
    <div className="space-y-6">
      <header>
        <h1 className="text-2xl font-bold text-slate-900 sm:text-3xl">{home?.fullName ? `Xin chào, ${home.fullName}` : "Phòng của tôi"}</h1>
        <p className="mt-1 text-sm text-slate-500">
          {home?.roomCode ? `Phòng ${home.roomCode} · ${home.miniHouseName}` : "Phòng ở, hoá đơn, thanh toán và điện nước của bạn."}
        </p>
      </header>

      <div role="tablist" aria-label="Phòng của tôi" className="flex gap-1 overflow-x-auto rounded-2xl border border-slate-200 bg-white p-1.5">
        {TABS.map(({ id, label, icon: Icon }) => (
          <button key={id} type="button" role="tab" aria-selected={tab === id} onClick={() => setTab(id)}
            className={`flex shrink-0 items-center gap-2 rounded-xl px-4 py-2 text-sm font-semibold transition ${tab === id ? "bg-blue-600 text-white" : "text-slate-600 hover:bg-slate-50"}`}>
            <Icon className="h-4 w-4" aria-hidden="true" /> {label}
            {id === "bills" && toPay.length > 0 && (
              <span className={`rounded-full px-1.5 text-[11px] ${tab === id ? "bg-white/25" : "bg-rose-100 text-rose-700"}`}>{toPay.length}</span>
            )}
          </button>
        ))}
      </div>

      {error && (
        <div role="alert" className="flex items-center justify-between rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
          <button type="button" onClick={() => void load()} className="font-semibold hover:underline">Thử lại</button>
        </div>
      )}

      {loading ? (
        <div className="space-y-3">{[1, 2, 3].map((i) => <div key={i} className="h-24 animate-pulse rounded-2xl bg-slate-100" />)}</div>
      ) : (
        <>
          {tab === "overview" && home && <Overview home={home} onOpen={setTab} />}
          {tab === "bills" && <Bills dues={toPay} />}
          {tab === "payments" && <PaymentHistory payments={payments} />}
          {tab === "utilities" && <Utilities data={utilities} />}
        </>
      )}
    </div>
  );
}

const card = "rounded-2xl border border-slate-200 bg-white p-5";

function Stat({ label, value, hint, tone }: { label: string; value: ReactNode; hint?: string; tone?: "danger" }) {
  return (
    <div className={card}>
      <p className="text-xs font-semibold uppercase tracking-wide text-slate-500">{label}</p>
      <p className={`mt-2 text-2xl font-extrabold tabular-nums [overflow-wrap:anywhere] ${tone === "danger" ? "text-rose-700" : "text-slate-900"}`}>{value}</p>
      {hint && <p className="mt-1 text-xs text-slate-500">{hint}</p>}
    </div>
  );
}

function Empty({ children }: { children: ReactNode }) {
  return <div className="rounded-2xl border border-slate-200 bg-white px-6 py-14 text-center text-sm text-slate-500">{children}</div>;
}

function Overview({ home, onOpen }: { home: MyHome; onOpen: (tab: ResidentHomeTab) => void }) {
  if (!home.roomCode) {
    return <Empty>Bạn chưa được xếp phòng. Chủ trọ sẽ thêm bạn vào phòng khi làm thủ tục thuê.</Empty>;
  }
  return (
    <div className="space-y-6">
      <section className="grid gap-4 sm:grid-cols-2 xl:grid-cols-4" aria-label="Chỉ số chính">
        <Stat label="Còn phải trả" value={formatVnd(home.unpaidAmount)} tone={home.overdueCount ? "danger" : undefined}
          hint={home.unpaidCount ? `${home.unpaidCount} khoản${home.overdueCount ? ` · ${home.overdueCount} quá hạn` : ""}` : "Bạn đã thanh toán đủ"} />
        <Stat label="Hạn gần nhất" value={date(home.nextDueDate)} hint={home.nextDueDate ? "Khoản chưa thanh toán sớm nhất" : "Không có khoản nào đến hạn"} />
        <Stat label="Tiền phòng" value={home.monthlyRent === null ? "—" : formatVnd(home.monthlyRent)} hint="Mỗi tháng" />
        <Stat label="Tiền cọc" value={home.depositAmount === null ? "—" : formatVnd(home.depositAmount)} hint="Theo hợp đồng" />
      </section>

      <div className="grid gap-6 lg:grid-cols-2">
        <section className={card}>
          <h2 className="flex items-center gap-2 font-semibold text-slate-900"><Home className="h-4 w-4 text-blue-600" aria-hidden="true" /> Phòng đang ở</h2>
          <dl className="mt-4 grid gap-4 text-sm sm:grid-cols-2">
            <Info label="Phòng" value={home.roomCode} />
            <Info label="Nhà trọ" value={home.miniHouseName} />
            <Info label="Địa chỉ" value={home.miniHouseAddress} />
            <Info label="Ngày vào ở" value={date(home.checkInDate)} />
            <Info label="Tình trạng" value={home.stayStatus === "Active" ? "Đang ở" : "Chờ nhận phòng"} />
            <Info label="Người đại diện phòng" value={home.isRepresentative ? "Bạn là người đại diện" : "Không"} />
          </dl>
        </section>
        <section className={card}>
          <h2 className="flex items-center gap-2 font-semibold text-slate-900"><FileText className="h-4 w-4 text-blue-600" aria-hidden="true" /> Hợp đồng thuê</h2>
          {home.contractNo ? (
            <dl className="mt-4 grid gap-4 text-sm sm:grid-cols-2">
              <Info label="Số hợp đồng" value={home.contractNo} />
              <Info label="Trạng thái" value={CONTRACT_STATUS_LABEL_TEXT[home.contractStatus ?? ""] ?? home.contractStatus} />
              <Info label="Hết hạn" value={date(home.contractEndDate)} />
            </dl>
          ) : (
            <p className="mt-4 text-sm text-slate-500">Chưa có hợp đồng thuê đang hiệu lực.</p>
          )}
        </section>
      </div>

      <div className="flex flex-wrap gap-3 text-sm">
        <button type="button" onClick={() => onOpen("bills")} className="rounded-lg bg-blue-600 px-4 py-2.5 font-semibold text-white hover:bg-blue-700">Xem hoá đơn cần thanh toán</button>
        <button type="button" onClick={() => onOpen("utilities")} className="rounded-lg border border-slate-300 bg-white px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50">Điện nước tháng này</button>
        <Link to="/my-maintenance" className="rounded-lg border border-slate-300 bg-white px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50">Báo sự cố</Link>
      </div>
    </div>
  );
}

function Info({ label, value }: { label: string; value: string | null }) {
  return (
    <div>
      <dt className="text-xs font-medium text-slate-500">{label}</dt>
      <dd className="mt-0.5 font-medium text-slate-900">{value || "—"}</dd>
    </div>
  );
}

function Bills({ dues }: { dues: MyDue[] }) {
  if (dues.length === 0) return <Empty>Bạn không có khoản nào cần thanh toán.</Empty>;
  return (
    <ul className="space-y-4">
      {dues.map((d) => (
        <li key={d.id} className={card}>
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div>
              <h2 className="font-semibold text-slate-900">{periodText(d.periodMonth)} · phòng {d.roomCode}</h2>
              <p className="text-xs text-slate-500">Hợp đồng {d.contractNo} · hạn thanh toán {date(d.dueDate)}</p>
            </div>
            <span className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ${DUE_STATUS_STYLE[d.status] ?? "bg-slate-100 text-slate-700"}`}>{DUE_STATUS_LABEL[d.status] ?? d.status}</span>
          </div>
          <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-4">
            <Info label="Tiền phòng" value={formatVnd(d.rentAmount)} />
            <Info label="Điện nước" value={formatVnd(d.utilityAmount)} />
            <Info label="Phí sửa chữa" value={formatVnd(d.otherAmount)} />
            <Info label="Đã trả" value={formatVnd(d.paidAmount)} />
          </dl>
          <p className="mt-4 flex items-baseline justify-between border-t border-slate-100 pt-3 text-sm">
            <span className="text-slate-500">Còn phải trả</span>
            <span className={`text-xl font-extrabold tabular-nums ${d.status === "Overdue" ? "text-rose-700" : "text-slate-900"}`}>{formatVnd(d.remainingAmount)}</span>
          </p>
        </li>
      ))}
      <li className="px-1 text-xs text-slate-500">Thanh toán trực tiếp cho chủ trọ; chủ trọ sẽ xác nhận và khoản này sẽ chuyển sang lịch sử thanh toán.</li>
    </ul>
  );
}

function PaymentHistory({ payments }: { payments: (MyDue["payments"][number] & { period: string; roomCode: string })[] }) {
  const page = usePagination(payments, 10);
  if (payments.length === 0) return <Empty>Chưa có lần thanh toán nào.</Empty>;
  return (
    <div className="space-y-3">
      <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
        <div className="overflow-x-auto">
          <table className="w-full min-w-[640px] text-left text-sm">
            <thead className="bg-slate-50 text-xs font-semibold text-slate-500">
              <tr>
                <th className="px-4 py-3">Thời gian</th>
                <th className="px-4 py-3">Kỳ</th>
                <th className="px-4 py-3">Hình thức</th>
                <th className="px-4 py-3 text-right">Số tiền</th>
                <th className="px-4 py-3">Trạng thái</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {page.items.map((p) => (
                <tr key={p.id}>
                  <td className="whitespace-nowrap px-4 py-3 text-slate-600">{dateTime(p.paidAt)}</td>
                  <td className="px-4 py-3 text-slate-900">{periodText(p.period)} · {p.roomCode}</td>
                  <td className="px-4 py-3 text-slate-600">{PAYMENT_METHOD_LABEL[p.method] ?? p.method}{p.referenceCode ? ` · ${p.referenceCode}` : ""}</td>
                  <td className="whitespace-nowrap px-4 py-3 text-right font-semibold tabular-nums text-slate-900">{formatVnd(p.amount)}</td>
                  <td className="px-4 py-3 text-slate-600">{PAYMENT_STATUS_LABEL[p.status] ?? p.status}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      </div>
      <Pagination state={page} unit="lần thanh toán" />
    </div>
  );
}

function Utilities({ data }: { data: MyUtilities }) {
  const periods = useMemo(() => [...new Set(data.readings.map((r) => r.periodMonth))], [data.readings]);
  const readingPage = usePagination(periods, 6);
  if (data.readings.length === 0 && data.invoices.length === 0) return <Empty>Chưa có chỉ số điện nước cho phòng của bạn.</Empty>;
  return (
    <div className="space-y-6">
      <section className={card}>
        <h2 className="font-semibold text-slate-900">Chỉ số điện nước theo kỳ</h2>
        <div className="mt-4 overflow-x-auto">
          <table className="w-full min-w-[560px] text-left text-sm">
            <thead className="text-xs font-semibold text-slate-500">
              <tr>
                <th className="py-2 pr-4">Kỳ</th>
                <th className="py-2 pr-4">Loại</th>
                <th className="py-2 pr-4 text-right">Số cũ</th>
                <th className="py-2 pr-4 text-right">Số mới</th>
                <th className="py-2 text-right">Tiêu thụ</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100 tabular-nums">
              {readingPage.items.flatMap((period) =>
                data.readings.filter((r) => r.periodMonth === period).map((r) => (
                  <tr key={r.id}>
                    <td className="py-2.5 pr-4 text-slate-700">{periodText(r.periodMonth)}</td>
                    <td className="py-2.5 pr-4">
                      <span className="inline-flex items-center gap-1.5 text-slate-900">
                        {r.utilityType === "Water" ? <Droplets className="h-4 w-4 text-sky-600" aria-hidden="true" /> : <Zap className="h-4 w-4 text-amber-600" aria-hidden="true" />}
                        {UTILITY_LABEL[r.utilityType] ?? r.utilityType}
                      </span>
                    </td>
                    <td className="py-2.5 pr-4 text-right text-slate-500">{r.previousIndex.toLocaleString("vi-VN")}</td>
                    <td className="py-2.5 pr-4 text-right text-slate-900">{r.currentIndex.toLocaleString("vi-VN")}</td>
                    <td className="py-2.5 text-right font-semibold text-slate-900">{r.consumption.toLocaleString("vi-VN")} {UTILITY_UNIT[r.utilityType] ?? ""}</td>
                  </tr>
                )),
              )}
            </tbody>
          </table>
        </div>
        <Pagination state={readingPage} unit="kỳ" className="mt-3" />
      </section>

      <section className={card}>
        <h2 className="font-semibold text-slate-900">Hoá đơn điện nước</h2>
        {data.invoices.length === 0 ? (
          <p className="mt-3 text-sm text-slate-500">Chưa có hoá đơn điện nước nào được phát hành.</p>
        ) : (
          <ul className="mt-4 space-y-4">
            {data.invoices.map((i) => (
              <li key={i.id} className="rounded-xl border border-slate-200 p-4">
                <div className="flex flex-wrap items-center justify-between gap-2">
                  <p className="font-semibold text-slate-900">{periodText(i.periodMonth)} · {i.invoiceNo}</p>
                  <span className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ${i.status === "Paid" ? "bg-emerald-50 text-emerald-700" : "bg-amber-50 text-amber-700"}`}>{INVOICE_STATUS_LABEL[i.status] ?? i.status}</span>
                </div>
                <ul className="mt-3 divide-y divide-slate-100 text-sm">
                  {i.items.map((x, index) => (
                    <li key={index} className="flex justify-between gap-3 py-1.5">
                      <span className="text-slate-600">{x.description} ({x.quantity.toLocaleString("vi-VN")} × {formatVnd(x.unitPrice)})</span>
                      <span className="font-medium tabular-nums text-slate-900">{formatVnd(x.amount)}</span>
                    </li>
                  ))}
                </ul>
                <p className="mt-2 flex justify-between border-t border-slate-100 pt-2 text-sm font-semibold text-slate-900">
                  <span>Tổng cộng · hạn {date(i.dueDate)}</span><span className="tabular-nums">{formatVnd(i.totalAmount)}</span>
                </p>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  );
}
