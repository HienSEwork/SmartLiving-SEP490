import { WorkspaceHeading, DetailList } from "../../../../shared/ui/WorkspaceUi";
import { useCallback, useEffect, useMemo, useState } from "react";
import { AlertCircle, BellRing, CheckCircle2, FilePlus2, Landmark, Receipt, Wallet } from "lucide-react";
import { useLocation, useNavigate, useSearchParams } from "react-router-dom";
import { useAuth } from "../../../auth";
import {
  DUE_STATUS_LABELS,
  METHOD_LABELS,
  MSG01,
  MSG15,
  OPEN_DUE_STATUSES,
  PAYMENT_RULES,
  PAYMENT_STATUS_LABELS,
  amountInWords,
  billingPeriod,
  shiftPeriod,
  currentPeriod,
  remindedRecently,
  toAccountHolder,
  validatePaymentAccount,
  formatDate,
  formatDateTime,
  formatMoney,
  formatNumber,
  formatPeriod,
  validateRecordPayment,
  validateRejectReason,
  validateReportPayment,
  type Due,
  type DueDetail,
  type DuePreview,
  DELETE_REASON,
  type DueFilter,
  type DueStatus,
  type GenerateDuesResult,
  type PaymentAccount,
  type PaymentAccountErrors,
  type PaymentAccountInput,
  type PaymentFilter,
  type PaymentMethod,
  type PaymentRecord,
  type PaymentStatus,
  type RecordPaymentErrors,
  type RecordPaymentInput,
  type ReportPaymentErrors,
  type ReportPaymentInput,
} from "../../domain/entities/payment";
import { paymentApi, PaymentApiError, type AuthFetch } from "../../data/datasources/paymentApi";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { ConfirmDialog } from "../components/ConfirmDialog";
import { t } from "../../../../shared/i18n/language";

export type Tab = "dues" | "history" | "accounts" | "pending";
type Toast = { kind: "success" | "error"; text: string };

const DUE_STATUS_STYLE: Record<DueStatus, string> = {
  Unpaid: "bg-slate-100 text-slate-700 ring-slate-200",
  PartiallyPaid: "bg-amber-50 text-amber-700 ring-amber-200",
  Paid: "bg-emerald-50 text-emerald-700 ring-emerald-200",
  Overdue: "bg-rose-50 text-rose-700 ring-rose-200",
  Cancelled: "bg-slate-100 text-slate-500 ring-slate-200",
};

const PAYMENT_STATUS_STYLE: Record<PaymentStatus, string> = {
  Pending: "bg-amber-50 text-amber-700 ring-amber-200",
  Confirmed: "bg-emerald-50 text-emerald-700 ring-emerald-200",
  Rejected: "bg-rose-50 text-rose-700 ring-rose-200",
};

const inputClass = "w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100";

function errorText(error: unknown): string {
  return error instanceof PaymentApiError ? error.message : MSG15;
}

/**
 * FE-23 Monthly Payment Management: UC-107 dues (+ generating a period), UC-108 record, UC-109 confirm/reject,
 * overdue and reminders, UC-110 history; residents report their own payments for the owner to confirm.
 */
export function PaymentConfirmationPage({ initialTab }: { initialTab?: Tab } = {}) {
  const { authFetch, user } = useAuth();
  const isOwner = user?.role === "OWNER";
  const { pathname } = useLocation();
  const navigate = useNavigate();
  const entryTab = initialTab ?? (isOwner ? "pending" : "history");
  const [tab, setTab] = useState<Tab>(entryTab);
  // The resident menu opens this page on "dues" or "history"; switching between the two items keeps the component.
  useEffect(() => setTab(entryTab), [entryTab]);
  const chooseTab = (next: Tab) => {
    if (!isOwner && pathname !== "/payments") navigate(next === "dues" ? "/my-bills" : "/my-payments");
    setTab(next);
  };
  const [toast, setToast] = useState<Toast | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const [generating, setGenerating] = useState(false);

  // `?due=<id>` (e.g. from a notification) opens that due directly.
  const [searchParams, setSearchParams] = useSearchParams();
  const linkedDue = searchParams.get("due");
  const [openDueId, setOpenDueId] = useState<string | null>(null);
  const [focusedPayment, setFocusedPayment] = useState<string | null>(null);
  useEffect(() => {
    if (linkedDue) setOpenDueId(linkedDue);
  }, [linkedDue]);
  const closeDue = useCallback(() => {
    setOpenDueId(null);
    setFocusedPayment(null);
    if (linkedDue) setSearchParams({}, { replace: true });
  }, [linkedDue, setSearchParams]);

  const showToast = useCallback((next: Toast) => {
    setToast(next);
    window.setTimeout(() => setToast(null), 3500);
  }, []);

  const changed = (message: string) => {
    showToast({ kind: "success", text: message });
    setReloadKey((k) => k + 1);
  };

  return (
    <div className="record-desk">
      {toast && (
        <div role="status" className="fixed bottom-6 right-6 z-[70] flex items-center gap-2.5 rounded-xl bg-slate-900 px-4 py-3 text-sm font-medium text-white shadow-xl">
          {toast.kind === "success"
            ? <CheckCircle2 className="h-4 w-4 text-emerald-400" aria-hidden="true" />
            : <AlertCircle className="h-4 w-4 text-rose-400" aria-hidden="true" />}
          {toast.text}
        </div>
      )}

      <WorkspaceHeading
        title={isOwner || pathname === "/payments" ? t("Thanh toán") : tab === "history" ? t("Lịch sử thanh toán") : t("Hóa đơn cần thanh toán")}
        description={isOwner ? t("Đối chiếu giao dịch cư dân đã báo và ghi nhận khoản tiền thực nhận.")
          : tab === "dues" ? t("Kiểm tra các khoản cần đóng cho phòng của bạn.") : t("Theo dõi các giao dịch đã báo và trạng thái xác nhận của chủ trọ.")}
        actions={isOwner && <button type="button" onClick={() => setGenerating(true)} className="record-action record-primary">
          <FilePlus2 size={16} aria-hidden="true" /> {t("Tạo khoản thu kỳ mới")}</button>} />

      <div role="tablist" aria-label={t("Thanh toán")} className="flex flex-wrap gap-1">
        {((isOwner ? ["pending", "history", "dues", "accounts"] : ["dues", "history"]) as Tab[]).map((row) => {
          const Icon = row === "accounts" ? Landmark : row === "history" ? Wallet : Receipt;
          const label = row === "pending" ? t("Chờ xác nhận") : row === "history" ? (isOwner ? t("Lịch sử giao dịch") : t("Lịch sử thanh toán"))
            : row === "accounts" ? t("Tài khoản nhận tiền") : (isOwner ? t("Khoản phải thu") : t("Khoản phải trả"));
          return <button key={row} type="button" role="tab" aria-selected={tab === row} onClick={() => chooseTab(row)}
            className="inline-flex items-center gap-2 px-3 py-2 text-sm font-semibold"><Icon size={16} aria-hidden="true" />{label}</button>;
        })}
      </div>

      {tab === "dues" ? (
        <DuesTab
          authFetch={authFetch}
          isOwner={isOwner}
          reloadKey={reloadKey}
          onOpen={setOpenDueId}
          onChanged={changed}
          onError={(text) => showToast({ kind: "error", text })}
        />
      ) : tab === "history" || tab === "pending" ? (
        <HistoryTab key={tab} pendingOnly={tab === "pending"} authFetch={authFetch} isOwner={isOwner} reloadKey={reloadKey}
          onOpen={(payment) => { setFocusedPayment(payment.id); setOpenDueId(payment.monthlyDueId); }} />
      ) : (
        <AccountsTab authFetch={authFetch} onSaved={(text) => showToast({ kind: "success", text })} onError={(text) => showToast({ kind: "error", text })} />
      )}

      {openDueId && (
        <DueDrawer
          authFetch={authFetch}
          dueId={openDueId}
          focusedPayment={focusedPayment}
          isOwner={isOwner}
          reloadKey={reloadKey}
          onClose={closeDue}
          onChanged={changed}
          onError={(text) => showToast({ kind: "error", text })}
        />
      )}

      {generating && (
        <GenerateDuesDialog
          authFetch={authFetch}
          onClose={() => setGenerating(false)}
          onDone={(result) => {
            setReloadKey((k) => k + 1);
            showToast({ kind: "success", text: generatedText(result) });
          }}
        />
      )}
    </div>
  );
}

// ------------------------------------------------------------------ UC-107 list

