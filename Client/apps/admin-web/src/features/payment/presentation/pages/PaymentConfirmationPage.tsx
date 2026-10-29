import { useCallback, useEffect, useMemo, useState } from "react";
import { useSearchParams } from "react-router-dom";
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
  currentPeriod,
  remindedRecently,
  toAccountHolder,
  validatePaymentAccount,
  formatDate,
  formatDateTime,
  formatMoney,
  formatPeriod,
  validateRecordPayment,
  validateRejectReason,
  validateReportPayment,
  type Due,
  type DueDetail,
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

export type Tab = "dues" | "history" | "accounts";
type Toast = { kind: "success" | "error"; text: string };

const DUE_STATUS_STYLE: Record<DueStatus, string> = {
  Unpaid: "bg-slate-100 text-slate-700",
  PartiallyPaid: "bg-amber-100 text-amber-700",
  Paid: "bg-emerald-100 text-emerald-700",
  Overdue: "bg-red-100 text-red-700",
  Cancelled: "bg-slate-100 text-slate-500",
};

const PAYMENT_STATUS_STYLE: Record<PaymentStatus, string> = {
  Pending: "bg-amber-100 text-amber-700",
  Confirmed: "bg-emerald-100 text-emerald-700",
  Rejected: "bg-red-100 text-red-700",
};

const inputClass = "w-full rounded-xl border border-[#D5E5DD] bg-white px-3 py-2 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none";

function errorText(error: unknown): string {
  return error instanceof PaymentApiError ? error.message : MSG15;
}

/**
 * FE-23 Monthly Payment Management: UC-107 dues (+ generating a period), UC-108 record, UC-109 confirm/reject,
 * overdue and reminders, UC-110 history; residents report their own payments for the owner to confirm.
 */
