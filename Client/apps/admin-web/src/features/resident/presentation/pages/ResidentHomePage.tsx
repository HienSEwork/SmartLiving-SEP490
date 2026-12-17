import { WorkspaceHeading, DetailList } from "../../../../shared/ui/WorkspaceUi";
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
  type MyAccountLink,
  type MyDue,
  type MyHome,
  type MyUtilities,
} from "../../domain/entities/myHome";
import { formatDate, formatDateTime } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

export type ResidentHomeTab = "overview" | "bills" | "payments" | "utilities";

const TABS: { id: ResidentHomeTab; label: string; icon: typeof Home }[] = [
  { id: "overview", label: t("Phòng ở"), icon: Home },
  { id: "bills", label: t("Hoá đơn cần thanh toán"), icon: Receipt },
  { id: "payments", label: t("Lịch sử thanh toán"), icon: Wallet },
  { id: "utilities", label: t("Điện nước"), icon: Zap },
];

const date = (value: string | null) => formatDate(value?.slice(0, 10));
const dateTime = (value: string) => formatDateTime(value);
const OWING = ["Unpaid", "PartiallyPaid", "Overdue"];

/** Resident home: my room, the bills still to pay, my payment history and the electricity and water of my room. */
export function ResidentHomePage({ initialTab = "overview" }: { initialTab?: ResidentHomeTab }) {
  const { getAccessToken } = useAuth();
  const [tab, setTab] = useState<ResidentHomeTab>(initialTab);
  const [home, setHome] = useState<MyHome>();
  const [dues, setDues] = useState<MyDue[]>([]);
  const [utilities, setUtilities] = useState<MyUtilities>({ readings: [], invoices: [] });
  const [links, setLinks] = useState<MyAccountLink[]>([]);
  const [linkBusy, setLinkBusy] = useState<string>();
  const [linkNotice, setLinkNotice] = useState<string>();
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>();

  useEffect(() => setTab(initialTab), [initialTab]);

  const load = useCallback(async () => {
    setLoading(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      // The link requests are loaded first and on their own: before the resident agrees, the other calls return nothing.
      setLinks(await myHomeApi.accountLinks(token).catch(() => []));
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

  /** UC: the resident agrees to, or refuses, an owner's request to link this account with a resident record. */
  async function answerLink(link: MyAccountLink, accept: boolean) {
    if (linkBusy) return;
    setLinkBusy(link.residentId);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      await (accept ? myHomeApi.acceptLink(token, link.residentId) : myHomeApi.declineLink(token, link.residentId));
      setLinkNotice(accept ? t("Đã liên kết tài khoản. Phòng, hợp đồng và các khoản thanh toán của bạn đã hiển thị.") : t("Đã từ chối yêu cầu liên kết."));
      await load();
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLinkBusy(undefined);
    }
  }
  const pendingLinks = links.filter((l) => l.status === "Pending");

  const toPay = useMemo(() => dues.filter((d) => OWING.includes(d.status)).sort((a, b) => a.dueDate.localeCompare(b.dueDate)), [dues]);
  const payments = useMemo(
    () => dues.flatMap((d) => d.payments.map((p) => ({ ...p, period: d.periodMonth, roomCode: d.roomCode }))).sort((a, b) => b.paidAt.localeCompare(a.paidAt)),
    [dues],
  );

  return (
    <div className="space-y-6">
      <WorkspaceHeading title={tab === "utilities" ? t("Điện nước của tôi") : t("Phòng của tôi")} description={tab === "utilities" ? t("Theo dõi các kỳ ghi chỉ số và hóa đơn điện nước của phòng.") : home?.fullName ? t("Xin chào, {0}.", home.fullName) : t("Phòng ở, hợp đồng và các khoản thanh toán của bạn.")} />

      <div role="tablist" aria-label={t("Phòng của tôi")} className="flex gap-1 overflow-x-auto rounded-2xl border border-slate-200 bg-white p-1.5">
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
          <button type="button" onClick={() => void load()} className="font-semibold hover:underline">{t("Thử lại")}</button>
        </div>
      )}

      {linkNotice && <p role="status" className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">{linkNotice}</p>}

      {pendingLinks.map((link) => (
        <section key={link.residentId} aria-label={t("Yêu cầu liên kết tài khoản")} className="rounded-2xl border border-amber-200 bg-amber-50 p-5">
          <h2 className="text-base font-semibold text-slate-900">{t("Có chủ trọ muốn liên kết tài khoản của bạn")}</h2>
          <p className="mt-1 text-sm text-slate-700">
            {link.ownerName ?? t("Chủ trọ")} {t("muốn liên kết tài khoản này với hồ sơ cư dân")} <b>{link.fullName}</b>
            {link.roomCode ? <> {t("tại phòng")} <b>{link.roomCode}</b></> : null}{link.miniHouseName ? ` · ${link.miniHouseName}` : ""}
            {link.maskedIdentityNo ? t(" (giấy tờ {0})", link.maskedIdentityNo) : ""}.
          </p>
          <p className="mt-1 text-xs text-slate-600">{t("Sau khi đồng ý, bạn xem được phòng, hợp đồng, hoá đơn và gửi yêu cầu sửa chữa. Nếu không quen chủ trọ này, hãy từ chối.")}</p>
          <div className="mt-4 flex flex-wrap gap-2">
            <button type="button" disabled={!!linkBusy} onClick={() => void answerLink(link, true)} className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-60">
              {linkBusy === link.residentId ? t("Đang xử lý…") : t("Đồng ý liên kết")}
            </button>
            <button type="button" disabled={!!linkBusy} onClick={() => void answerLink(link, false)} className="rounded-xl border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-60">
              {t("Từ chối")}
            </button>
          </div>
        </section>
      ))}

      {loading ? (
        <div className="space-y-3">{[1, 2, 3].map((i) => <div key={i} className="h-24 animate-pulse rounded-2xl bg-slate-100" />)}</div>
      ) : (
        <>
          {tab === "overview" && home && <Overview home={home} dues={toPay} onOpen={setTab} />}
          {tab === "bills" && <Bills dues={toPay} />}
          {tab === "payments" && <PaymentHistory payments={payments} />}
          {tab === "utilities" && <Utilities data={utilities} />}
        </>
      )}
    </div>
  );
}

const card = "rounded-2xl border border-slate-200 bg-white p-5";

function Empty({ children }: { children: ReactNode }) {
  return <div className="rounded-2xl border border-slate-200 bg-white px-6 py-14 text-center text-sm text-slate-500">{children}</div>;
}

function Overview({ home, dues, onOpen }: { home: MyHome; dues: MyDue[]; onOpen: (tab: ResidentHomeTab) => void }) {
  if (!home.roomCode && home.lastRoomCode) {
    return (
      <section className={card}>
        <h2 className="text-lg font-semibold">{t("Bạn đã trả phòng {0} ngày {1}", `${home.lastRoomCode} · ${home.lastMiniHouseName ?? ""}`, date(home.leftOn))}</h2>
        <p className="mt-2 text-sm text-slate-600">{t("Tài khoản vẫn dùng được để xem hoá đơn cũ, lịch sử thanh toán và trả khoản còn nợ. Nếu bạn thuê lại, chủ trọ dùng tiếp email này.")}</p>
        {home.unpaidCount > 0 && <p className="mt-4 text-2xl font-bold tabular-nums text-blue-700">{formatVnd(home.unpaidAmount)}<span className="block text-sm font-normal text-slate-600">{t("{0} khoản chưa thanh toán{1}", home.unpaidCount, home.overdueCount ? t(" · {0} quá hạn", home.overdueCount) : "")}</span></p>}
        <div className="mt-5 flex flex-wrap gap-3 text-sm">
          {home.unpaidCount > 0 && <button type="button" onClick={() => onOpen("bills")} className="rounded-lg bg-blue-600 px-4 py-2.5 font-semibold text-white hover:bg-blue-700">{t("Xem hoá đơn cần thanh toán")}</button>}
          <button type="button" onClick={() => onOpen("payments")} className="rounded-lg border border-slate-300 bg-white px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50">{t("Lịch sử thanh toán")}</button>
        </div>
      </section>
    );
  }
  if (!home.roomCode) {
    return <Empty>{t("Bạn chưa được xếp phòng. Chủ trọ sẽ thêm bạn vào phòng khi làm thủ tục thuê.")}</Empty>;
  }
  return (
    <div className="space-y-6">
      <section className="relative isolate overflow-hidden rounded-2xl border border-sky-200 bg-sky-50 p-5 sm:p-7" aria-label={t("Phòng đang ở")}>
        <img src="/loi-ve/dashboard-art/rooms.svg" alt="" className="pointer-events-none absolute -bottom-3 right-1 -z-10 h-36 w-40 opacity-25 sm:right-8 sm:h-full sm:w-1/3 sm:opacity-80" />
        <div className="max-w-full sm:max-w-[62%]">
          <p className="text-xs font-semibold text-blue-700">{home.miniHouseName}</p>
          <h2 className="mt-2 text-3xl font-semibold tracking-tight text-slate-900">{t("Phòng")} {home.roomCode}</h2>
          <p className="mt-1 text-sm text-slate-600">{home.miniHouseAddress}</p>
          <div className="mt-5 flex flex-wrap items-center gap-3 text-xs text-slate-700">
            <span className="rounded-full border border-sky-200 bg-white px-3 py-1 font-semibold text-blue-700">{home.stayStatus === "Active" ? t("Đang ở") : t("Chờ nhận phòng")}</span>
            <span>{t("Ngày vào ở ·")} {date(home.checkInDate)}</span>
            {home.isRepresentative && <span>{t("Đại diện phòng")}</span>}
          </div>
        </div>
      </section>
      <div className="grid gap-5 lg:grid-cols-2">
        <section className={card}>
          <h2 className="mb-4 flex items-center gap-2 text-lg font-semibold"><FileText className="h-5 w-5 text-blue-600" aria-hidden="true" />{t("Hợp đồng thuê")}</h2>
          {home.contractNo ? <DetailList rows={[
            [t("Số hợp đồng"), home.contractNo], [t("Trạng thái"), CONTRACT_STATUS_LABEL_TEXT[home.contractStatus ?? ""] ?? home.contractStatus],
            [t("Tiền phòng mỗi tháng"), home.monthlyRent === null ? "—" : formatVnd(home.monthlyRent)],
            [t("Tiền cọc"), home.depositAmount === null ? "—" : formatVnd(home.depositAmount)], [t("Hết hạn"), date(home.contractEndDate)],
          ]} /> : <p className="text-sm text-slate-500">{t("Chưa có hợp đồng thuê đang hiệu lực.")}</p>}
        </section>
        <section className={card}>
          <h2 className="text-lg font-semibold">{t("Khoản cần thanh toán")}</h2>
          <p className="my-3 text-3xl font-bold tabular-nums text-blue-700">{formatVnd(home.unpaidAmount)}</p>
          <p className="mb-3 text-sm text-slate-600">{home.unpaidCount ? t("{0} khoản chưa thanh toán{1}", home.unpaidCount, home.overdueCount ? t(" · {0} quá hạn", home.overdueCount) : "") : t("Bạn đã thanh toán đủ.")}</p>
          {dues.length > 0 && <DetailList rows={dues.slice(0, 3).map(due => [
            `${periodText(due.periodMonth)} · ${due.roomCode} · ${due.contractNo}`, <span>{formatVnd(due.remainingAmount)}<small className="block text-slate-500">{t("Hạn")} {date(due.dueDate)}</small></span>
          ] as const)} />}
        </section>
      </div>
      <div className="flex flex-wrap gap-3 text-sm">
        <button type="button" onClick={() => onOpen("bills")} className="rounded-lg bg-blue-600 px-4 py-2.5 font-semibold text-white hover:bg-blue-700">{t("Xem hoá đơn cần thanh toán")}</button>
        <button type="button" onClick={() => onOpen("utilities")} className="rounded-lg border border-slate-300 bg-white px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50">{t("Điện nước tháng này")}</button>
        <Link to="/my-maintenance" className="rounded-lg border border-slate-300 bg-white px-4 py-2.5 font-semibold text-slate-700 hover:bg-slate-50">{t("Báo sự cố")}</Link>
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
  if (dues.length === 0) return <Empty>{t("Bạn không có khoản nào cần thanh toán.")}</Empty>;
  return (
    <ul className="space-y-4">
      {dues.map((d) => (
        <li key={d.id} className={card}>
          <div className="flex flex-wrap items-center justify-between gap-3">
            <div>
              <h2 className="font-semibold text-slate-900">{periodText(d.periodMonth)} {t("· phòng")} {d.roomCode}</h2>
              <p className="text-xs text-slate-500">{t("Hợp đồng")} {d.contractNo} {t("· hạn thanh toán")} {date(d.dueDate)}</p>
            </div>
            <span className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ${DUE_STATUS_STYLE[d.status] ?? "bg-slate-100 text-slate-700"}`}>{DUE_STATUS_LABEL[d.status] ?? d.status}</span>
          </div>
          <dl className="mt-4 grid gap-3 text-sm sm:grid-cols-4">
            <Info label={t("Tiền phòng")} value={formatVnd(d.rentAmount)} />
            <Info label={t("Điện nước")} value={formatVnd(d.utilityAmount)} />
            <Info label={t("Phí sửa chữa")} value={formatVnd(d.otherAmount)} />
            <Info label={t("Đã trả")} value={formatVnd(d.paidAmount)} />
          </dl>
          <p className="mt-4 flex items-baseline justify-between border-t border-slate-100 pt-3 text-sm">
            <span className="text-slate-500">{t("Còn phải trả")}</span>
            <span className={`text-xl font-extrabold tabular-nums ${d.status === "Overdue" ? "text-rose-700" : "text-slate-900"}`}>{formatVnd(d.remainingAmount)}</span>
          </p>
        </li>
      ))}
      <li className="flex flex-wrap items-center justify-between gap-3 px-1">
        <span className="text-xs text-slate-500">{t("Sau khi chuyển khoản hoặc đưa tiền mặt, hãy báo cho chủ trọ để được xác nhận.")}</span>
        <Link to="/my-bills" className="rounded-xl bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700">{t("Báo đã thanh toán")}</Link>
      </li>
    </ul>
  );
}

function PaymentHistory({ payments }: { payments: (MyDue["payments"][number] & { period: string; roomCode: string })[] }) {
  const page = usePagination(payments, 10);
  if (payments.length === 0) return <Empty>{t("Chưa có lần thanh toán nào.")}</Empty>;
  return (
    <div className="space-y-3">
      <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
        <div className="overflow-x-auto">
          <table className="w-full min-w-[640px] text-left text-sm">
            <thead className="bg-slate-50 text-xs font-semibold text-slate-500">
              <tr>
                <th className="px-4 py-3">{t("Thời gian")}</th>
                <th className="px-4 py-3">{t("Kỳ")}</th>
                <th className="px-4 py-3">{t("Hình thức")}</th>
                <th className="px-4 py-3 text-right">{t("Số tiền")}</th>
                <th className="px-4 py-3">{t("Trạng thái")}</th>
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
      <Pagination state={page} unit={t("lần thanh toán")} />
    </div>
  );
}

function Utilities({ data }: { data: MyUtilities }) {
  const periods = useMemo(() => [...new Set(data.readings.map((r) => r.periodMonth))].sort((a,b) => b.localeCompare(a)), [data.readings]);
  const readingPage = usePagination(periods, 6);
  if (data.readings.length === 0 && data.invoices.length === 0) return <Empty>{t("Chưa có chỉ số điện nước cho phòng của bạn.")}</Empty>;
  const latest = periods[0];
  const readings = data.readings.filter(row => row.periodMonth === latest);
  return (
    <div className="space-y-6">
      {latest && <div className="grid gap-4 sm:grid-cols-2">
        {(["Electricity", "Water"] as const).map(type => {
          const current = readings.filter(row => row.utilityType === type);
          const total = current.reduce((value, row) => value + row.consumption, 0);
          return <section key={type} className={`rounded-2xl border p-5 ${type === "Water" ? "border-emerald-200 bg-emerald-50" : "border-sky-200 bg-sky-50"}`}>
            <h2 className="text-sm font-semibold">{UTILITY_LABEL[type]} · {periodText(latest)}</h2>
            <p className="mt-3 text-2xl font-bold">{current.length ? `${total.toLocaleString("vi-VN")} ${UTILITY_UNIT[type]}` : t("Chưa ghi")}</p>
          </section>;
        })}
      </div>}
      <section className={card}>
        <h2 className="font-semibold text-slate-900">{t("Chỉ số điện nước theo kỳ")}</h2>
        <ul className="mt-4 space-y-3">
          {readingPage.items.map((period) => (
            <li key={period} className="rounded-xl border border-slate-200 p-3">
              <p className="font-semibold text-slate-900">{periodText(period)}</p>
              <div className="mt-2 space-y-2">
                {data.readings
                  .filter((r) => r.periodMonth === period)
                  .sort((a, b) => Number(a.utilityType === "Water") - Number(b.utilityType === "Water"))
                  .map((r) => {
                    const water = r.utilityType === "Water";
                    return (
                      <div key={r.id} className={`flex flex-wrap items-center justify-between gap-x-4 gap-y-1 rounded-lg border-l-4 bg-slate-50/70 px-3 py-2 text-sm tabular-nums ${water ? "border-sky-400" : "border-amber-400"}`}>
                        <span className="inline-flex w-24 items-center gap-1.5 font-medium text-slate-900">
                          {water ? <Droplets className="h-4 w-4 text-sky-600" aria-hidden="true" /> : <Zap className="h-4 w-4 text-amber-600" aria-hidden="true" />}
                          {UTILITY_LABEL[r.utilityType] ?? r.utilityType}
                        </span>
                        <span className="flex-1 text-slate-500">
                          {t("Số cũ")} {r.previousIndex.toLocaleString("vi-VN")} {t("→ số mới")} <span className="text-slate-900">{r.currentIndex.toLocaleString("vi-VN")}</span>
                        </span>
                        <span className="font-semibold text-slate-900">{r.consumption.toLocaleString("vi-VN")} {UTILITY_UNIT[r.utilityType] ?? ""}</span>
                      </div>
                    );
                  })}
              </div>
            </li>
          ))}
        </ul>
        <Pagination state={readingPage} unit={t("kỳ")} className="mt-3" />
      </section>

      <section className={card}>
        <h2 className="font-semibold text-slate-900">{t("Hoá đơn điện nước")}</h2>
        {data.invoices.length === 0 ? (
          <p className="mt-3 text-sm text-slate-500">{t("Chưa có hoá đơn điện nước nào được phát hành.")}</p>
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
                  <span>{t("Tổng cộng · hạn")} {date(i.dueDate)}</span><span className="tabular-nums">{formatVnd(i.totalAmount)}</span>
                </p>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  );
}