function DuesTab({
  authFetch,
  isOwner,
  reloadKey,
  onOpen,
  onChanged,
  onError,
}: {
  authFetch: AuthFetch;
  isOwner: boolean;
  reloadKey: number;
  onOpen: (id: string) => void;
  onChanged: (message: string) => void;
  onError: (text: string) => void;
}) {
  const [reminding, setReminding] = useState(false);
  const defaultFilter: DueFilter = { period: "", status: "open", miniHouseId: "" };
  const [filter, setFilter] = useState<DueFilter>(defaultFilter);
  const [dues, setDues] = useState<Due[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [houses, setHouses] = useState<{ id: string; name: string }[]>([]);

  const load = useCallback(async () => {
    setError(null);
    setDues(null);
    try {
      const { data } = await paymentApi.listDues(authFetch, filter);
      setDues(data);
      // Mini-House filter options come from the unfiltered list so they do not disappear while filtering.
      if (!filter.miniHouseId && (filter.status === "open" || !filter.status) && !filter.period) {
        setHouses([...new Map(data.map((d) => [d.miniHouseId, { id: d.miniHouseId, name: d.miniHouseName }])).values()]);
      }
    } catch (e) {
      setError(errorText(e));
    }
  }, [authFetch, filter]);

  useEffect(() => {
    void load();
  }, [load, reloadKey]);

  // By default the list shows only what still has to be collected; paid / cancelled dues are hidden.
  const visible = useMemo(
    () => (filter.status === "open" ? (dues ?? []).filter((d) => OPEN_DUE_STATUSES.includes(d.status)) : dues ?? []),
    [dues, filter.status],
  );
  const hidden = (dues?.length ?? 0) - visible.length;
  const duePage = usePagination(visible, 20);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const selected = duePage.items.find((item) => item.id === selectedId) ?? duePage.items[0];

  const totals = useMemo(() => {
    const list = dues ?? [];
    return {
      total: list.reduce((s, d) => s + d.totalAmount, 0),
      paid: list.reduce((s, d) => s + d.paidAmount, 0),
      outstanding: list.reduce((s, d) => s + d.outstandingAmount, 0),
      overdue: list.filter((d) => d.status === "Overdue").length,
      waiting: list.filter((d) => d.pendingAmount > 0).length,
    };
  }, [dues]);

  return (
    <div className="space-y-4">
      {isOwner && totals.overdue > 0 && (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-red-200 bg-red-50 px-4 py-3 text-xs text-red-800">
          <span>
            <b>{totals.overdue} {t("khoản quá hạn.")}</b> {t("Gửi thông báo nhắc kèm số tiền, hạn và tài khoản nhận tiền cho các cư dân này.")}
          </span>
          <button
            type="button"
            disabled={reminding}
            onClick={async () => {
              setReminding(true);
              try {
                const { data } = await paymentApi.remindOverdue(authFetch);
                onChanged(
                  data.remindedCount > 0
                    ? t("Đã nhắc {0} cư dân.{1}", data.remindedCount, data.skippedCount ? t(" Bỏ qua {0} khoản đã nhắc trong 24 giờ hoặc cư dân chưa có tài khoản.", data.skippedCount) : "")
                    : t("Các khoản quá hạn đều đã được nhắc trong 24 giờ qua."),
                );
              } catch (e) {
                onError(errorText(e));
              } finally {
                setReminding(false);
              }
            }}
            className="inline-flex items-center gap-1.5 rounded-lg bg-rose-600 px-3 py-1.5 font-semibold text-white hover:bg-rose-700 disabled:opacity-60"
          >
            <BellRing className="h-3.5 w-3.5" aria-hidden="true" /> {reminding ? t("Đang gửi...") : t("Nhắc tất cả khoản quá hạn")}
          </button>
        </div>
      )}

      {totals.waiting > 0 && (
        <div className="rounded-2xl border border-amber-200 bg-amber-50 px-4 py-3 text-xs font-semibold text-amber-800">
          {isOwner
            ? t("Có {0} khoản cư dân đã báo thanh toán, đang chờ bạn kiểm tra và xác nhận.", totals.waiting)
            : t("Có {0} khoản bạn đã báo thanh toán, đang chờ chủ nhà xác nhận.", totals.waiting)}
        </div>
      )}

      <div className="record-filter">
        <label className="text-xs font-bold text-slate-900">
          {t("Kỳ")}
          <MonthPicker allowEmpty value={filter.period} onChange={(period) => setFilter({ ...filter, period })} />
        </label>
        <label className="text-xs font-bold text-slate-900">
          {t("Trạng thái")}
          <select value={filter.status} onChange={(e) => setFilter({ ...filter, status: e.target.value as DueFilter["status"] })} className={`mt-1 ${inputClass}`}>
            <option value="open">{isOwner ? t("Còn phải thu") : t("Còn phải trả")}</option>
            <option value="">{t("Tất cả (kể cả đã thanh toán)")}</option>
            {(Object.keys(DUE_STATUS_LABELS) as DueStatus[]).map((s) => (
              <option key={s} value={s}>{DUE_STATUS_LABELS[s]}</option>
            ))}
          </select>
        </label>
        {isOwner && houses.length > 1 && (
          <label className="text-xs font-bold text-slate-900">
            {t("Nhà trọ")}
            <select value={filter.miniHouseId} onChange={(e) => setFilter({ ...filter, miniHouseId: e.target.value })} className={`mt-1 ${inputClass}`}>
              <option value="">{t("Tất cả")}</option>
              {houses.map((h) => (
                <option key={h.id} value={h.id}>{h.name}</option>
              ))}
            </select>
          </label>
        )}
        {(filter.period || filter.status !== "open" || filter.miniHouseId) && (
          <button type="button" onClick={() => setFilter(defaultFilter)} className="rounded-lg px-3 py-2 text-xs font-bold text-blue-700 hover:underline">
            {t("Xóa bộ lọc")}
          </button>
        )}
      </div>

      {error ? (
        <ErrorBox text={error} onRetry={() => void load()} />
      ) : dues === null ? (
        <p className="p-8 text-center text-sm text-slate-500">{t("Đang tải...")}</p>
      ) : visible.length === 0 ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-12 text-center text-sm font-semibold text-slate-900">
          {hidden > 0
            ? isOwner ? t("Tất cả các khoản đã được thu đủ.") : t("Bạn đã thanh toán đủ tất cả các khoản.")
            : isOwner ? t("{0} Bấm “Tạo khoản thu kỳ mới” để lập khoản thu cho các hợp đồng đang hiệu lực.", MSG01) : MSG01}
          {hidden > 0 && <HiddenNote count={hidden} onShow={() => setFilter({ ...filter, status: "" })} />}
        </div>
      ) : (
        <>
        {hidden > 0 && <HiddenNote count={hidden} onShow={() => setFilter({ ...filter, status: "" })} />}
        <div className="record-split">
          <section className="record-card">
            <header className="record-card-heading"><h2>{filter.status === "open" ? t("Khoản chưa thanh toán") : t("Các khoản theo kỳ")}</h2>
              <span>{visible.length} {t("mục")}</span></header>
            <table className="record-table">
              <thead><tr><th>{t("Nội dung / phòng")}</th><th className="record-desktop">{t("Đến hạn")}</th><th>{t("Còn phải trả")}</th></tr></thead>
              <tbody>{duePage.items.map((d) => (
                <tr key={d.id} data-selected={d.id === selected?.id} onClick={() => { setSelectedId(d.id); focusPreviewOnPhone("due-preview"); }}>
                  <td><button type="button" aria-pressed={d.id === selected?.id}>{dueLabel(d)} · {formatPeriod(d.periodMonth)}</button>
                    <small>{d.roomCode} · {isOwner ? d.residentName : d.miniHouseName}</small></td>
                  <td className="record-desktop">{formatDate(d.dueDate)}</td>
                  <td>{formatMoney(d.outstandingAmount)}<small>{DUE_STATUS_LABELS[d.status]}</small></td>
                </tr>
              ))}</tbody>
            </table>
            <Pagination state={duePage} unit={t("khoản")} className="record-pages" />
          </section>
          {selected && <DuePreviewPanel due={selected} isOwner={isOwner} authFetch={authFetch} onOpen={onOpen} />}
        </div>
        <div className="record-summary">
          <span>{isOwner ? t("Tổng phải thu") : t("Tổng phải trả")} <b>{formatMoney(totals.total)}</b></span>
          <span>{isOwner ? t("Đã thu") : t("Đã trả")} <b>{formatMoney(totals.paid)}</b></span>
          <span>{t("Còn nợ")} <b>{formatMoney(totals.outstanding)}</b></span><span>{t("Khoản quá hạn")} <b>{totals.overdue}</b></span>
        </div>
        </>
      )}
    </div>
  );
}

function focusPreviewOnPhone(id: string) {
  if (window.matchMedia("(max-width:850px)").matches) {
    requestAnimationFrame(() => document.getElementById(id)?.focus());
  }
}

function dueLabel(due: Due) {
  if (!due.rentAmount && due.utilityAmount && !due.otherAmount) return t("Điện nước");
  if (due.rentAmount && !due.utilityAmount && !due.otherAmount) return t("Tiền phòng");
  return t("Khoản theo kỳ");
}

function DuePreviewPanel({ due, isOwner, authFetch, onOpen }: {
  due: Due; isOwner: boolean; authFetch: AuthFetch; onOpen: (id: string) => void;
}) {
  const [detail, setDetail] = useState<DueDetail | null>(null);
  useEffect(() => {
    if (!due.utilityAmount) return;
    let current = true;
    paymentApi.getDue(authFetch, due.id).then(({ data }) => { if (current) setDetail(data); }).catch(() => { if (current) setDetail(null); });
    return () => { current = false; };
  }, [authFetch, due.id, due.utilityAmount]);
  const lines = due.utilityAmount && detail?.due?.id === due.id ? detail.utilityLines ?? [] : [];
  const payable = due.payableAmount > 0 && due.status !== "Cancelled";
  return (
    <aside className="record-card record-panel">
      <p className="mb-2 text-xs font-semibold uppercase tracking-wider text-blue-700">{dueLabel(due)}</p>
      <h2 tabIndex={-1} id="due-preview">{t("Phòng")} {due.roomCode}</h2>
      <p className="record-muted mt-1">{due.miniHouseName} {t("· Kỳ")} {formatPeriod(due.periodMonth)}</p>
      <DetailList rows={[
        [t("Cư dân"), due.residentName], [t("Hợp đồng"), due.contractNo], [t("Hạn thanh toán"), formatDate(due.dueDate)],
        [t("Thành tiền"), formatMoney(due.totalAmount)], [t("Đã trả"), formatMoney(due.paidAmount)],
        ...(due.pendingAmount ? [[t("Chờ xác nhận"), formatMoney(due.pendingAmount)] as const] : []),
        [t("Còn phải trả"), formatMoney(due.outstandingAmount)],
      ]} />
      {lines.length > 0 && <div className="mb-4 space-y-2">{lines.map((line, i) => (
        <p key={i} className="text-xs leading-relaxed text-slate-600"><strong>{line.description}</strong><br />
          {formatNumber(line.quantity)} {line.utilityType === "Electricity" ? "kWh" : line.utilityType === "Water" ? "m³" : ""} × {formatMoney(line.unitPrice)} = {formatMoney(line.amount)}
        </p>))}</div>}
      <Badge className={DUE_STATUS_STYLE[due.status]}>{DUE_STATUS_LABELS[due.status]}</Badge>
      <footer><button type="button" className="record-action record-primary" onClick={() => onOpen(due.id)}>
        {!isOwner && payable ? t("Báo đã thanh toán") : t("Xem chi tiết khoản thu")}
      </button></footer>
    </aside>
  );
}

function HiddenNote({ count, onShow }: { count: number; onShow: () => void }) {
  return (
    <p className="mt-2 text-center text-xs font-normal text-slate-500">
      {t("Đã ẩn")} {count} {t("khoản đã thanh toán xong hoặc đã hủy.")}{" "}
      <button type="button" onClick={onShow} className="font-bold text-blue-700 hover:underline">{t("Xem tất cả")}</button>
    </p>
  );
}