export function PaymentConfirmationPage({ initialTab = "dues" }: { initialTab?: Tab } = {}) {
  const { authFetch, user } = useAuth();
  const isOwner = user?.role === "OWNER";
  const [tab, setTab] = useState<Tab>(initialTab);
  // The resident menu opens this page on "dues" or "history"; switching between the two items keeps the component.
  useEffect(() => setTab(initialTab), [initialTab]);
  const [toast, setToast] = useState<Toast | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const [generating, setGenerating] = useState(false);

  // `?due=<id>` (e.g. from a notification) opens that due directly.
  const [searchParams, setSearchParams] = useSearchParams();
  const linkedDue = searchParams.get("due");
  const [openDueId, setOpenDueId] = useState<string | null>(null);
  useEffect(() => {
    if (linkedDue) setOpenDueId(linkedDue);
  }, [linkedDue]);
  const closeDue = useCallback(() => {
    setOpenDueId(null);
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
    <div className="space-y-6">
      {toast && (
        <div role="status" className={`fixed right-6 top-6 z-[70] rounded-xl px-4 py-3 text-xs font-bold text-white shadow-lg ${toast.kind === "success" ? "bg-[#18B878]" : "bg-red-600"}`}>
          {toast.text}
        </div>
      )}

      <div className="flex flex-wrap items-end justify-between gap-4">
        <div>
          <div className="text-xs font-semibold uppercase tracking-wider text-[#18B878]">Thanh toán hàng tháng</div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            {isOwner ? "Khoản phải thu & thanh toán" : "Khoản phải trả của tôi"}
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            {isOwner
              ? "Tiền thuê và điện nước theo kỳ của các phòng bạn quản lý; tạo khoản thu, xác nhận và theo dõi thanh toán."
              : "Chọn một khoản để thanh toán bằng chuyển khoản hoặc tiền mặt, trả toàn bộ hoặc trả một phần."}
          </p>
        </div>
        {isOwner && (
          <button type="button" onClick={() => setGenerating(true)} className="rounded-xl bg-[#18B878] px-4 py-2 text-xs font-bold text-white shadow-sm hover:bg-[#15a26a]">
            + Tạo khoản thu kỳ mới
          </button>
        )}
      </div>

      <div className="flex gap-2 border-b border-[#E1E9E6] pb-3">
        {((isOwner ? ["dues", "history", "accounts"] : ["dues", "history"]) as Tab[]).map((t) => (
          <button
            key={t}
            type="button"
            onClick={() => setTab(t)}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${tab === t ? "bg-[#18B878] text-white shadow-sm" : "text-[#60758A] hover:bg-[#F4F8F6]"}`}
          >
            {t === "dues" ? (isOwner ? "Khoản phải thu" : "Khoản phải trả") : t === "history" ? "Lịch sử thanh toán" : "Tài khoản nhận tiền"}
          </button>
        ))}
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
      ) : tab === "history" ? (
        <HistoryTab authFetch={authFetch} isOwner={isOwner} reloadKey={reloadKey} onOpen={setOpenDueId} />
      ) : (
        <AccountsTab authFetch={authFetch} onSaved={(text) => showToast({ kind: "success", text })} onError={(text) => showToast({ kind: "error", text })} />
      )}

      {openDueId && (
        <DueDrawer
          authFetch={authFetch}
          dueId={openDueId}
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
            showToast({ kind: "success", text: `Đã tạo ${result.createdCount} khoản thu cho kỳ ${formatPeriod(result.periodMonth)}.` });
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
      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <Kpi label={isOwner ? "Tổng phải thu" : "Tổng phải trả"} value={formatMoney(totals.total)} />
        <Kpi label={isOwner ? "Đã thu" : "Đã trả"} value={formatMoney(totals.paid)} tone="green" />
        <Kpi label="Còn nợ" value={formatMoney(totals.outstanding)} tone={totals.outstanding > 0 ? "amber" : undefined} />
        <Kpi label="Khoản quá hạn" value={String(totals.overdue)} tone={totals.overdue > 0 ? "red" : undefined} />
      </div>

      {isOwner && totals.overdue > 0 && (
        <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-red-200 bg-red-50 px-4 py-3 text-xs text-red-800">
          <span>
            <b>{totals.overdue} khoản quá hạn.</b> Gửi thông báo nhắc kèm số tiền, hạn và tài khoản nhận tiền cho các cư dân này.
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
                    ? `Đã nhắc ${data.remindedCount} cư dân.${data.skippedCount ? ` Bỏ qua ${data.skippedCount} khoản đã nhắc trong 24 giờ hoặc cư dân chưa có tài khoản.` : ""}`
                    : "Các khoản quá hạn đều đã được nhắc trong 24 giờ qua.",
                );
              } catch (e) {
                onError(errorText(e));
              } finally {
                setReminding(false);
              }
            }}
            className="rounded-lg bg-red-600 px-3 py-1.5 font-bold text-white hover:bg-red-700 disabled:opacity-60"
          >
            {reminding ? "Đang gửi..." : "Nhắc tất cả khoản quá hạn"}
          </button>
        </div>
      )}

      {totals.waiting > 0 && (
        <div className="rounded-2xl border border-amber-200 bg-amber-50 px-4 py-3 text-xs font-semibold text-amber-800">
          {isOwner
            ? `Có ${totals.waiting} khoản cư dân đã báo thanh toán, đang chờ bạn kiểm tra và xác nhận.`
            : `Có ${totals.waiting} khoản bạn đã báo thanh toán, đang chờ chủ nhà xác nhận.`}
        </div>
      )}

      <div className="flex flex-wrap items-end gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4">
        <label className="text-xs font-bold text-[#102A43]">
          Kỳ
          <input type="month" value={filter.period} onChange={(e) => setFilter({ ...filter, period: e.target.value })} className={`mt-1 ${inputClass}`} />
        </label>
        <label className="text-xs font-bold text-[#102A43]">
          Trạng thái
          <select value={filter.status} onChange={(e) => setFilter({ ...filter, status: e.target.value as DueFilter["status"] })} className={`mt-1 ${inputClass}`}>
            <option value="open">{isOwner ? "Còn phải thu" : "Còn phải trả"}</option>
            <option value="">Tất cả (kể cả đã thanh toán)</option>
            {(Object.keys(DUE_STATUS_LABELS) as DueStatus[]).map((s) => (
              <option key={s} value={s}>{DUE_STATUS_LABELS[s]}</option>
            ))}
          </select>
        </label>
        {isOwner && houses.length > 1 && (
          <label className="text-xs font-bold text-[#102A43]">
            Mini-House
            <select value={filter.miniHouseId} onChange={(e) => setFilter({ ...filter, miniHouseId: e.target.value })} className={`mt-1 ${inputClass}`}>
              <option value="">Tất cả</option>
              {houses.map((h) => (
                <option key={h.id} value={h.id}>{h.name}</option>
              ))}
            </select>
          </label>
        )}
        {(filter.period || filter.status !== "open" || filter.miniHouseId) && (
          <button type="button" onClick={() => setFilter(defaultFilter)} className="rounded-xl px-3 py-2 text-xs font-bold text-[#18B878] hover:underline">
            Xóa bộ lọc
          </button>
        )}
      </div>

      {error ? (
        <ErrorBox text={error} onRetry={() => void load()} />
      ) : dues === null ? (
        <p className="p-8 text-center text-sm text-[#60758A]">Đang tải...</p>
      ) : visible.length === 0 ? (
        <div className="rounded-3xl border border-[#E1E9E6] bg-white p-12 text-center text-sm font-semibold text-[#102A43]">
          {hidden > 0
            ? isOwner ? "Tất cả các khoản đã được thu đủ." : "Bạn đã thanh toán đủ tất cả các khoản."
            : isOwner ? `${MSG01} Bấm “Tạo khoản thu kỳ mới” để lập khoản thu cho các hợp đồng đang hiệu lực.` : MSG01}
          {hidden > 0 && <HiddenNote count={hidden} onShow={() => setFilter({ ...filter, status: "" })} />}
        </div>
      ) : (
        <>
        {hidden > 0 && <HiddenNote count={hidden} onShow={() => setFilter({ ...filter, status: "" })} />}
        <div className="overflow-x-auto rounded-2xl border border-[#E1E9E6] bg-white">
          <table className="w-full text-left text-xs">
            <thead className="bg-[#F8FAF9] text-[11px] uppercase text-[#60758A]">
              <tr>
                <th className="px-4 py-3">Kỳ</th>
                <th className="px-4 py-3">Phòng</th>
                {isOwner && <th className="px-4 py-3">Cư dân</th>}
                <th className="px-4 py-3 text-right">Tổng</th>
                <th className="px-4 py-3 text-right">Đã trả</th>
                <th className="px-4 py-3 text-right">Còn nợ</th>
                <th className="px-4 py-3">Hạn</th>
                <th className="px-4 py-3">Trạng thái</th>
                {!isOwner && <th className="px-4 py-3" />}
              </tr>
            </thead>
            <tbody>
              {duePage.items.map((d) => (
                <tr key={d.id} onClick={() => onOpen(d.id)} className="cursor-pointer border-t border-[#F0F4F2] hover:bg-[#F4F8F6]">
                  <td className="px-4 py-3 font-bold text-[#102A43]">{formatPeriod(d.periodMonth)}</td>
                  <td className="px-4 py-3">
                    <div className="font-semibold text-[#102A43]">{d.roomCode}</div>
                    <div className="text-[11px] text-[#8C9BA8]">{d.miniHouseName}</div>
                  </td>
                  {isOwner && <td className="px-4 py-3 text-[#102A43]">{d.residentName}</td>}
                  <td className="px-4 py-3 text-right font-semibold text-[#102A43]">{formatMoney(d.totalAmount)}</td>
                  <td className="px-4 py-3 text-right text-emerald-700">{formatMoney(d.paidAmount)}</td>
                  <td className="px-4 py-3 text-right font-bold text-[#102A43]">
                    {formatMoney(d.outstandingAmount)}
                    {d.pendingAmount > 0 && <div className="text-[10px] font-semibold text-amber-700">Chờ xác nhận {formatMoney(d.pendingAmount)}</div>}
                  </td>
                  <td className="px-4 py-3 text-[#60758A]">{formatDate(d.dueDate)}</td>
                  <td className="px-4 py-3">
                    <Badge className={DUE_STATUS_STYLE[d.status]}>{DUE_STATUS_LABELS[d.status]}</Badge>
                    {d.daysOverdue > 0 && <div className="mt-1 text-[10px] font-bold text-red-700">Quá hạn {d.daysOverdue} ngày</div>}
                  </td>
                  {!isOwner && (
                    <td className="px-4 py-3 text-right">
                      {d.payableAmount > 0 && d.status !== "Cancelled" && (
                        <span className="rounded-lg bg-[#18B878] px-3 py-1.5 text-[11px] font-bold text-white">Thanh toán</span>
                      )}
                    </td>
                  )}
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pagination state={duePage} unit="khoản" />
        </>
      )}
    </div>
  );
}

function HiddenNote({ count, onShow }: { count: number; onShow: () => void }) {
  return (
    <p className="mt-2 text-center text-xs font-normal text-[#60758A]">
      Đã ẩn {count} khoản đã thanh toán xong hoặc đã hủy.{" "}
      <button type="button" onClick={onShow} className="font-bold text-[#18B878] hover:underline">Xem tất cả</button>
    </p>
  );
}

// ------------------------------------------------------------------ UC-110 history

function HistoryTab({ authFetch, isOwner, reloadKey, onOpen }: { authFetch: AuthFetch; isOwner: boolean; reloadKey: number; onOpen: (id: string) => void }) {
  const [filter, setFilter] = useState<PaymentFilter>({ period: "", status: "", miniHouseId: "" });
  const [payments, setPayments] = useState<PaymentRecord[] | null>(null);
  const paymentPage = usePagination(payments ?? [], 20);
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
      <div className="flex flex-wrap items-end gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4">
        <label className="text-xs font-bold text-[#102A43]">
          Kỳ
          <input type="month" value={filter.period} onChange={(e) => setFilter({ ...filter, period: e.target.value })} className={`mt-1 ${inputClass}`} />
        </label>
        <label className="text-xs font-bold text-[#102A43]">
          Trạng thái
          <select value={filter.status} onChange={(e) => setFilter({ ...filter, status: e.target.value as PaymentStatus | "" })} className={`mt-1 ${inputClass}`}>
            <option value="">Tất cả</option>
            {(Object.keys(PAYMENT_STATUS_LABELS) as PaymentStatus[]).map((s) => (
              <option key={s} value={s}>{PAYMENT_STATUS_LABELS[s]}</option>
            ))}
          </select>
        </label>
      </div>

      {error ? (
        <ErrorBox text={error} onRetry={() => void load()} />
      ) : payments === null ? (
        <p className="p-8 text-center text-sm text-[#60758A]">Đang tải...</p>
      ) : payments.length === 0 ? (
        <p className="rounded-3xl border border-[#E1E9E6] bg-white p-12 text-center text-sm font-semibold text-[#102A43]">{MSG01}</p>
      ) : (
        <div className="overflow-x-auto rounded-2xl border border-[#E1E9E6] bg-white">
          <table className="w-full text-left text-xs">
            <thead className="bg-[#F8FAF9] text-[11px] uppercase text-[#60758A]">
              <tr>
                <th className="px-4 py-3">Thời điểm</th>
                <th className="px-4 py-3">Kỳ / Phòng</th>
                {isOwner && <th className="px-4 py-3">Cư dân</th>}
                <th className="px-4 py-3 text-right">Số tiền</th>
                <th className="px-4 py-3">Hình thức</th>
                <th className="px-4 py-3">Trạng thái</th>
              </tr>
            </thead>
            <tbody>
              {paymentPage.items.map((p) => (
                <tr key={p.id} onClick={() => onOpen(p.monthlyDueId)} className="cursor-pointer border-t border-[#F0F4F2] hover:bg-[#F4F8F6]">
                  <td className="px-4 py-3 text-[#102A43]">{formatDateTime(p.paidAt)}</td>
                  <td className="px-4 py-3">
                    <div className="font-semibold text-[#102A43]">{formatPeriod(p.periodMonth)} · {p.roomCode}</div>
                    <div className="text-[11px] text-[#8C9BA8]">{p.miniHouseName}</div>
                  </td>
                  {isOwner && <td className="px-4 py-3 text-[#102A43]">{p.residentName}</td>}
                  <td className="px-4 py-3 text-right font-bold text-[#102A43]">{formatMoney(p.amount)}</td>
                  <td className="px-4 py-3 text-[#60758A]">
                    {METHOD_LABELS[p.method] ?? p.method}
                    {p.referenceCode && <div className="font-mono text-[10px]">{p.referenceCode}</div>}
                    <div className="text-[10px]">{p.reportedByResident ? "Cư dân báo" : "Chủ nhà ghi nhận"}</div>
                  </td>
                  <td className="px-4 py-3"><Badge className={PAYMENT_STATUS_STYLE[p.status]}>{PAYMENT_STATUS_LABELS[p.status]}</Badge></td>
                </tr>
              ))}
            </tbody>
          </table>
          <Pagination state={paymentPage} unit="giao dịch" className="px-4" />
        </div>
      )}
    </div>
  );
}

// ------------------------------------------------------------------ due detail: record / report, confirm / reject, withdraw

function DueDrawer({
  authFetch,
  dueId,
  isOwner,
  reloadKey,
  onClose,
  onChanged,
  onError,
}: {
  authFetch: AuthFetch;
  dueId: string;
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
  const open = due && due.status !== "Cancelled" && due.outstandingAmount > 0;

  return (
    <div className="fixed inset-0 z-50 flex justify-end bg-black/40 backdrop-blur-sm" onClick={onClose} role="dialog" aria-modal="true">
      <div className="h-full w-full max-w-xl overflow-y-auto bg-white p-6 shadow-2xl" onClick={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between gap-4">
          <h3 className="text-lg font-bold text-[#102A43]">{due ? `Kỳ ${formatPeriod(due.periodMonth)} · Phòng ${due.roomCode}` : "Chi tiết khoản phải trả"}</h3>
          <button type="button" onClick={onClose} aria-label="Đóng" className="text-xl leading-none text-[#8C9BA8] hover:text-[#102A43]">×</button>
        </div>

        {loadError ? (
          <p className="mt-6 rounded-2xl bg-red-50 p-4 text-sm text-red-700">{loadError}</p>
        ) : !due ? (
          <p className="mt-6 text-sm text-[#60758A]">Đang tải...</p>
        ) : (
          <div className="mt-4 space-y-5">
            <div className="flex flex-wrap items-center gap-2 text-xs text-[#60758A]">
              <Badge className={DUE_STATUS_STYLE[due.status]}>{DUE_STATUS_LABELS[due.status]}</Badge>
              <span>{due.miniHouseName}</span>·<span>HĐ {due.contractNo}</span>·<span>{due.residentName}</span>·<span>Hạn {formatDate(due.dueDate)}</span>
            </div>

            {due.daysOverdue > 0 && (
              <div className="rounded-2xl border border-red-200 bg-red-50 px-4 py-3 text-xs text-red-800">
                <b>Quá hạn {due.daysOverdue} ngày</b> (hạn {formatDate(due.dueDate)}), còn nợ {formatMoney(due.outstandingAmount)}.{" "}
                {isOwner ? "Bạn có thể nhắc cư dân hoặc ghi nhận khi đã nhận tiền." : "Vui lòng thanh toán sớm hoặc liên hệ chủ nhà."}
              </div>
            )}

            {isOwner && open && (
              <div className="flex flex-wrap items-center justify-between gap-3 rounded-2xl border border-[#E1E9E6] px-4 py-3 text-xs text-[#60758A]">
                <span>
                  {due.lastRemindedAt ? `Đã nhắc lần gần nhất lúc ${formatDateTime(due.lastRemindedAt)}.` : "Chưa gửi nhắc thanh toán cho khoản này."}
                </span>
                <button
                  type="button"
                  disabled={busy || remindedRecently(due)}
                  title={remindedRecently(due) ? `Mỗi khoản chỉ nhắc 1 lần trong ${PAYMENT_RULES.remindCooldownHours} giờ.` : undefined}
                  onClick={() => void act(() => paymentApi.remindDue(authFetch, due.id), `Đã gửi nhắc thanh toán cho ${due.residentName}.`)}
                  className="rounded-lg border border-[#18B878] px-3 py-1.5 font-bold text-[#18B878] hover:bg-[#E8F7F0] disabled:cursor-not-allowed disabled:border-[#D5E5DD] disabled:text-[#8C9BA8] disabled:hover:bg-transparent"
                >
                  {remindedRecently(due) ? "Đã nhắc hôm nay" : "Nhắc thanh toán"}
                </button>
              </div>
            )}

            <div className="rounded-2xl border border-[#E1E9E6] bg-[#F8FAF9] p-4 text-sm">
              <Line label="Tiền thuê" value={formatMoney(due.rentAmount)} />
              <Line label="Điện nước" value={formatMoney(due.utilityAmount)} />
              {due.otherAmount > 0 && <Line label="Khác" value={formatMoney(due.otherAmount)} />}
              <div className="my-2 border-t border-[#E1E9E6]" />
              <Line label="Tổng" value={formatMoney(due.totalAmount)} bold />
              <Line label="Đã thanh toán (đã xác nhận)" value={formatMoney(due.paidAmount)} />
              {due.pendingAmount > 0 && <Line label="Đang chờ xác nhận" value={formatMoney(due.pendingAmount)} />}
              <Line label="Còn nợ" value={formatMoney(due.outstandingAmount)} bold />
            </div>

            <div>
              <h4 className="mb-2 text-sm font-bold text-[#102A43]">Các lần thanh toán</h4>
              {detail!.payments.length === 0 ? (
                <p className="text-xs italic text-[#8C9BA8]">Chưa có thanh toán nào.</p>
              ) : (
                <ul className="space-y-2">
                  {detail!.payments.map((p) => (
                    <li key={p.id} className="rounded-xl border border-[#E1E9E6] p-3 text-xs">
                      <div className="flex items-center justify-between gap-2">
                        <span className="font-bold text-[#102A43]">{formatMoney(p.amount)}</span>
                        <Badge className={PAYMENT_STATUS_STYLE[p.status]}>{PAYMENT_STATUS_LABELS[p.status]}</Badge>
                      </div>
                      <div className="mt-1 text-[#60758A]">
                        {METHOD_LABELS[p.method] ?? p.method}
                        {p.referenceCode && <> · <span className="font-mono">{p.referenceCode}</span></>} · {formatDateTime(p.paidAt)}
                        {" · "}
                        {p.reportedByResident ? "Cư dân báo" : "Chủ nhà ghi nhận"}
                      </div>
                      {p.rejectReason && <div className="mt-1 text-red-700">Lý do từ chối: {p.rejectReason}</div>}
                      <div className="mt-2 flex flex-wrap gap-2">
                        {p.receiptNo && (
                          <button type="button" onClick={() => setReceipt(p)} className="rounded-lg border border-[#D5E5DD] px-3 py-1.5 font-bold text-[#18B878] hover:bg-[#F4F8F6]">
                            Phiếu thu
                          </button>
                        )}
                        {p.hasEvidence && (
                          <button type="button" onClick={() => void openEvidence(p)} className="rounded-lg border border-[#D5E5DD] px-3 py-1.5 font-bold text-[#102A43] hover:bg-[#F4F8F6]">
                            Xem biên lai
                          </button>
                        )}
                        {isOwner && p.status === "Pending" && (
                          <>
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() => void act(() => paymentApi.confirmPayment(authFetch, p.id), "Đã xác nhận thanh toán.")}
                              className="rounded-lg bg-[#18B878] px-3 py-1.5 font-bold text-white hover:bg-[#15a26a] disabled:opacity-60"
                            >
                              Xác nhận đã nhận tiền
                            </button>
                            <button
                              type="button"
                              disabled={busy}
                              onClick={() => setRejecting(p)}
                              className="rounded-lg border border-red-200 px-3 py-1.5 font-bold text-red-700 hover:bg-red-50 disabled:opacity-60"
                            >
                              Từ chối
                            </button>
                          </>
                        )}
                        {!isOwner && p.status === "Pending" && p.reportedByResident && (
                          <button
                            type="button"
                            disabled={busy}
                            onClick={() => {
                              if (window.confirm(`Hủy báo thanh toán ${formatMoney(p.amount)}?`)) {
                                void act(() => paymentApi.cancelReport(authFetch, p.id), "Đã hủy báo thanh toán.");
                              }
                            }}
                            className="rounded-lg border border-[#D5E5DD] px-3 py-1.5 font-bold text-[#60758A] hover:bg-[#F4F8F6] disabled:opacity-60"
                          >
                            Hủy báo thanh toán
                          </button>
                        )}
                      </div>
                    </li>
                  ))}
                </ul>
              )}
            </div>

            {open && isOwner && (
              <RecordPaymentForm
                key={`${due.id}-${due.paidAmount}`}
                outstanding={due.outstandingAmount}
                busy={busy}
                onSubmit={(input) => act(() => paymentApi.recordPayment(authFetch, due.id, input), "Đã ghi nhận thanh toán.")}
              />
            )}
            {open && !isOwner && due.payableAmount > 0 && (
              <ReportPaymentForm
                key={`${due.id}-${due.paidAmount}-${due.pendingAmount}`}
                due={due}
                account={detail!.receivingAccount}
                busy={busy}
                onSubmit={(input) => act(() => paymentApi.reportPayment(authFetch, due, input), "Đã gửi báo thanh toán cho chủ nhà.")}
              />
            )}
            {open && !isOwner && due.payableAmount === 0 && (
              <p className="rounded-2xl border border-amber-200 bg-amber-50 p-4 text-xs font-semibold text-amber-800">
                Toàn bộ số còn nợ đã được báo thanh toán và đang chờ chủ nhà xác nhận.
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
            if (await act(() => paymentApi.rejectPayment(authFetch, rejecting.id, reason), "Đã từ chối thanh toán.")) setRejecting(null);
          }}
        />
      )}

      {receipt && due && <ReceiptDialog payment={receipt} due={due} onClose={() => setReceipt(null)} />}
    </div>
  );
}

/** Printable receipt (phiếu thu) of a confirmed payment. */
function ReceiptDialog({ payment, due, onClose }: { payment: PaymentRecord; due: Due; onClose: () => void }) {
  const rows: [string, string][] = [
    ["Số phiếu", payment.receiptNo ?? ""],
    ["Ngày thu", formatDateTime(payment.confirmedAt)],
    ["Người nộp", `${due.residentName} – phòng ${due.roomCode}`],
    ["Nhà trọ", due.miniHouseName],
    ["Hợp đồng", due.contractNo],
    ["Nội dung", `Thanh toán tiền phòng và điện nước kỳ ${formatPeriod(due.periodMonth)}`],
    ["Hình thức", `${METHOD_LABELS[payment.method]}${payment.referenceCode ? ` (mã ${payment.referenceCode})` : ""}`],
    ["Số tiền", formatMoney(payment.amount)],
    ["Bằng chữ", amountInWords(payment.amount)],
    ["Người thu", payment.confirmedByName ?? "Chủ nhà"],
  ];

  // Prints only the receipt: a small window with its own markup, so the portal layout is not printed.
  const print = () => {
    const win = window.open("", "_blank", "width=720,height=900");
    if (!win) return;
    const escape = (s: string) => s.replace(/[&<>"]/g, (c) => ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;" })[c] ?? c);
    win.document.write(`<!doctype html><html lang="vi"><head><meta charset="utf-8"><title>${escape(payment.receiptNo ?? "Phiếu thu")}</title>
      <style>body{font-family:Arial,sans-serif;color:#102A43;padding:32px}h1{text-align:center;font-size:22px;margin:0 0 4px}
      p.sub{text-align:center;color:#60758A;margin:0 0 24px;font-size:12px}table{width:100%;border-collapse:collapse;font-size:14px}
      td{padding:8px 4px;border-bottom:1px solid #E1E9E6;vertical-align:top}td:first-child{width:130px;color:#60758A}
      .sign{display:flex;justify-content:space-between;margin-top:48px;text-align:center;font-size:13px}.sign div{width:45%}</style></head>
      <body><h1>PHIẾU THU</h1><p class="sub">SmartLiving – ${escape(due.miniHouseName)}</p><table>
      ${rows.map(([k, v]) => `<tr><td>${escape(k)}</td><td><b>${escape(v)}</b></td></tr>`).join("")}</table>
      <div class="sign"><div>Người nộp tiền<br><br><br>${escape(due.residentName)}</div><div>Người thu tiền<br><br><br>${escape(payment.confirmedByName ?? "")}</div></div>
      </body></html>`);
    win.document.close();
    win.focus();
    win.print();
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-black/40 p-4" onClick={onClose} role="dialog" aria-modal="true">
      <div className="max-h-[90vh] w-full max-w-md overflow-y-auto rounded-3xl bg-white p-6 shadow-2xl" onClick={(e) => e.stopPropagation()}>
        <div className="text-center">
          <h3 className="text-lg font-bold tracking-wide text-[#102A43]">PHIẾU THU</h3>
          <p className="text-[11px] text-[#60758A]">SmartLiving – {due.miniHouseName}</p>
        </div>
        <dl className="mt-4 divide-y divide-[#F0F4F2] text-xs">
          {rows.map(([k, v]) => (
            <div key={k} className="flex gap-3 py-2">
              <dt className="w-24 shrink-0 text-[#60758A]">{k}</dt>
              <dd className={`font-semibold text-[#102A43] ${k === "Số tiền" ? "text-sm" : ""}`}>{v}</dd>
            </div>
          ))}
        </dl>
        <div className="mt-5 flex justify-end gap-3">
          <button type="button" onClick={onClose} className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]">Đóng</button>
          <button type="button" onClick={print} className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a]">In phiếu thu</button>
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
    <form onSubmit={submit} noValidate className="space-y-3 rounded-2xl border border-[#D5E5DD] p-4">
      <h4 className="text-sm font-bold text-[#102A43]">Ghi nhận tiền đã nhận</h4>
      <p className="text-[11px] text-[#8C9BA8]">Dùng khi cư dân trả trực tiếp cho bạn. Khoản bạn ghi nhận được xác nhận ngay và cư dân sẽ nhận thông báo.</p>
      <div className="grid grid-cols-2 gap-3">
        <Field label={`Số tiền (còn nợ ${formatMoney(outstanding)}) *`} error={errors.amount}>
          <input inputMode="numeric" value={form.amount} onChange={(e) => edit("amount", e.target.value)} className={inputClass} />
        </Field>
        <Field label="Hình thức *">
          <select value={form.method} onChange={(e) => edit("method", e.target.value as PaymentMethod)} className={inputClass}>
            {(Object.keys(METHOD_LABELS) as PaymentMethod[]).map((m) => (
              <option key={m} value={m}>{METHOD_LABELS[m]}</option>
            ))}
          </select>
        </Field>
        {form.method === "BankTransfer" && (
          <Field label="Mã giao dịch chuyển khoản *" error={errors.referenceCode}>
            <input value={form.referenceCode} maxLength={100} placeholder="VCB-20261020-0001" onChange={(e) => edit("referenceCode", e.target.value)} className={inputClass} />
          </Field>
        )}
        <Field label={form.method === "Cash" ? "Thời điểm nhận tiền" : "Thời điểm thanh toán"} error={errors.paidAt}>
          <input type="datetime-local" value={form.paidAt} onChange={(e) => edit("paidAt", e.target.value)} className={inputClass} />
        </Field>
      </div>
      <p className="text-[11px] text-[#8C9BA8]">
        {form.method === "Cash" ? "Tiền mặt không có mã giao dịch. " : ""}Để trống thời điểm thì lấy thời điểm hiện tại.
      </p>
      <div className="flex justify-end">
        <button type="submit" disabled={busy} className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a] disabled:opacity-60">
          {busy ? "Đang lưu..." : "Ghi nhận"}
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
  const empty: ReportPaymentInput = { option: "full", amount: "", method: "BankTransfer", referenceCode: "", paidAt: "", evidence: null };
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
    <button type="button" onClick={() => void copy(what, text)} className="rounded-lg border border-[#D5E5DD] bg-white px-3 py-1.5 text-[11px] font-bold text-[#18B878]">
      {copied === what ? "Đã sao chép" : "Sao chép"}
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
    <form onSubmit={submit} noValidate className="space-y-4 rounded-2xl border border-[#D5E5DD] p-4">
      <div>
        <h4 className="text-sm font-bold text-[#102A43]">Thanh toán khoản này</h4>
        <p className="text-[11px] text-[#8C9BA8]">Còn phải trả {formatMoney(due.payableAmount)}. Chủ nhà sẽ kiểm tra và xác nhận khoản bạn báo.</p>
      </div>

      <div>
        <div className="mb-1 text-xs font-bold text-[#102A43]">Hình thức thanh toán *</div>
        <div className="grid grid-cols-2 gap-2">
          {(["BankTransfer", "Cash"] as const).map((m) => (
            <Choice key={m} checked={form.method === m} onSelect={() => edit("method", m)} title={METHOD_LABELS[m]}
              hint={m === "BankTransfer" ? "Chuyển vào tài khoản của chủ nhà" : "Đưa tiền mặt trực tiếp cho chủ nhà"} />
          ))}
        </div>
      </div>

      <div>
        <div className="mb-1 text-xs font-bold text-[#102A43]">Số tiền *</div>
        <div className="grid grid-cols-2 gap-2">
          <Choice checked={form.option === "full"} onSelect={() => edit("option", "full")} title="Trả toàn bộ" hint={formatMoney(due.payableAmount)} />
          <Choice checked={form.option === "partial"} onSelect={() => edit("option", "partial")} title="Trả một phần" hint="Trả trước một phần, phần còn lại trả sau" />
        </div>
        {form.option === "partial" && (
          <div className="mt-2">
            <Field label="Số tiền trả lần này (VND) *" error={errors.amount}>
              <input inputMode="numeric" value={form.amount} placeholder="Ví dụ: 2000000" onChange={(e) => edit("amount", e.target.value)} className={inputClass} />
            </Field>
          </div>
        )}
        {form.option === "full" && errors.amount && <p className="mt-1 text-[11px] font-semibold text-red-600">{errors.amount}</p>}
      </div>

      {transfer ? (
        <div className="space-y-3 rounded-xl bg-[#F4F8F6] p-3">
          {account?.configured ? (
            <div className="space-y-1.5 rounded-lg bg-white p-3 text-xs">
              <div className="text-[11px] font-bold uppercase text-[#60758A]">Tài khoản nhận tiền</div>
              <div className="flex justify-between gap-2"><span className="text-[#60758A]">Ngân hàng</span><b className="text-[#102A43]">{account.bankName}</b></div>
              <div className="flex items-center justify-between gap-2">
                <span className="text-[#60758A]">Số tài khoản</span>
                <span className="flex items-center gap-2"><b className="font-mono text-sm text-[#102A43]">{account.accountNumber}</b><CopyButton what="number" text={account.accountNumber ?? ""} /></span>
              </div>
              <div className="flex justify-between gap-2"><span className="text-[#60758A]">Chủ tài khoản</span><b className="text-[#102A43]">{account.accountHolder}</b></div>
              {account.note && <p className="pt-1 text-[11px] text-[#60758A]">{account.note}</p>}
            </div>
          ) : (
            <p className="rounded-lg bg-white p-3 text-[11px] text-amber-800">
              Chủ nhà chưa cập nhật tài khoản nhận tiền. Vui lòng hỏi chủ nhà số tài khoản trước khi chuyển khoản.
            </p>
          )}
          <div>
            <div className="text-[11px] font-bold uppercase text-[#60758A]">Nội dung chuyển khoản</div>
            <div className="mt-1 flex items-center gap-2">
              <code className="rounded-lg bg-white px-3 py-1.5 text-sm font-bold text-[#102A43]">{due.transferNote}</code>
              <CopyButton what="note" text={due.transferNote} />
            </div>
            <p className="mt-1 text-[11px] text-[#8C9BA8]">Ghi đúng nội dung này khi chuyển khoản để chủ nhà đối chiếu nhanh.</p>
          </div>
          <Field label="Mã giao dịch ngân hàng *" error={errors.referenceCode}>
            <input value={form.referenceCode} maxLength={100} placeholder="Mã trên biên lai, ví dụ FT26293ABC12" onChange={(e) => edit("referenceCode", e.target.value)} className={inputClass} />
          </Field>
        </div>
      ) : (
        <p className="rounded-xl bg-[#F4F8F6] p-3 text-[11px] text-[#60758A]">
          Đưa tiền mặt trực tiếp cho chủ nhà rồi gửi báo này. Khoản sẽ được tính khi chủ nhà xác nhận đã nhận tiền.
        </p>
      )}

      <div className="grid grid-cols-2 gap-3">
        <Field label="Thời điểm thanh toán" error={errors.paidAt}>
          <input type="datetime-local" value={form.paidAt} onChange={(e) => edit("paidAt", e.target.value)} className={inputClass} />
        </Field>
        <Field label={`Ảnh biên lai${transfer ? " (khuyến khích)" : ""}`} error={errors.evidence}>
          <input
            key={fileKey}
            type="file"
            accept="image/jpeg,image/png,application/pdf"
            onChange={(e) => edit("evidence", e.target.files?.[0] ?? null)}
            className="w-full text-[11px] text-[#60758A] file:mr-2 file:rounded-lg file:border-0 file:bg-[#E8F7F0] file:px-3 file:py-1.5 file:text-[11px] file:font-bold file:text-[#18B878]"
          />
        </Field>
      </div>
      <p className="text-[11px] text-[#8C9BA8]">Để trống thời điểm thì lấy thời điểm hiện tại. Biên lai: JPG, PNG hoặc PDF, tối đa 5 MB.</p>

      <div className="flex justify-end">
        <button type="submit" disabled={busy} className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a] disabled:opacity-60">
          {busy ? "Đang gửi..." : "Gửi báo thanh toán"}
        </button>
      </div>
    </form>
  );
}

function RejectDialog({ payment, busy, onCancel, onSubmit }: { payment: PaymentRecord; busy: boolean; onCancel: () => void; onSubmit: (reason: string) => void }) {
  const [reason, setReason] = useState("");
  const [error, setError] = useState<string | null>(null);
  return (
    <div className="fixed inset-0 z-[55] flex items-center justify-center bg-black/30 p-4" onClick={(e) => e.stopPropagation()}>
      <div className="w-full max-w-md rounded-3xl bg-white p-6 shadow-2xl">
        <h3 className="text-lg font-bold text-[#102A43]">Từ chối thanh toán {formatMoney(payment.amount)}</h3>
        <p className="mt-1 text-xs text-[#60758A]">Khoản phải trả không thay đổi. Cư dân sẽ nhận thông báo kèm lý do.</p>
        <textarea
          rows={3}
          maxLength={300}
          value={reason}
          onChange={(e) => {
            setReason(e.target.value);
            setError(null);
          }}
          placeholder="Ví dụ: Không thấy giao dịch trong sao kê ngân hàng"
          className={`mt-3 ${inputClass}`}
        />
        {error && <p className="mt-1 text-[11px] font-semibold text-red-600">{error}</p>}
        <div className="mt-4 flex justify-end gap-3">
          <button type="button" onClick={onCancel} className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]">Hủy</button>
          <button
            type="button"
            disabled={busy}
            onClick={() => {
              const invalid = validateRejectReason(reason);
              setError(invalid);
              if (!invalid) onSubmit(reason);
            }}
            className="rounded-xl bg-red-600 px-5 py-2 text-xs font-bold text-white hover:bg-red-700 disabled:opacity-60"
          >
            Từ chối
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
  if (accounts === null) return <p className="p-8 text-center text-sm text-[#60758A]">Đang tải...</p>;
  if (accounts.length === 0) {
    return <p className="rounded-3xl border border-[#E1E9E6] bg-white p-12 text-center text-sm font-semibold text-[#102A43]">{MSG01} Bạn chưa có nhà trọ nào đang hoạt động.</p>;
  }
  return (
    <div className="space-y-4">
      <p className="text-xs text-[#60758A]">
        Cư dân sẽ thấy tài khoản này khi chọn chuyển khoản, và trong các thông báo nhắc thanh toán. Hệ thống không trừ tiền tự động; bạn vẫn xác nhận từng khoản đã nhận.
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
                onSaved(`Đã lưu tài khoản nhận tiền của ${a.miniHouseName}.`);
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
    <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4">
      <div className="flex items-center justify-between gap-2">
        <h4 className="text-sm font-bold text-[#102A43]">{account.miniHouseName}</h4>
        <Badge className={account.configured ? "bg-emerald-100 text-emerald-700" : "bg-amber-100 text-amber-700"}>
          {account.configured ? "Đã cài đặt" : "Chưa có tài khoản"}
        </Badge>
      </div>

      {!editing ? (
        <div className="mt-3 space-y-1 text-xs">
          <Line label="Ngân hàng" value={account.bankName ?? ""} />
          <Line label="Số tài khoản" value={account.accountNumber ?? ""} bold />
          <Line label="Chủ tài khoản" value={account.accountHolder ?? ""} />
          {account.note && <p className="pt-1 text-[11px] text-[#60758A]">{account.note}</p>}
          <p className="pt-1 text-[11px] text-[#8C9BA8]">Cập nhật lúc {formatDateTime(account.updatedAt)}</p>
          <div className="flex justify-end pt-2">
            <button type="button" onClick={() => setEditing(true)} className="rounded-lg border border-[#D5E5DD] px-3 py-1.5 font-bold text-[#102A43] hover:bg-[#F4F8F6]">
              Sửa
            </button>
          </div>
        </div>
      ) : (
        <form onSubmit={submit} noValidate className="mt-3 space-y-3">
          <div className="grid grid-cols-2 gap-3">
            <Field label="Ngân hàng *" error={errors.bankName}>
              <input value={form.bankName} maxLength={100} placeholder="Vietcombank" onChange={(e) => edit("bankName", e.target.value)} className={inputClass} />
            </Field>
            <Field label="Số tài khoản *" error={errors.accountNumber}>
              <input inputMode="numeric" value={form.accountNumber} maxLength={30} placeholder="0123456789" onChange={(e) => edit("accountNumber", e.target.value)} className={inputClass} />
            </Field>
          </div>
          <Field label="Chủ tài khoản *" error={errors.accountHolder}>
            <input value={form.accountHolder} maxLength={100} placeholder="NGUYEN VAN A" onChange={(e) => edit("accountHolder", e.target.value)} className={inputClass} />
          </Field>
          {form.accountHolder.trim() && <p className="-mt-2 text-[11px] text-[#8C9BA8]">Sẽ lưu là: {toAccountHolder(form.accountHolder)}</p>}
          <Field label="Ghi chú cho cư dân" error={errors.note}>
            <input value={form.note} maxLength={200} placeholder="Ví dụ: chi nhánh Cần Thơ" onChange={(e) => edit("note", e.target.value)} className={inputClass} />
          </Field>
          <div className="flex justify-end gap-2">
            {account.configured && (
              <button type="button" onClick={() => { setForm(initial); setErrors({}); setEditing(false); }} className="rounded-lg border border-[#D5E5DD] px-3 py-1.5 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]">
                Hủy
              </button>
            )}
            <button type="submit" disabled={busy} className="rounded-lg bg-[#18B878] px-4 py-1.5 text-xs font-bold text-white hover:bg-[#15a26a] disabled:opacity-60">
              {busy ? "Đang lưu..." : "Lưu"}
            </button>
          </div>
        </form>
      )}
    </div>
  );
}

// ------------------------------------------------------------------ owner: dues of a new period

function GenerateDuesDialog({ authFetch, onClose, onDone }: { authFetch: AuthFetch; onClose: () => void; onDone: (result: GenerateDuesResult) => void }) {
  const [period, setPeriod] = useState(currentPeriod());
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [result, setResult] = useState<GenerateDuesResult | null>(null);

  const run = async () => {
    if (!/^\d{4}-\d{2}$/.test(period)) {
      setError("Vui lòng chọn kỳ thu.");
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
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-black/40 p-4" onClick={onClose} role="dialog" aria-modal="true">
      <div className="max-h-[90vh] w-full max-w-lg overflow-y-auto rounded-3xl bg-white p-6 shadow-2xl" onClick={(e) => e.stopPropagation()}>
        <h3 className="text-lg font-bold text-[#102A43]">Tạo khoản thu kỳ mới</h3>
        <p className="mt-1 text-xs text-[#60758A]">
          Mỗi hợp đồng đang hiệu lực sẽ có một khoản thu gồm tiền thuê và hóa đơn điện nước đã phát hành của kỳ. Hạn thanh toán là ngày
          thanh toán trong hợp đồng của tháng kế tiếp. Hợp đồng đã có khoản thu của kỳ sẽ được bỏ qua. Cư dân sẽ nhận thông báo.
        </p>

        {!result ? (
          <>
            <label className="mt-4 block text-xs font-bold text-[#102A43]">
              Kỳ thu *
              <input type="month" value={period} onChange={(e) => setPeriod(e.target.value)} className={`mt-1 ${inputClass}`} />
            </label>
            {error && <p className="mt-2 text-[11px] font-semibold text-red-600">{error}</p>}
            <div className="mt-5 flex justify-end gap-3">
              <button type="button" onClick={onClose} className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]">Hủy</button>
              <button type="button" disabled={busy} onClick={() => void run()} className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a] disabled:opacity-60">
                {busy ? "Đang tạo..." : "Tạo khoản thu"}
              </button>
            </div>
          </>
        ) : (
          <div className="mt-4 space-y-3 text-xs">
            <p className="font-bold text-[#102A43]">Đã tạo {result.createdCount} khoản thu cho kỳ {formatPeriod(result.periodMonth)}.</p>
            {result.created.length > 0 && (
              <ul className="divide-y divide-[#F0F4F2] rounded-xl border border-[#E1E9E6]">
                {result.created.map((d) => (
                  <li key={d.id} className="flex justify-between px-3 py-2">
                    <span>{d.roomCode} · {d.miniHouseName} · {d.residentName}</span>
                    <span className="font-bold">{formatMoney(d.totalAmount)}</span>
                  </li>
                ))}
              </ul>
            )}
            {result.skipped.length > 0 && (
              <div>
                <div className="mb-1 font-bold text-[#60758A]">Bỏ qua {result.skipped.length} hợp đồng</div>
                <ul className="space-y-1 text-[#60758A]">
                  {result.skipped.map((s) => (
                    <li key={s.contractNo}>{s.roomCode} · {s.miniHouseName} (HĐ {s.contractNo}): {s.reason}</li>
                  ))}
                </ul>
              </div>
            )}
            <div className="flex justify-end">
              <button type="button" onClick={onClose} className="rounded-xl bg-[#18B878] px-5 py-2 font-bold text-white hover:bg-[#15a26a]">Xong</button>
            </div>
          </div>
        )}
      </div>
    </div>
  );
}