// ------------------------------------------------------------------ UC-110 history

function HistoryTab({ authFetch, isOwner, pendingOnly, reloadKey, onOpen }: { authFetch: AuthFetch; isOwner: boolean; pendingOnly: boolean; reloadKey: number; onOpen: (payment: PaymentRecord) => void }) {
  const [filter, setFilter] = useState<PaymentFilter>({ period: "", status: pendingOnly ? "Pending" : "", miniHouseId: "" });
  const [payments, setPayments] = useState<PaymentRecord[] | null>(null);
  const paymentPage = usePagination(payments ?? [], 20);
  const [selectedId, setSelectedId] = useState<string | null>(null);
  const selected = paymentPage.items.find((item) => item.id === selectedId) ?? paymentPage.items[0];
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setError(null);
    setPayments(null);
    try {
      setPayments((await paymentApi.listPayments(authFetch, filter)).data);
    } catch (e) {
      setError(errorText(e));
    }
  }, [authFetch, filter]);

  useEffect(() => {
    void load();
  }, [load, reloadKey]);

  return (
    <div className="space-y-4">
      <div className="record-filter">
        <label className="text-xs font-bold text-slate-900">
          {t("Kỳ")}
          <MonthPicker allowEmpty value={filter.period} onChange={(period) => setFilter({ ...filter, period })} />
        </label>
        {!pendingOnly && <label className="text-xs font-bold text-slate-900">
          {t("Trạng thái")}
          <select value={filter.status} onChange={(e) => setFilter({ ...filter, status: e.target.value as PaymentStatus | "" })} className={`mt-1 ${inputClass}`}>
            <option value="">{t("Tất cả")}</option>
            {(Object.keys(PAYMENT_STATUS_LABELS) as PaymentStatus[]).map((s) => (
              <option key={s} value={s}>{PAYMENT_STATUS_LABELS[s]}</option>
            ))}
          </select>
        </label>}
      </div>

      {error ? (
        <ErrorBox text={error} onRetry={() => void load()} />
      ) : payments === null ? (
        <p className="p-8 text-center text-sm text-slate-500">{t("Đang tải...")}</p>
      ) : payments.length === 0 ? (
        <p className="rounded-2xl border border-slate-200 bg-white p-12 text-center text-sm font-semibold text-slate-900">{MSG01}</p>
      ) : (
        <div className="record-split">
          <section className="record-card">
            <header className="record-card-heading"><h2>{pendingOnly ? t("Giao dịch chờ xác nhận") : t("Lịch sử giao dịch")}</h2>
              <span>{payments.length} {t("mục")}</span></header>
            <table className="record-table">
              <thead><tr><th>{t("Giao dịch / phòng")}</th><th className="record-desktop">{t("Ngày báo")}</th><th>{t("Số tiền")}</th><th className="record-desktop">{t("Trạng thái")}</th></tr></thead>
              <tbody>{paymentPage.items.map((p) => (
                <tr key={p.id} data-selected={selected?.id === p.id} onClick={() => { setSelectedId(p.id); focusPreviewOnPhone("payment-preview"); }}>
                  <td><button type="button" aria-pressed={selected?.id === p.id}>{p.referenceCode || p.receiptNo || METHOD_LABELS[p.method]}</button>
                    <small>{p.roomCode} · {isOwner ? p.residentName : formatPeriod(p.periodMonth)}</small></td>
                  <td className="record-desktop">{formatDate(p.paidAt)}</td><td>{formatMoney(p.amount)}</td>
                  <td className="record-desktop"><Badge className={PAYMENT_STATUS_STYLE[p.status]}>{PAYMENT_STATUS_LABELS[p.status]}</Badge></td>
                </tr>
              ))}</tbody>
            </table>
            <Pagination state={paymentPage} unit={t("giao dịch")} className="record-pages" />
          </section>
          {selected && <aside className="record-card record-panel">
            <h2 id="payment-preview" tabIndex={-1}>{selected.referenceCode || selected.receiptNo || t("Chi tiết giao dịch")}</h2>
            <p className="record-muted mt-1">{METHOD_LABELS[selected.method]} {t("· Kỳ")} {formatPeriod(selected.periodMonth)}</p>
            <DetailList rows={[[t("Cư dân"), selected.residentName], [t("Phòng"), selected.roomCode + " · " + selected.miniHouseName],
              [t("Số tiền"), formatMoney(selected.amount)]]} />
            <ol className="record-events">
              <li><time>{formatDateTime(selected.paidAt)}</time><strong>{selected.reportedByResident ? t("Cư dân báo thanh toán") : t("Chủ trọ ghi nhận")}</strong></li>
              <li>{selected.confirmedAt && <time>{formatDateTime(selected.confirmedAt)}</time>}
                <strong>{PAYMENT_STATUS_LABELS[selected.status]}</strong>
                {selected.status === "Pending" && <p>{isOwner ? t("Đối chiếu số tiền trước khi xác nhận.") : t("Chủ trọ sẽ đối chiếu khoản thanh toán của bạn.")}</p>}
                {selected.rejectReason && <p>{selected.rejectReason}</p>}
                {selected.confirmedByName && <p>{selected.confirmedByName}</p>}
              </li>
            </ol>
            <footer><button type="button" className="record-action record-primary" onClick={() => onOpen(selected)}>
              {isOwner && selected.status === "Pending" ? t("Đối chiếu giao dịch") : t("Xem chi tiết giao dịch")}
            </button></footer>
          </aside>}
        </div>
      )}
    </div>
  );
}

// ------------------------------------------------------------------ due detail: record / report, confirm / reject, withdraw

function DueDrawer({
  authFetch,
  dueId,
  focusedPayment,
  isOwner,
  reloadKey,
  onClose,
  onChanged,
  onError,
}: {
  authFetch: AuthFetch;
  dueId: string;
  focusedPayment: string | null;
  isOwner: boolean;
  reloadKey: number;
  onClose: () => void;
  onChanged: (message: string) => void;
  onError: (text: string) => void;
}) {
  const [detail, setDetail] = useState<DueDetail | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [rejecting, setRejecting] = useState<PaymentRecord | null>(null);
  const [cancelling, setCancelling] = useState<PaymentRecord | null>(null);
  const [receipt, setReceipt] = useState<PaymentRecord | null>(null);

  useEffect(() => {
    setLoadError(null);
    paymentApi
      .getDue(authFetch, dueId)
      .then(({ data }) => setDetail(data))
      .catch((e) => {
        // US-107 / US-110 AC-03: a record that no longer exists shows an error and returns to the list.
        if (e instanceof PaymentApiError && e.status === 404) {
          onError(e.message);
          onClose();
          return;
        }
        setLoadError(errorText(e));
      });
    // onClose / onError are recreated by the parent on each render; reloading only depends on the due.
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [authFetch, dueId, reloadKey]);

  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  // The API answers in English; the screen shows its own Vietnamese success message.
  const act = async (work: () => Promise<{ data: DueDetail; message: string | null }>, success: string) => {
    setBusy(true);
    try {
      const { data } = await work();
      setDetail(data);
      onChanged(success);
      return true;
    } catch (e) {
      onError(errorText(e));
      return false;
    } finally {
      setBusy(false);
    }
  };

  const openEvidence = async (payment: PaymentRecord) => {
    // Open the tab synchronously (popup blockers), then point it at the downloaded file.
    const tab = window.open("", "_blank");
    try {
      const url = URL.createObjectURL(await paymentApi.evidence(authFetch, payment.id));
      if (tab) tab.location.href = url;
      else window.location.assign(url);
      window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (e) {
      tab?.close();
      onError(errorText(e));
    }
  };

  const due = detail?.due;
  useEffect(() => {
    if (due?.id && focusedPayment) document.getElementById("ledger-transaction-" + focusedPayment)?.focus();
  }, [due?.id, focusedPayment]);
  const open = due && due.status !== "Cancelled" && due.outstandingAmount > 0;

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-slate-900/40 backdrop-blur-sm" onClick={onClose} role="dialog" aria-modal="true" aria-label={t("Chi tiết khoản thanh toán")}>
      <div className="h-full w-full max-w-xl overflow-y-auto bg-white p-6 shadow-2xl" onClick={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between gap-4">
          <h3 className="text-lg font-bold text-slate-900">{due ? t("Kỳ {0} · Phòng {1}", formatPeriod(due.periodMonth), due.roomCode) : t("Chi tiết khoản phải trả")}</h3>
          <button type="button" onClick={onClose} aria-label={t("Đóng")} className="text-xl leading-none text-slate-400 hover:text-slate-900">×</button>
        </div>

        {loadError ? (
          <p className="mt-6 rounded-2xl bg-red-50 p-4 text-sm text-red-700">{loadError}</p>
        ) : !due ? (
          <p className="mt-6 text-sm text-slate-500">{t("Đang tải...")}</p>
        ) : (
          <div className="mt-4 space-y-5">
            <div className="flex flex-wrap items-center gap-2 text-xs text-slate-500">
              <Badge className={DUE_STATUS_STYLE[due.status]}>{DUE_STATUS_LABELS[due.status]}</Badge>
              <span>{due.miniHouseName}</span>·<span>{t("HĐ")} {due.contractNo}</span>·<span>{due.residentName}</span>·<span>{t("Hạn")} {formatDate(due.dueDate)}</span>
            </div>

            {due.daysOverdue > 0 && (
              <div className="rounded-2xl border border-red-200 bg-red-50 px-4 py-3 text-xs text-red-800">
                <b>{t("Quá hạn")} {due.daysOverdue} {t("ngày")}</b> {t("(hạn")} {formatDate(due.dueDate)}{t("), còn nợ")} {formatMoney(due.outstandingAmount)}.{" "}
                {isOwner ? t("Bạn có thể nhắc cư dân hoặc ghi nhận khi đã nhận tiền.") : t("Vui lòng thanh toán sớm hoặc liên hệ chủ nhà.")}
              </div>
            )}

            {isOwner && open && (
              <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-slate-200 px-4 py-3 text-xs text-slate-500">
                <span>
                  {due.lastRemindedAt ? t("Đã nhắc lần gần nhất lúc {0}.", formatDateTime(due.lastRemindedAt)) : t("Chưa gửi nhắc thanh toán cho khoản này.")}
                </span>
                <button
                  type="button"
                  disabled={busy || remindedRecently(due)}
                  title={remindedRecently(due) ? t("Mỗi khoản chỉ nhắc 1 lần trong {0} giờ.", PAYMENT_RULES.remindCooldownHours) : undefined}
                  onClick={() => void act(() => paymentApi.remindDue(authFetch, due.id), t("Đã gửi nhắc thanh toán cho {0}.", due.residentName))}
                  className="rounded-lg border border-blue-600 px-3 py-1.5 font-bold text-blue-700 hover:bg-blue-50 disabled:cursor-not-allowed disabled:border-slate-300 disabled:text-slate-400 disabled:hover:bg-transparent"
                >
                  {remindedRecently(due) ? t("Đã nhắc hôm nay") : t("Nhắc thanh toán")}
                </button>
              </div>
            )}

            <div className="rounded-2xl border border-slate-200 bg-slate-50 p-4 text-sm">
              <Line label={due.rentDays > 0 && due.rentDays < due.daysInPeriod ? t("Tiền thuê ({0}/{1} ngày)", due.rentDays, due.daysInPeriod) : t("Tiền thuê")}
                value={formatMoney(due.rentAmount)} />
              <Line label={t("Điện nước")} value={formatMoney(due.utilityAmount)} />
              {detail!.utilityLines.length > 0 ? (
                <ul className="mb-1 ml-3 space-y-1 border-l-2 border-slate-200 pl-3 text-xs text-slate-500">
                  {detail!.utilityLines.map((l, i) => (
                    <li key={i} className="flex justify-between gap-3">
                      <span>
                        {l.description}
                        <span className="block text-[11px] text-slate-400">
                          {formatNumber(l.quantity)} × {formatMoney(l.unitPrice)}
                        </span>
                      </span>
                      <span className="shrink-0 tabular-nums">{formatMoney(l.amount)}</span>
                    </li>
                  ))}
                </ul>
              ) : (
                due.utilityAmount === 0 && (
                  <p className="mb-1 ml-3 text-[11px] italic text-slate-400">
                    {t("Chưa có hóa đơn điện nước cho kỳ này.")}{isOwner ? t(" Tạo hóa đơn ở trang Hóa đơn điện nước rồi bấm Tạo khoản thu lại để cộng vào.") : ""}
                  </p>
                )
              )}
              {due.otherAmount > 0 && <Line label={t("Phí sửa chữa (cư dân chịu)")} value={formatMoney(due.otherAmount)} />}
              <div className="my-2 border-t border-slate-200" />
              <Line label={t("Tổng")} value={formatMoney(due.totalAmount)} bold />
              <Line label={t("Đã thanh toán (đã xác nhận)")} value={formatMoney(due.paidAmount)} />
              {due.pendingAmount > 0 && <Line label={t("Đang chờ xác nhận")} value={formatMoney(due.pendingAmount)} />}
              <Line label={t("Còn nợ")} value={formatMoney(due.outstandingAmount)} bold />
            </div>

            <div>
              <h4 className="mb-2 text-sm font-bold text-slate-900">{t("Các lần thanh toán")}</h4>
              {detail!.payments.length === 0 ? (
                <p className="text-xs italic text-slate-400">{t("Chưa có thanh toán nào.")}</p>
              ) : (
                <ul className="space-y-2">
                  {detail!.payments.map((p) => (
                    <li key={p.id} id={"ledger-transaction-" + p.id} tabIndex={-1}
                      className={"rounded-lg border p-3 text-xs " + (p.id === focusedPayment ? "border-blue-300 bg-blue-50/50" : "border-slate-200")}>
                      <div className="flex items-center justify-between gap-2">
                        <span className="font-bold text-slate-900">{formatMoney(p.amount)}</span>
                        <Badge className={PAYMENT_STATUS_STYLE[p.status]}>{PAYMENT_STATUS_LABELS[p.status]}</Badge>
                      </div>
                      <div className="mt-1 text-slate-500">
                        {METHOD_LABELS[p.method] ?? p.method}
                        {p.referenceCode && <> · <span className="font-mono">{p.referenceCode}</span></>} · {formatDateTime(p.paidAt)}
                        {" · "}
                        {p.reportedByResident ? t("Cư dân báo") : t("Chủ nhà ghi nhận")}
                      </div>
                      {p.rejectReason && <div className="mt-1 text-red-700">{t("Lý do từ chối:")} {p.rejectReason}</div>}
                      <div className="mt-2 flex flex-wrap gap-2">
                        {p.receiptNo && (
                          <button type="button" onClick={() => setReceipt(p)} className="rounded-lg border border-slate-300 px-3 py-1.5 font-bold text-blue-700 hover:bg-slate-50">
                            {t("Phiếu thu")}
                          </button>
                        )}
                        {p.hasEvidence && (
                          <button type="button" onClick={() => void openEvidence(p)} className="rounded-lg border border-slate-300 px-3 py-1.5 font-bold text-slate-900 hover:bg-slate-50">
                            {t("Xem biên lai")}
                          </button>
                        )}
                        {isOwner && p.status === "Pending" && (
                          <>
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() => void act(() => paymentApi.confirmPayment(authFetch, p.id), t("Đã xác nhận thanh toán."))}
                              className="rounded-lg bg-blue-600 px-3 py-1.5 font-semibold text-white hover:bg-blue-700 disabled:opacity-60"
                            >
                              {t("Xác nhận đã nhận tiền")}
                            </button>
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() => setRejecting(p)}
                              className="rounded-lg border border-red-200 px-3 py-1.5 font-bold text-red-700 hover:bg-red-50 disabled:opacity-60"
                            >
                              {t("Từ chối")}
                            </button>
                          </>
                        )}
                        {!isOwner && p.status === "Pending" && p.reportedByResident && (
                          <button
                            type="button"
                            disabled={busy}
                            onClick={() => setCancelling(p)}
                            className="rounded-lg border border-slate-300 px-3 py-1.5 font-bold text-slate-500 hover:bg-slate-50 disabled:opacity-60"
                          >
                            {t("Hủy báo thanh toán")}
                          </button>
                        )}
                      </div>
                    </li>
                  ))}
                </ul>
              )}
            </div>

            {isOwner && detail!.payments.length === 0 && due.status !== "Cancelled" && (
              <DeleteDueBox
                due={due}
                busy={busy}
                onDelete={async (reason) => {
                  setBusy(true);
                  try {
                    await paymentApi.deleteDue(authFetch, due.id, reason);
                    onChanged(t("Đã xóa khoản thu kỳ {0} của phòng {1}.", formatPeriod(due.periodMonth), due.roomCode));
                    onClose();
                  } catch (e) {
                    onError(errorText(e));
                  } finally {
                    setBusy(false);
                  }
                }}
              />
            )}

            {open && isOwner && (
              <RecordPaymentForm
                key={`${due.id}-${due.paidAmount}`}
                outstanding={due.outstandingAmount}
                busy={busy}
                onSubmit={(input) => act(() => paymentApi.recordPayment(authFetch, due.id, input), t("Đã ghi nhận thanh toán."))}
              />
            )}
            {open && !isOwner && due.payableAmount > 0 && (
              <ReportPaymentForm
                key={`${due.id}-${due.paidAmount}-${due.pendingAmount}`}
                due={due}
                account={detail!.receivingAccount}
                busy={busy}
                onSubmit={(input) => act(() => paymentApi.reportPayment(authFetch, due, input), t("Đã gửi báo thanh toán cho chủ nhà."))}
              />
            )}
            {open && !isOwner && due.payableAmount === 0 && (
              <p className="rounded-2xl border border-amber-200 bg-amber-50 p-4 text-xs font-semibold text-amber-800">
                {t("Toàn bộ số còn nợ đã được báo thanh toán và đang chờ chủ nhà xác nhận.")}
              </p>
            )}
          </div>
        )}
      </div>

      {rejecting && (
        <RejectDialog
          payment={rejecting}
          busy={busy}
          onCancel={() => setRejecting(null)}
          onSubmit={async (reason) => {
            if (await act(() => paymentApi.rejectPayment(authFetch, rejecting.id, reason), t("Đã từ chối thanh toán."))) setRejecting(null);
          }}
        />
      )}

      {cancelling && (
        <ConfirmDialog
          title={t("Hủy báo thanh toán {0}?", formatMoney(cancelling.amount))}
          confirmLabel={t("Hủy báo thanh toán")}
          tone="danger"
          busy={busy}
          onClose={() => setCancelling(null)}
          onConfirm={async () => {
            if (await act(() => paymentApi.cancelReport(authFetch, cancelling.id), t("Đã hủy báo thanh toán."))) setCancelling(null);
          }}
        >
          <p>{t("Chủ nhà sẽ không xác nhận khoản này nữa. Bạn có thể gửi báo thanh toán lại sau.")}</p>
        </ConfirmDialog>
      )}

      {receipt && due && <ReceiptDialog payment={receipt} due={due} onClose={() => setReceipt(null)} />}
    </div>
  );
}