// ------------------------------------------------------------------ small UI pieces

function Kpi({ label, value, tone }: { label: string; value: string; tone?: "green" | "amber" | "red" }) {
  const color = tone === "green" ? "text-emerald-700" : tone === "amber" ? "text-amber-700" : tone === "red" ? "text-red-700" : "text-[#102A43]";
  return (
    <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4">
      <div className="text-[11px] font-bold uppercase text-[#60758A]">{label}</div>
      <div className={`mt-1 text-lg font-bold ${color}`}>{value}</div>
    </div>
  );
}

function Choice({ checked, onSelect, title, hint }: { checked: boolean; onSelect: () => void; title: string; hint: string }) {
  return (
    <button
      type="button"
      role="radio"
      aria-checked={checked}
      onClick={onSelect}
      className={`rounded-xl border p-3 text-left transition-all ${checked ? "border-[#18B878] bg-[#E8F7F0] ring-1 ring-[#18B878]" : "border-[#D5E5DD] hover:bg-[#F4F8F6]"}`}
    >
      <div className="text-xs font-bold text-[#102A43]">{title}</div>
      <div className="mt-0.5 text-[11px] text-[#60758A]">{hint}</div>
    </button>
  );
}

function Badge({ className, children }: { className: string; children: React.ReactNode }) {
  return <span className={`inline-block rounded-lg px-2 py-1 text-[10px] font-bold ${className}`}>{children}</span>;
}

function Line({ label, value, bold }: { label: string; value: string; bold?: boolean }) {
  return (
    <div className={`flex justify-between py-0.5 ${bold ? "font-bold text-[#102A43]" : "text-[#60758A]"}`}>
      <span>{label}</span>
      <span>{value}</span>
    </div>
  );
}

function Field({ label, error, children }: { label: string; error?: string; children: React.ReactNode }) {
  return (
    <label className="block text-xs font-bold text-[#102A43]">
      {label}
      <div className="mt-1">{children}</div>
      {error && <span className="mt-1 block text-[11px] font-semibold text-red-600">{error}</span>}
    </label>
  );
}

function ErrorBox({ text, onRetry }: { text: string; onRetry: () => void }) {
  return (
    <div className="rounded-3xl border border-[#E1E9E6] bg-white p-8 text-center">
      <p className="text-sm text-[#60758A]">{text}</p>
      <button type="button" onClick={onRetry} className="mt-4 rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white">Thử lại</button>
    </div>
  );
}