/** Printable receipt (phiếu thu) of a confirmed payment. */
function ReceiptDialog({ payment, due, onClose }: { payment: PaymentRecord; due: Due; onClose: () => void }) {
  const rows: [string, string][] = [
    [t("Số phiếu"), payment.receiptNo ?? ""],
    [t("Ngày thu"), formatDateTime(payment.confirmedAt)],
    [t("Người nộp"), t("{0} – phòng {1}", due.residentName, due.roomCode)],
    [t("Nhà trọ"), due.miniHouseName],
    [t("Hợp đồng"), due.contractNo],
    [t("Nội dung"), t("Thanh toán tiền phòng và điện nước kỳ {0}", formatPeriod(due.periodMonth))],
    [t("Hình thức"), `${METHOD_LABELS[payment.method]}${payment.referenceCode ? t(" (mã {0})", payment.referenceCode) : ""}`],
    [t("Số tiền"), formatMoney(payment.amount)],
    [t("Bằng chữ"), amountInWords(payment.amount)],
    [t("Người thu"), payment.confirmedByName ?? t("Chủ nhà")],
  ];

  // Prints only the receipt: a small window with its own markup, so the portal layout is not printed.
  const print = () => {
    const win = window.open("", "_blank", "width=720,height=900");
    if (!win) return;
    const escape = (s: string) => s.replace(/[&<>"]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" })[c] ?? c);
    win.document.write(t("<!doctype html><html lang=\"vi\"><head><meta charset=\"utf-8\"><title>{0}</title>\n      <style>body{font-family:Arial,sans-serif;color:#102A43;padding:32px}h1{text-align:center;font-size:22px;margin:0 0 4px}\n      p.sub{text-align:center;color:#60758A;margin:0 0 24px;font-size:12px}table{width:100%;border-collapse:collapse;font-size:14px}\n      td{padding:8px 4px;border-bottom:1px solid #E1E9E6;vertical-align:top}td:first-child{width:130px;color:#60758A}\n      .sign{display:flex;justify-content:space-between;margin-top:48px;text-align:center;font-size:13px}.sign div{width:45%}</style></head>\n      <body><h1>PHIẾU THU</h1><p class=\"sub\">SmartLiving – {1}</p><table>\n      {2}</table>\n      <div class=\"sign\"><div>Người nộp tiền<br><br><br>{3}</div><div>Người thu tiền<br><br><br>{4}</div></div>\n      </body></html>", escape(payment.receiptNo ?? t("Phiếu thu")), escape(due.miniHouseName), rows.map(([k, v]) => `<tr><td>${escape(k)}</td><td><b>${escape(v)}</b></td></tr>`).join(""), escape(due.residentName), escape(payment.confirmedByName ?? "")));
    win.document.close();
    win.focus();
    win.print();
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-slate-900/40 p-4" onClick={onClose} role="dialog" aria-modal="true">
      <div className="max-h-[90vh] w-full max-w-md overflow-y-auto rounded-2xl bg-white p-6 shadow-2xl" onClick={(e) => e.stopPropagation()}>
        <div className="text-center">
          <h3 className="text-lg font-bold tracking-wide text-slate-900">PHIẾU THU</h3>
          <p className="text-[11px] text-slate-500">SmartLiving – {due.miniHouseName}</p>
        </div>
        <dl className="mt-4 divide-y divide-slate-100 text-xs">
          {rows.map(([k, v]) => (
            <div key={k} className="flex gap-3 py-2">
              <dt className="w-24 shrink-0 text-slate-500">{k}</dt>
              <dd className={`font-semibold text-slate-900 ${k === t("Số tiền") ? "text-sm" : ""}`}>{v}</dd>
            </div>
          ))}
        </dl>
        <div className="mt-5 flex justify-end gap-3">
          <button type="button" onClick={onClose} className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50">{t("Đóng")}</button>
          <button type="button" onClick={print} className="rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white hover:bg-blue-700">{t("In phiếu thu")}</button>
        </div>
      </div>
    </div>
  );
}

/** Owner: records money already received (confirmed at once). */
function RecordPaymentForm({ outstanding, busy, onSubmit }: { outstanding: number; busy: boolean; onSubmit: (input: RecordPaymentInput) => Promise<boolean> }) {
  const empty: RecordPaymentInput = { amount: String(outstanding), method: "Cash", referenceCode: "", paidAt: "" };
  const [form, setForm] = useState<RecordPaymentInput>(empty);
  const [errors, setErrors] = useState<RecordPaymentErrors>({});

  const edit = (key: keyof RecordPaymentInput, value: string) => {
    setForm((f) => ({ ...f, [key]: value }));
    setErrors((e) => ({ ...e, [key]: undefined }));
  };

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    const found = validateRecordPayment(form, outstanding);
    setErrors(found);
    if (Object.keys(found).length > 0) return;
    if (await onSubmit(form)) setForm(empty);
  };

  return (
    <form onSubmit={submit} noValidate className="space-y-3 rounded-2xl border border-slate-300 p-4">
      <h4 className="text-sm font-bold text-slate-900">{t("Ghi nhận tiền đã nhận")}</h4>
      <p className="text-[11px] text-slate-400">{t("Dùng khi cư dân trả trực tiếp cho bạn. Khoản bạn ghi nhận được xác nhận ngay và cư dân sẽ nhận thông báo.")}</p>
      <div className="grid grid-cols-2 gap-3">
        <Field label={t("Số tiền (còn nợ {0}) *", formatMoney(outstanding))} error={errors.amount}>
          <input inputMode="numeric" value={form.amount} onChange={(e) => edit("amount", e.target.value)} className={inputClass} />
        </Field>
        <Field label={t("Hình thức *")}>
          <select value={form.method} onChange={(e) => edit("method", e.target.value as PaymentMethod)} className={inputClass}>
            {(Object.keys(METHOD_LABELS) as PaymentMethod[]).map((m) => (
              <option key={m} value={m}>{METHOD_LABELS[m]}</option>
            ))}
          </select>
        </Field>
        {form.method === "BankTransfer" && (
          <Field label={t("Mã giao dịch chuyển khoản *")} error={errors.referenceCode}>
            <input value={form.referenceCode} maxLength={100} placeholder="VCB-20261020-0001" onChange={(e) => edit("referenceCode", e.target.value)} className={inputClass} />
          </Field>
        )}
        <Field label={form.method === "Cash" ? t("Thời điểm nhận tiền") : t("Thời điểm thanh toán")} error={errors.paidAt}>
          <input type="datetime-local" value={form.paidAt} onChange={(e) => edit("paidAt", e.target.value)} className={inputClass} />
        </Field>
      </div>
      <p className="text-[11px] text-slate-400">
        {form.method === "Cash" ? t("Tiền mặt không có mã giao dịch. ") : ""}{t("Để trống thời điểm thì lấy thời điểm hiện tại.")}
      </p>
      <div className="flex justify-end">
        <button type="submit" disabled={busy} className="rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-60">
          {busy ? t("Đang lưu...") : t("Ghi nhận")}
        </button>
      </div>
    </form>
  );
}

/** Resident: chooses how (transfer / cash) and how much (full / partial), then reports it to the owner. */
function ReportPaymentForm({
  due,
  account,
  busy,
  onSubmit,
}: {
  due: Due;
  account: PaymentAccount | null;
  busy: boolean;
  onSubmit: (input: ReportPaymentInput) => Promise<boolean>;
}) {
  const canTransfer = !!account?.configured;
  const empty: ReportPaymentInput = { option: "full", amount: "", method: canTransfer ? "BankTransfer" : "Cash", referenceCode: "", paidAt: "", evidence: null };
  const [form, setForm] = useState<ReportPaymentInput>(empty);
  const [errors, setErrors] = useState<ReportPaymentErrors>({});
  const [copied, setCopied] = useState<string | null>(null);
  const [fileKey, setFileKey] = useState(0);

  const edit = <K extends keyof ReportPaymentInput>(key: K, value: ReportPaymentInput[K]) => {
    setForm((f) => ({ ...f, [key]: value }));
    setErrors((e) => ({ ...e, [key]: undefined }));
  };

  const copy = async (what: string, text: string) => {
    try {
      await navigator.clipboard.writeText(text);
      setCopied(what);
      window.setTimeout(() => setCopied(null), 2000);
    } catch {
      setCopied(null);
    }
  };
  const CopyButton = ({ what, text }: { what: string; text: string }) => (
    <button type="button" onClick={() => void copy(what, text)} className="rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-[11px] font-bold text-blue-700">
      {copied === what ? t("Đã sao chép") : t("Sao chép")}
    </button>
  );

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    const found = validateReportPayment(form, due.payableAmount);
    setErrors(found);
    if (Object.keys(found).length > 0) return;
    if (await onSubmit(form)) {
      setForm(empty);
      setFileKey((k) => k + 1);
    }
  };

  const transfer = form.method === "BankTransfer";
  return (
    <form onSubmit={submit} noValidate className="space-y-4 rounded-2xl border border-slate-300 p-4">
      <div>
        <h4 className="text-sm font-bold text-slate-900">{t("Thanh toán khoản này")}</h4>
        <p className="text-[11px] text-slate-400">{t("Còn phải trả")} {formatMoney(due.payableAmount)}{t(". Chủ nhà sẽ kiểm tra và xác nhận khoản bạn báo.")}</p>
      </div>

      <div>
        <div className="mb-1 text-xs font-bold text-slate-900">{t("Hình thức thanh toán *")}</div>
        <div className="grid grid-cols-2 gap-2">
          {(["BankTransfer", "Cash"] as const).map((m) => (
            <Choice key={m} checked={form.method === m} onSelect={() => edit("method", m)} title={METHOD_LABELS[m]}
              disabled={m === "BankTransfer" && !canTransfer}
              hint={m === "BankTransfer" ? (canTransfer ? t("Chuyển vào tài khoản của chủ nhà") : t("Chủ nhà chưa cài tài khoản nhận tiền")) : t("Đưa tiền mặt trực tiếp cho chủ nhà")} />
          ))}
        </div>
        {!canTransfer && (
          <p className="mt-2 rounded-lg bg-amber-50 p-3 text-[11px] text-amber-800">
            {t("Chủ nhà chưa cập nhật tài khoản nhận tiền nên chưa thể chuyển khoản. Hãy trả tiền mặt hoặc nhắn chủ nhà cập nhật tài khoản.")}
          </p>
        )}
      </div>

      <div>
        <div className="mb-1 text-xs font-bold text-slate-900">{t("Số tiền *")}</div>
        <div className="grid grid-cols-2 gap-2">
          <Choice checked={form.option === "full"} onSelect={() => edit("option", "full")} title={t("Trả toàn bộ")} hint={formatMoney(due.payableAmount)} />
          <Choice checked={form.option === "partial"} onSelect={() => edit("option", "partial")} title={t("Trả một phần")} hint={t("Trả trước một phần, phần còn lại trả sau")} />
        </div>
        {form.option === "partial" && (
          <div className="mt-2">
            <Field label={t("Số tiền trả lần này (VND) *")} error={errors.amount}>
              <input inputMode="numeric" value={form.amount} placeholder={t("Ví dụ: 2000000")} onChange={(e) => edit("amount", e.target.value)} className={inputClass} />
            </Field>
          </div>
        )}
        {form.option === "full" && errors.amount && <p className="mt-1 text-[11px] font-semibold text-red-600">{errors.amount}</p>}
      </div>

      {transfer && account?.configured ? (
        <div className="space-y-3 rounded-lg bg-slate-50 p-3">
          <div role="note" className="rounded-lg border border-amber-300 bg-amber-50 p-3 text-[11px] text-amber-900">
            <b>{t("Chỉ chuyển vào đúng tài khoản bên dưới.")}</b> {t("Kiểm tra số tài khoản và tên chủ tài khoản trước khi chuyển. Chuyển nhầm sang tài khoản khác sẽ không được chủ nhà xác nhận.")}
          </div>
          <div className="space-y-1.5 rounded-lg bg-white p-3 text-xs">
              <div className="text-[11px] font-bold uppercase text-slate-500">{t("Tài khoản nhận tiền")}</div>
              <div className="flex justify-between gap-2"><span className="text-slate-500">{t("Ngân hàng")}</span><b className="text-slate-900">{account.bankName}</b></div>
              <div className="flex items-center justify-between gap-2">
                <span className="text-slate-500">{t("Số tài khoản")}</span>
                <span className="flex items-center gap-2"><b className="font-mono text-sm text-slate-900">{account.accountNumber}</b><CopyButton what="number" text={account.accountNumber ?? ""} /></span>
              </div>
              <div className="flex justify-between gap-2"><span className="text-slate-500">{t("Chủ tài khoản")}</span><b className="text-slate-900">{account.accountHolder}</b></div>
              {account.note && <p className="pt-1 text-[11px] text-slate-500">{account.note}</p>}
          </div>
          <div>
            <div className="text-[11px] font-bold uppercase text-slate-500">{t("Nội dung chuyển khoản")}</div>
            <div className="mt-1 flex items-center gap-2">
              <code className="rounded-lg bg-white px-3 py-1.5 text-sm font-bold text-slate-900">{due.transferNote}</code>
              <CopyButton what="note" text={due.transferNote} />
            </div>
            <p className="mt-1 text-[11px] text-slate-400">{t("Ghi đúng nội dung này khi chuyển khoản để chủ nhà đối chiếu nhanh.")}</p>
          </div>
          <p className="text-[11px] font-semibold text-slate-700">{t("Bắt buộc gửi ảnh biên lai hoặc nhập mã giao dịch (có thể gửi cả hai).")}</p>
          <Field label={t("Mã giao dịch ngân hàng")} error={errors.referenceCode}>
            <input value={form.referenceCode} maxLength={100} placeholder={t("Mã trên biên lai, ví dụ FT26293ABC12")} onChange={(e) => edit("referenceCode", e.target.value)} className={inputClass} />
          </Field>
        </div>
      ) : (
        <p className="rounded-lg bg-slate-50 p-3 text-[11px] text-slate-500">
          {t("Đưa tiền mặt trực tiếp cho chủ nhà rồi gửi báo này. Khoản sẽ được tính khi chủ nhà xác nhận đã nhận tiền.")}
        </p>
      )}

      <div className="grid grid-cols-2 gap-3">
        <Field label={t("Thời điểm thanh toán")} error={errors.paidAt}>
          <input type="datetime-local" value={form.paidAt} onChange={(e) => edit("paidAt", e.target.value)} className={inputClass} />
        </Field>
        <Field label={transfer ? t("Ảnh biên lai (hoặc nhập mã giao dịch)") : t("Ảnh biên lai")} error={errors.evidence}>
          <input
            key={fileKey}
            type="file"
            accept="image/jpeg,image/png,application/pdf"
            onChange={(e) => {
              edit("evidence", e.target.files?.[0] ?? null);
              setErrors((x) => ({ ...x, referenceCode: undefined }));
            }}
            className="w-full text-[11px] text-slate-500 file:mr-2 file:rounded-lg file:border-0 file:bg-blue-50 file:px-3 file:py-1.5 file:text-[11px] file:font-bold file:text-blue-700"
          />
        </Field>
      </div>
      <p className="text-[11px] text-slate-400">{t("Để trống thời điểm thì lấy thời điểm hiện tại. Biên lai: JPG, PNG hoặc PDF, tối đa 5 MB.")}</p>

      <div className="flex justify-end">
        <button type="submit" disabled={busy} className="rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-60">
          {busy ? t("Đang gửi...") : t("Gửi báo thanh toán")}
        </button>
      </div>
    </form>
  );
}

function RejectDialog({ payment, busy, onCancel, onSubmit }: { payment: PaymentRecord; busy: boolean; onCancel: () => void; onSubmit: (reason: string) => void }) {
  const [reason, setReason] = useState("");
  const [error, setError] = useState<string | null>(null);
  return (
    <div className="fixed inset-0 z-[55] flex items-center justify-center bg-slate-900/40 p-4" onClick={(e) => e.stopPropagation()}>
      <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-2xl">
        <h3 className="text-lg font-bold text-slate-900">{t("Từ chối thanh toán")} {formatMoney(payment.amount)}</h3>
        <p className="mt-1 text-xs text-slate-500">{t("Khoản phải trả không thay đổi. Cư dân sẽ nhận thông báo kèm lý do.")}</p>
        <textarea
          rows={3}
          maxLength={300}
          value={reason}
          onChange={(e) => {
            setReason(e.target.value);
            setError(null);
          }}
          placeholder={t("Ví dụ: Không thấy giao dịch trong sao kê ngân hàng")}
          className={`mt-3 ${inputClass}`}
        />
        {error && <p className="mt-1 text-[11px] font-semibold text-red-600">{error}</p>}
        <div className="mt-4 flex justify-end gap-3">
          <button type="button" onClick={onCancel} className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50">{t("Hủy")}</button>
          <button
            type="button"
            disabled={busy}
            onClick={() => {
              const invalid = validateRejectReason(reason);
              setError(invalid);
              if (!invalid) onSubmit(reason);
            }}
            className="rounded-lg bg-red-600 px-5 py-2 text-xs font-semibold text-white hover:bg-red-700 disabled:opacity-60"
          >
            {t("Từ chối")}
          </button>
        </div>
      </div>
    </div>
  );
}

// ------------------------------------------------------------------ owner: receiving bank account of each Mini-House

function AccountsTab({ authFetch, onSaved, onError }: { authFetch: AuthFetch; onSaved: (text: string) => void; onError: (text: string) => void }) {
  const [accounts, setAccounts] = useState<PaymentAccount[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  const load = useCallback(async () => {
    setError(null);
    setAccounts(null);
    try {
      setAccounts((await paymentApi.listAccounts(authFetch)).data);
    } catch (e) {
      setError(errorText(e));
    }
  }, [authFetch]);

  useEffect(() => {
    void load();
  }, [load]);

  if (error) return <ErrorBox text={error} onRetry={() => void load()} />;
  if (accounts === null) return <p className="p-8 text-center text-sm text-slate-500">{t("Đang tải...")}</p>;
  if (accounts.length === 0) {
    return <p className="rounded-2xl border border-slate-200 bg-white p-12 text-center text-sm font-semibold text-slate-900">{MSG01} {t("Bạn chưa có nhà trọ nào đang hoạt động.")}</p>;
  }
  return (
    <div className="space-y-4">
      <p className="text-xs text-slate-500">
        {t("Cư dân sẽ thấy tài khoản này khi chọn chuyển khoản, và trong các thông báo nhắc thanh toán. Hệ thống không trừ tiền tự động; bạn vẫn xác nhận từng khoản đã nhận.")}
      </p>
      <div className="grid gap-4 lg:grid-cols-2">
        {accounts.map((a) => (
          <AccountCard
            key={`${a.miniHouseId}-${a.updatedAt ?? ""}`}
            account={a}
            onSave={async (input) => {
              try {
                const { data } = await paymentApi.updateAccount(authFetch, a.miniHouseId, input);
                setAccounts((list) => list?.map((x) => (x.miniHouseId === data.miniHouseId ? data : x)) ?? null);
                onSaved(t("Đã lưu tài khoản nhận tiền của {0}.", a.miniHouseName));
                return null;
              } catch (e) {
                if (e instanceof PaymentApiError && e.field) return { field: e.field, text: e.message };
                onError(errorText(e));
                return null;
              }
            }}
          />
        ))}
      </div>
    </div>
  );
}

function AccountCard({
  account,
  onSave,
}: {
  account: PaymentAccount;
  onSave: (input: PaymentAccountInput) => Promise<{ field: string; text: string } | null>;
}) {
  const initial: PaymentAccountInput = {
    bankName: account.bankName ?? "",
    accountNumber: account.accountNumber ?? "",
    accountHolder: account.accountHolder ?? "",
    note: account.note ?? "",
  };
  const [editing, setEditing] = useState(!account.configured);
  const [form, setForm] = useState<PaymentAccountInput>(initial);
  const [errors, setErrors] = useState<PaymentAccountErrors>({});
  const [busy, setBusy] = useState(false);

  const edit = (key: keyof PaymentAccountInput, value: string) => {
    setForm((f) => ({ ...f, [key]: value }));
    setErrors((e) => ({ ...e, [key]: undefined }));
  };

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    const found = validatePaymentAccount(form);
    setErrors(found);
    if (Object.keys(found).length > 0) return;
    setBusy(true);
    const failed = await onSave(form);
    setBusy(false);
    if (failed) setErrors({ [failed.field]: failed.text } as PaymentAccountErrors);
  };

  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-4">
      <div className="flex items-center justify-between gap-2">
        <h4 className="text-sm font-bold text-slate-900">{account.miniHouseName}</h4>
        <Badge className={account.configured ? "bg-emerald-100 text-emerald-700" : "bg-amber-100 text-amber-700"}>
          {account.configured ? t("Đã cài đặt") : t("Chưa có tài khoản")}
        </Badge>
      </div>

      {!editing ? (
        <div className="mt-3 space-y-1 text-xs">
          <Line label={t("Ngân hàng")} value={account.bankName ?? ""} />
          <Line label={t("Số tài khoản")} value={account.accountNumber ?? ""} bold />
          <Line label={t("Chủ tài khoản")} value={account.accountHolder ?? ""} />
          {account.note && <p className="pt-1 text-[11px] text-slate-500">{account.note}</p>}
          <p className="pt-1 text-[11px] text-slate-400">{t("Cập nhật lúc")} {formatDateTime(account.updatedAt)}</p>
          <div className="flex justify-end pt-2">
            <button type="button" onClick={() => setEditing(true)} className="rounded-lg border border-slate-300 px-3 py-1.5 font-bold text-slate-900 hover:bg-slate-50">
              {t("Sửa")}
            </button>
          </div>
        </div>
      ) : (
        <form onSubmit={submit} noValidate className="mt-3 space-y-3">
          <div className="grid grid-cols-2 gap-3">
            <Field label={t("Ngân hàng *")} error={errors.bankName}>
              <input value={form.bankName} maxLength={100} placeholder="Vietcombank" onChange={(e) => edit("bankName", e.target.value)} className={inputClass} />
            </Field>
            <Field label={t("Số tài khoản *")} error={errors.accountNumber}>
              <input inputMode="numeric" value={form.accountNumber} maxLength={30} placeholder="0123456789" onChange={(e) => edit("accountNumber", e.target.value)} className={inputClass} />
            </Field>
          </div>
          <Field label={t("Chủ tài khoản *")} error={errors.accountHolder}>
            <input value={form.accountHolder} maxLength={100} placeholder="NGUYEN VAN A" onChange={(e) => edit("accountHolder", e.target.value)} className={inputClass} />
          </Field>
          {form.accountHolder.trim() && <p className="-mt-2 text-[11px] text-slate-400">{t("Sẽ lưu là:")} {toAccountHolder(form.accountHolder)}</p>}
          <Field label={t("Ghi chú cho cư dân")} error={errors.note}>
            <input value={form.note} maxLength={200} placeholder={t("Ví dụ: chi nhánh Cần Thơ")} onChange={(e) => edit("note", e.target.value)} className={inputClass} />
          </Field>
          <div className="flex justify-end gap-2">
            {account.configured && (
              <button type="button" onClick={() => { setForm(initial); setErrors({}); setEditing(false); }} className="rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-bold text-slate-900 hover:bg-slate-50">
                {t("Hủy")}
              </button>
            )}
            <button type="submit" disabled={busy} className="rounded-lg bg-blue-600 px-4 py-1.5 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-60">
              {busy ? t("Đang lưu...") : t("Lưu")}
            </button>
          </div>
        </form>
      )}
    </div>
  );
}

// ------------------------------------------------------------------ owner: dues of a new period

/**
 * Vietnamese month picker ("Tháng 01 … Tháng 12" + year) instead of the browser's month input, whose labels follow the
 * browser language. `allowEmpty` adds "Tất cả các kỳ" (value ""); `min` / `max` (yyyy-MM) limit the choice.
 */
function MonthPicker({ value, onChange, allowEmpty = false, min, max }: {
  value: string;
  onChange: (period: string) => void;
  allowEmpty?: boolean;
  min?: string;
  max?: string;
}) {
  const now = currentPeriod();
  const first = min ?? shiftPeriod(now, -36);
  const last = max ?? shiftPeriod(now, 12);
  const years: number[] = [];
  for (let y = Number(last.slice(0, 4)); y >= Number(first.slice(0, 4)); y--) years.push(y);
  const [year, month] = value ? value.split("-") : [now.slice(0, 4), ""];
  const inRange = (y: string, m: string) => `${y}-${m}` >= first && `${y}-${m}` <= last;
  const months = Array.from({ length: 12 }, (_, i) => String(i + 1).padStart(2, "0"));

  const pick = (y: string, m: string) => {
    if (!m) return onChange("");
    // Keep the choice inside the allowed range when only the year changes.
    const clamped = inRange(y, m) ? `${y}-${m}` : `${y}-${m}` < first ? first : last;
    onChange(clamped);
  };

  return (
    <div className="mt-1 flex gap-2">
      <select aria-label={t("Tháng")} value={month} onChange={(e) => pick(year, e.target.value)} className={inputClass}>
        {allowEmpty && <option value="">{t("Tất cả các kỳ")}</option>}
        {months.map((m) => (
          <option key={m} value={m} disabled={!inRange(year, m)}>{t("Tháng")} {m}</option>
        ))}
      </select>
      <select aria-label={t("Năm")} value={year} disabled={allowEmpty && !month} onChange={(e) => pick(e.target.value, month || "01")} className={`${inputClass} w-28`}>
        {years.map((y) => (
          <option key={y} value={String(y)}>{t("Năm")} {y}</option>
        ))}
      </select>
    </div>
  );
}

/** Removes a wrong due nobody has paid or reported yet, with the reason the resident is told. */
function DeleteDueBox({ due, busy, onDelete }: { due: Due; busy: boolean; onDelete: (reason: string) => Promise<void> }) {
  const [opened, setOpened] = useState(false);
  const [reason, setReason] = useState("");
  const [error, setError] = useState<string | null>(null);

  const submit = () => {
    const text = reason.trim();
    if (text.length < DELETE_REASON.min || text.length > DELETE_REASON.max) {
      setError(t("Lý do phải từ {0} đến {1} ký tự.", DELETE_REASON.min, DELETE_REASON.max));
      return;
    }
    void onDelete(text);
  };

  if (!opened) {
    return (
      <div className="flex items-center justify-between gap-3 rounded-2xl border border-slate-200 px-4 py-3 text-xs text-slate-500">
        <span>{t("Lập sai (nhầm kỳ, sai tiền phòng, thiếu hóa đơn)? Khoản chưa có thanh toán có thể xóa để tạo lại.")}</span>
        <button type="button" onClick={() => setOpened(true)} className="shrink-0 rounded-lg border border-red-200 px-3 py-1.5 font-bold text-red-700 hover:bg-red-50">
          {t("Xóa khoản thu")}
        </button>
      </div>
    );
  }
  return (
    <div className="space-y-2 rounded-2xl border border-red-200 bg-red-50/50 p-4 text-xs">
      <p className="font-bold text-red-800">{t("Xóa khoản thu kỳ")} {formatPeriod(due.periodMonth)} · {formatMoney(due.totalAmount)}</p>
      <p className="text-slate-600">{t("Cư dân sẽ nhận thông báo kèm lý do. Hóa đơn điện nước (nếu có) được giữ lại và sẽ cộng vào khi bạn tạo khoản thu lại.")}</p>
      <textarea value={reason} onChange={(e) => { setReason(e.target.value); setError(null); }} rows={2} maxLength={DELETE_REASON.max}
        placeholder={t("Lý do, ví dụ: tạo nhầm kỳ")} className="w-full rounded-lg border border-slate-300 px-3 py-2 text-xs focus:border-blue-500 focus:outline-none" />
      {error && <p className="font-semibold text-red-600">{error}</p>}
      <div className="flex justify-end gap-2">
        <button type="button" onClick={() => { setOpened(false); setReason(""); setError(null); }} className="rounded-lg border border-slate-300 px-3 py-1.5 font-bold text-slate-700 hover:bg-white">{t("Không xóa")}</button>
        <button type="button" disabled={busy} onClick={submit} className="rounded-lg bg-red-600 px-3 py-1.5 font-semibold text-white hover:bg-red-700 disabled:opacity-60">
          {busy ? t("Đang xóa...") : t("Xác nhận xóa")}
        </button>
      </div>
    </div>
  );
}

/** "Đã tạo 2 khoản thu, cộng tiền điện nước vào 1 khoản thu kỳ 10/2026." */
function generatedText(result: GenerateDuesResult): string {
  const parts = [
    result.createdCount > 0 ? t("tạo {0} khoản thu", result.createdCount) : null,
    result.updated.length > 0 ? t("cộng tiền điện nước vào {0} khoản thu", result.updated.length) : null,
  ].filter(Boolean);
  return t("Đã {0} kỳ {1}.", parts.join(", "), formatPeriod(result.periodMonth));
}

function GenerateDuesDialog({ authFetch, onClose, onDone }: { authFetch: AuthFetch; onClose: () => void; onDone: (result: GenerateDuesResult) => void }) {
  const thisMonth = currentPeriod();
  const lastMonth = shiftPeriod(thisMonth, -1);
  const minPeriod = shiftPeriod(thisMonth, -12);
  // Usual practice: the month just ended is billed at the start of the next month (e.g. 10/2026 on 01/11, due 05/11).
  const [period, setPeriodState] = useState(billingPeriod());
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<GenerateDuesResult | null>(null);
  const [pastConfirmed, setPastConfirmed] = useState(false);
  // Older than last month: its collection month has passed, so the dues are created already overdue.
  const isPast = period < lastMonth;
  const [preview, setPreview] = useState<DuePreview[] | null>(null);
  const toApply = (preview ?? []).filter((p) => p.action !== "Skip");

  // What each contract will get, before anything is saved (rent of the days lived, issued utility bill, due date).
  useEffect(() => {
    if (result || period > thisMonth || period < minPeriod) return;
    let alive = true;
    setPreview(null);
    paymentApi.previewDues(authFetch, period)
      .then(({ data }) => alive && setPreview(data))
      .catch((e) => alive && (setPreview([]), setError(errorText(e))));
    return () => { alive = false; };
  }, [authFetch, period, result, thisMonth, minPeriod]);

  const setPeriod = (value: string) => {
    setPeriodState(value);
    setError(null);
    setPastConfirmed(false);
  };

  /** Same rules as GenerateDuesHandler, so most mistakes are caught before calling the API. */
  const validate = (): string | null => {
    if (!/^\d{4}-(0[1-9]|1[0-2])$/.test(period)) return t("Vui lòng chọn kỳ thu.");
    if (period > thisMonth) return t("Chưa thể tạo khoản thu kỳ {0}: tháng này chưa đến nên chưa có hóa đơn điện nước.", formatPeriod(period));
    if (period < minPeriod) return t("Chỉ tạo được khoản thu từ kỳ {0} đến kỳ {1}.", formatPeriod(minPeriod), formatPeriod(thisMonth));
    if (isPast && !pastConfirmed) return t("Hạn thu của kỳ này đã qua. Vui lòng tích xác nhận bên dưới nếu vẫn muốn tạo khoản thu.");
    return null;
  };

  const run = async () => {
    const invalid = validate();
    if (invalid) {
      setError(invalid);
      return;
    }
    setBusy(true);
    setError(null);
    try {
      const { data } = await paymentApi.generateDues(authFetch, period);
      setResult(data);
      onDone(data);
    } catch (e) {
      setError(errorText(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-slate-900/40 p-4" onClick={onClose} role="dialog" aria-modal="true">
      <div className="max-h-[90vh] w-full max-w-2xl overflow-y-auto rounded-2xl bg-white p-6 shadow-2xl" onClick={(e) => e.stopPropagation()}>
        <h3 className="text-lg font-bold text-slate-900">{t("Tạo khoản thu kỳ mới")}</h3>
        <p className="mt-1 text-xs text-slate-500">
          {t("Mỗi hợp đồng đang hiệu lực sẽ có một khoản thu gồm")} <b>{t("tiền thuê + hóa đơn điện nước đã phát hành")}</b> {t("của kỳ (tạo ở trang Hóa đơn điện nước). Hạn thanh toán là ngày thanh toán trong hợp đồng của tháng kế tiếp. Nếu hóa đơn được tạo sau khoản thu, bấm tạo lại để cộng hóa đơn vào khoản đó. Cư dân sẽ nhận thông báo.")}
        </p>

        {!result ? (
          <>
            <div className="mt-4 text-xs font-bold text-slate-900">{t("Kỳ thu *")}</div>
            <div className="mt-1 grid grid-cols-2 gap-2">
              {[
                { value: lastMonth, title: t("Tháng trước") },
                { value: thisMonth, title: t("Tháng này") },
              ].map((o) => (
                <button
                  key={o.value}
                  type="button"
                  onClick={() => setPeriod(o.value)}
                  className={`rounded-lg border p-3 text-left transition-all ${period === o.value ? "border-blue-600 bg-blue-50 ring-1 ring-blue-600" : "border-slate-300 hover:bg-slate-50"}`}
                >
                  <div className="text-xs font-bold text-slate-900">{o.title}</div>
                  <div className="text-[11px] text-slate-500">{t("Tháng")} {formatPeriod(o.value)}</div>
                </button>
              ))}
            </div>
            <div className="mt-3 text-[11px] font-semibold text-slate-500">{t("Hoặc chọn kỳ khác")}</div>
            <MonthPicker value={period} onChange={setPeriod} min={minPeriod} max={thisMonth} />
            <p className="mt-2 rounded-lg bg-slate-50 px-3 py-2 text-[11px] text-slate-500">
              {t("Kỳ")} <b className="text-slate-900">{formatPeriod(period)}</b>{t(": tiền phòng và điện nước tháng")} {formatPeriod(period)}{t(", thu trong tháng")}{" "}
              <b className="text-slate-900">{formatPeriod(shiftPeriod(period, 1))}</b> {t("(hạn theo ngày thanh toán của từng hợp đồng, ví dụ ngày 5).")}
            </p>
            {period === thisMonth && (
              <p className="mt-2 rounded-lg border border-blue-100 bg-blue-50 px-3 py-2 text-[11px] text-blue-800">
                {t("Tháng")} {formatPeriod(period)} {t("chưa kết thúc. Nên tạo khoản thu sau khi đã chốt số và tạo hóa đơn điện nước của tháng; nếu tạo trước, khoản thu chỉ gồm tiền phòng và được cộng điện nước khi bấm tạo lại.")}
              </p>
            )}
            {isPast && (
              <div className="mt-2 rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-[11px] text-amber-800">
                <p>
                  <b>{t("Hạn thu kỳ")} {formatPeriod(period)} {t("đã qua.")}</b> {t("Khoản thu sẽ được ghi nhận")} <b>{t("quá hạn ngay")}</b> {t("và cư dân nhận thông báo quá hạn. Chỉ nên tạo để bổ sung khoản thu còn thiếu.")}
                </p>
                <label className="mt-2 flex items-center gap-2 font-semibold">
                  <input type="checkbox" checked={pastConfirmed} onChange={(e) => { setPastConfirmed(e.target.checked); setError(null); }} />
                  {t("Tôi hiểu, vẫn tạo khoản thu kỳ này")}
                </label>
              </div>
            )}
            <div className="mt-4 text-xs font-bold text-slate-900">{t("Xem trước (")}{toApply.length} {t("khoản sẽ tạo / cập nhật)")}</div>
            {preview === null ? (
              <p className="mt-1 text-[11px] text-slate-500">{t("Đang tính...")}</p>
            ) : preview.length === 0 ? (
              <p className="mt-1 text-[11px] text-slate-500">{t("Không có hợp đồng nào đang hiệu lực trong kỳ này.")}</p>
            ) : (
              <ul className="mt-1 max-h-72 divide-y divide-slate-100 overflow-y-auto rounded-lg border border-slate-200">
                {preview.map((p) => (
                  <li key={p.contractNo} className={`px-3 py-2 text-[11px] ${p.action === "Skip" ? "bg-slate-50 text-slate-400" : "text-slate-600"}`}>
                    <div className="flex items-start justify-between gap-3">
                      <span>
                        <b className={p.action === "Skip" ? "" : "text-slate-900"}>{p.roomCode}</b> · {p.miniHouseName} · {p.residentName}
                        {p.action !== "Skip" && (
                          <span className="block">
                            {p.rentAmount !== null && <>{t("Tiền phòng")} {formatMoney(p.rentAmount)}{p.rentDays < p.daysInPeriod ? t(" ({0}/{1} ngày)", p.rentDays, p.daysInPeriod) : ""} + </>}
                            {t("điện nước")} {p.invoiceNo ? `${formatMoney(p.utilityAmount)} (${p.invoiceNo})` : <span className="font-semibold text-amber-700">{t("chưa có hóa đơn")}</span>}
                            {p.otherAmount > 0 && <> {t("+ sửa chữa")} {formatMoney(p.otherAmount)}</>}
                            {" "}{t("· hạn")} {formatDate(p.dueDate)}
                          </span>
                        )}
                        {p.note && <span className="block italic">{p.note}</span>}
                      </span>
                      <span className="shrink-0 text-right">
                        {p.action === "Skip" ? t("Bỏ qua") : <b className="text-slate-900">{p.action === "AddUtilities" ? "+" : ""}{formatMoney(p.action === "AddUtilities" ? p.utilityAmount : p.totalAmount)}</b>}
                      </span>
                    </div>
                  </li>
                ))}
              </ul>
            )}
            {error && (
              <div role="alert" className="mt-2 flex items-start gap-2 rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-xs text-rose-700">
                <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
                <span>{error}</span>
              </div>
            )}
            <div className="mt-5 flex justify-end gap-3">
              <button type="button" onClick={onClose} className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50">{t("Hủy")}</button>
              <button type="button" disabled={busy || (isPast && !pastConfirmed) || toApply.length === 0} onClick={() => void run()} className="rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-60">
                {busy ? t("Đang tạo...") : toApply.length ? t("Tạo {0} khoản thu", toApply.length) : t("Không có gì để tạo")}
              </button>
            </div>
          </>
        ) : (
          <div className="mt-4 space-y-3 text-xs">
            <p className="flex items-center gap-2 font-bold text-slate-900">
              <CheckCircle2 className="h-4 w-4 text-emerald-600" aria-hidden="true" />
              {generatedText(result)}
            </p>
            {result.warnings.length > 0 && (
              <div className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-amber-800">
                <div className="mb-1 font-bold">{t("Cần lưu ý (")}{result.warnings.length})</div>
                <ul className="list-disc space-y-0.5 pl-4">
                  {result.warnings.map((w) => <li key={w}>{w}</li>)}
                </ul>
              </div>
            )}
            {[...result.created, ...result.updated].length > 0 && (
              <ul className="divide-y divide-slate-100 rounded-lg border border-slate-200">
                {[...result.created, ...result.updated].map((d) => (
                  <li key={d.id} className="flex justify-between gap-3 px-3 py-2">
                    <span>
                      {d.roomCode} · {d.miniHouseName} · {d.residentName}
                      <span className="block text-[11px] text-slate-500">
                        {t("Thuê")} {formatMoney(d.rentAmount)} {t("+ điện nước")} {formatMoney(d.utilityAmount)}
                        {result.updated.some((u) => u.id === d.id) && <b className="ml-1 text-blue-700">{t("(vừa cộng điện nước)")}</b>}
                      </span>
                    </span>
                    <span className="shrink-0 font-bold">{formatMoney(d.totalAmount)}</span>
                  </li>
                ))}
              </ul>
            )}
            {result.skipped.length > 0 && (
              <div>
                <div className="mb-1 font-bold text-slate-500">{t("Bỏ qua")} {result.skipped.length} {t("hợp đồng")}</div>
                <ul className="space-y-1 text-slate-500">
                  {result.skipped.map((s) => (
                    <li key={s.contractNo}>{s.roomCode} · {s.miniHouseName} {t("(HĐ")} {s.contractNo}): {s.reason}</li>
                  ))}
                </ul>
              </div>
            )}
            <div className="flex justify-end">
              <button type="button" onClick={onClose} className="rounded-lg bg-blue-600 px-5 py-2 font-semibold text-white hover:bg-blue-700">Xong</button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

// ------------------------------------------------------------------ small UI pieces

function Choice({ checked, onSelect, title, hint, disabled = false }: { checked: boolean; onSelect: () => void; title: string; hint: string; disabled?: boolean }) {
  return (
    <button
      type="button"
      role="radio"
      aria-checked={checked}
      disabled={disabled}
      onClick={onSelect}
      className={`rounded-lg border p-3 text-left transition-all disabled:cursor-not-allowed disabled:opacity-50 ${checked ? "border-blue-600 bg-blue-50 ring-1 ring-blue-600" : "border-slate-300 hover:bg-slate-50"}`}
    >
      <div className="text-xs font-bold text-slate-900">{title}</div>
      <div className="mt-0.5 text-[11px] text-slate-500">{hint}</div>
    </button>
  );
}

function Badge({ className, children }: { className: string; children: React.ReactNode }) {
  return <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset ${className}`}>{children}</span>;
}

function Line({ label, value, bold }: { label: string; value: string; bold?: boolean }) {
  return (
    <div className={`flex justify-between py-0.5 ${bold ? "font-bold text-slate-900" : "text-slate-500"}`}>
      <span>{label}</span>
      <span>{value}</span>
    </div>
  );
}

function Field({ label, error, children }: { label: string; error?: string; children: React.ReactNode }) {
  return (
    <label className="block text-xs font-bold text-slate-900">
      {label}
      <div className="mt-1">{children}</div>
      {error && <span className="mt-1 block text-[11px] font-semibold text-red-600">{error}</span>}
    </label>
  );
}

function ErrorBox({ text, onRetry }: { text: string; onRetry: () => void }) {
  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-8 text-center">
      <p className="text-sm text-slate-500">{text}</p>
      <button type="button" onClick={onRetry} className="mt-4 rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white">{t("Thử lại")}</button>
    </div>
  );
}
