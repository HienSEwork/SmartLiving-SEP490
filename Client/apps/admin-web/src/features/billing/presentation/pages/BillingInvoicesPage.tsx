import { DetailList, WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { useCallback, useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import { AlertCircle, CheckCircle2, FilePlus2, Info, ReceiptText, Search, Tag } from "lucide-react";
import { ConfirmDialog } from "../components/ConfirmDialog";
import { useAuth } from "../../../auth";
import {
  BILL_STATUS_LABELS,
  BILL_STATUS_STYLE,
  CHARGE_STATUS_LABELS,
  CHARGE_STATUS_STYLE,
  MSG01,
  RATE_RULES,
  billingPeriod,
  currentPeriod,
  formatDate,
  formatMoney,
  formatNumber,
  formatPeriod,
  shiftPeriod,
  type BillLine,
  type RoomCharge,
  type UtilityBill,
} from "../../domain/entities/utilityBill";
import { utilityBillApi, type AuthFetch } from "../../data/datasources/utilityBillApi";
import { Dialog, RatePanel, errorText, field } from "../components/RatePanel";
import { t } from "../../../../shared/i18n/language";

type Tab = "generate" | "bills" | "rates";
type Toast = { kind: "success" | "error"; text: string };

/**
 * FE-09 Utility Billing Management (owner): calculate the charges of a period (UC-41 / UC-42), generate the bills
 * (UC-43), review bills and history (UC-44) and configure the rates (UC-39 / UC-40). The monthly due (Thanh toán)
 * then charges each issued bill together with the rent.
 */
export function BillingInvoicesPage() {
  const { authFetch } = useAuth();
  const [tab, setTab] = useState<Tab>("bills");
  const [toast, setToast] = useState<Toast | null>(null);
  const [reloadKey, setReloadKey] = useState(0);
  const [opened, setOpened] = useState<UtilityBill | null>(null);

  const showToast = useCallback((next: Toast) => {
    setToast(next);
    window.setTimeout(() => setToast(null), 4000);
  }, []);
  const onError = useCallback((text: string) => showToast({ kind: "error", text }), [showToast]);

  const open = async (id: string) => {
    try {
      setOpened(await utilityBillApi.get(authFetch, id));
    } catch (e) {
      onError(errorText(e));
    }
  };

  return (
    <div className="space-y-6">
      {toast && (
        <div role="status" className="fixed bottom-6 right-6 z-[70] flex max-w-md items-center gap-2.5 rounded-xl bg-slate-900 px-4 py-3 text-sm font-medium text-white shadow-xl">
          {toast.kind === "success" ? <CheckCircle2 className="h-4 w-4 shrink-0 text-emerald-400" aria-hidden="true" /> : <AlertCircle className="h-4 w-4 shrink-0 text-rose-400" aria-hidden="true" />}
          {toast.text}
        </div>
      )}

      <WorkspaceHeading title={t("Hóa đơn điện nước")} description={t("Đối chiếu hóa đơn theo phòng, kỳ thu và trạng thái thanh toán.")}
        actions={<button type="button" className="rounded-xl bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700" onClick={() => setTab("generate")}>{t("Lập hóa đơn")}</button>} />

      <div role="tablist" aria-label={t("Hóa đơn điện nước")} className="flex gap-1 overflow-x-auto rounded-2xl border border-slate-200 bg-white p-1.5">
        {([["bills", t("Danh sách hóa đơn"), ReceiptText], ["generate", t("Tạo hóa đơn"), FilePlus2], ["rates", t("Đơn giá điện nước"), Tag]] as const).map(([id, label, Icon]) => (
          <button key={id} type="button" role="tab" aria-selected={tab === id} onClick={() => setTab(id)}
            className={`flex shrink-0 items-center gap-2 rounded-xl px-4 py-2 text-sm font-semibold transition ${tab === id ? "bg-blue-600 text-white" : "text-slate-600 hover:bg-slate-50"}`}>
            <Icon className="h-4 w-4" aria-hidden="true" /> {label}
          </button>
        ))}
      </div>

      {tab === "generate" && (
        <GenerateTab authFetch={authFetch} reloadKey={reloadKey} onOpen={(id) => void open(id)} onError={onError}
          onCreated={(text) => { setReloadKey((k) => k + 1); showToast({ kind: "success", text }); }} />
      )}
      {tab === "bills" && <BillsTab authFetch={authFetch} reloadKey={reloadKey} onOpen={setOpened} onError={onError} />}
      {tab === "rates" && <RatePanel authFetch={authFetch} onSaved={(text) => { setReloadKey((k) => k + 1); showToast({ kind: "success", text }); }} onError={onError} />}

      {opened && (
        <BillDialog bill={opened} onClose={() => setOpened(null)}
          onVoid={async (reason) => {
            try {
              const bill = await utilityBillApi.voidBill(authFetch, opened.id, reason);
              setOpened(null);
              setReloadKey((k) => k + 1);
              showToast({ kind: "success", text: t("Đã hủy hóa đơn {0}. Chỉ số đã mở khóa để sửa và lập lại hóa đơn.", bill.invoiceNo) });
            } catch (e) {
              onError(errorText(e));
            }
          }} />
      )}
    </div>
  );
}

// ------------------------------------------------------------------ UC-41 / UC-42 / UC-43

function GenerateTab({ authFetch, reloadKey, onOpen, onCreated, onError }: {
  authFetch: AuthFetch;
  reloadKey: number;
  onOpen: (invoiceId: string) => void;
  onCreated: (text: string) => void;
  onError: (text: string) => void;
}) {
  const [period, setPeriod] = useState(billingPeriod());
  const [house, setHouse] = useState("");
  const [rows, setRows] = useState<RoomCharge[] | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [busy, setBusy] = useState<string | null>(null);
  const [skipped, setSkipped] = useState<{ roomCode: string; reason: string }[]>([]);
  const [asking, setAsking] = useState<RoomCharge | "all" | null>(null);

  const load = useCallback(async () => {
    setLoadError(null);
    setRows(null);
    try {
      setRows(await utilityBillApi.charges(authFetch, period));
    } catch (e) {
      setLoadError(errorText(e));
    }
  }, [authFetch, period]);

  useEffect(() => {
    void load();
  }, [load, reloadKey]);

  const houses = useMemo(() => [...new Map((rows ?? []).map((r) => [r.miniHouseId, r.miniHouseName])).entries()], [rows]);
  // Empty rooms without any reading are not part of the period's billing.
  const visible = (rows ?? []).filter((r) => (!house || r.miniHouseId === house) && !(r.status === "NoReadings" && !r.residentName));
  const ready = visible.filter((r) => r.status === "Ready");
  const stats = {
    ready: ready.length,
    billed: visible.filter((r) => r.status === "Billed").length,
    blocked: visible.filter((r) => r.status !== "Ready" && r.status !== "Billed").length,
    total: ready.reduce((sum, r) => sum + r.totalAmount, 0),
  };
  const months = Array.from({ length: RATE_RULES.monthsBack + 1 }, (_, i) => shiftPeriod(currentPeriod(), -i));

  const generateOne = async (row: RoomCharge) => {
    setBusy(row.roomId);
    try {
      const bill = await utilityBillApi.generate(authFetch, row.roomId, period);
      onCreated(t("Đã tạo hóa đơn {0} cho phòng {1}: {2}.", bill.invoiceNo, row.roomCode, formatMoney(bill.totalAmount)));
    } catch (e) {
      onError(errorText(e));
      void load();
    } finally {
      setBusy(null);
      setAsking(null);
    }
  };

  const generateAll = async () => {
    setBusy("all");
    try {
      const result = await utilityBillApi.generateAll(authFetch, period, house || undefined);
      setSkipped(result.skipped.filter((s) => s.status !== "Billed"));
      onCreated(t("Đã tạo {0} hóa đơn điện nước kỳ {1}.", result.created.length, formatPeriod(period)));
    } catch (e) {
      onError(errorText(e));
    } finally {
      setBusy(null);
      setAsking(null);
    }
  };

  return (
    <div className="space-y-4">
      <div className="flex items-start gap-3 rounded-2xl border border-blue-100 bg-blue-50 px-4 py-3 text-sm text-blue-900">
        <Info className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
        <p>
          {t("Tiền điện nước = (chỉ số mới − chỉ số cũ) × đơn giá của kỳ. Cần đủ chỉ số điện và nước của kỳ (trang")} <Link to="/utility" className="font-semibold underline">{t("Chỉ số điện nước")}</Link>{t(") và đơn giá của nhà. Sau khi tạo hóa đơn, vào")} <Link to="/payments" className="font-semibold underline">{t("Thanh toán")}</Link> → <b>{t("Tạo khoản thu")}</b> {t("để cộng hóa đơn vào cùng khoản thu với tiền phòng.")}
        </p>
      </div>

      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <Stat label={t("Sẵn sàng tạo")} value={t("{0} phòng", stats.ready)} tone={stats.ready ? "blue" : undefined} />
        <Stat label={t("Tổng tiền sẽ tạo")} value={formatMoney(stats.total)} />
        <Stat label={t("Đã có hóa đơn")} value={t("{0} phòng", stats.billed)} tone="green" />
        <Stat label={t("Chưa tạo được")} value={t("{0} phòng", stats.blocked)} tone={stats.blocked ? "amber" : undefined} />
      </div>

      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 lg:flex-row lg:items-end lg:justify-between">
        <div className="flex flex-col gap-3 sm:flex-row">
          <label className="text-sm font-medium text-slate-700">
            {t("Kỳ hóa đơn")}
            <select value={period} onChange={(e) => { setPeriod(e.target.value); setSkipped([]); }} className={`${field} sm:w-44`}>
              {months.map((m) => <option key={m} value={m}>{t("Tháng")} {formatPeriod(m)}</option>)}
            </select>
          </label>
          {houses.length > 1 && (
            <label className="text-sm font-medium text-slate-700">
              {t("Nhà trọ")}
              <select value={house} onChange={(e) => setHouse(e.target.value)} className={`${field} sm:w-60`}>
                <option value="">{t("Tất cả nhà trọ")}</option>
                {houses.map(([id, name]) => <option key={id} value={id}>{name}</option>)}
              </select>
            </label>
          )}
        </div>
        <button type="button" disabled={busy !== null || ready.length === 0} onClick={() => setAsking("all")}
          className="inline-flex items-center justify-center gap-2 rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
          <FilePlus2 className="h-4 w-4" aria-hidden="true" /> {busy === "all" ? t("Đang tạo…") : t("Tạo {0} hóa đơn sẵn sàng", ready.length || "")}
        </button>
      </div>

      {skipped.length > 0 && (
        <div role="alert" className="rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          <div className="mb-1 font-semibold">{t("Chưa tạo được")} {skipped.length} {t("phòng")}</div>
          <ul className="list-disc space-y-0.5 pl-5">{skipped.map((s) => <li key={s.roomCode}>{t("Phòng")} {s.roomCode}: {s.reason}</li>)}</ul>
        </div>
      )}

      {loadError ? (
        <div role="alert" className="flex items-center justify-between rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {loadError}
          <button type="button" onClick={() => void load()} className="font-semibold hover:underline">{t("Thử lại")}</button>
        </div>
      ) : rows === null ? (
        <div className="space-y-2 rounded-2xl border border-slate-200 bg-white p-4">{[1, 2, 3].map((i) => <div key={i} className="h-14 animate-pulse rounded-lg bg-slate-100" />)}</div>
      ) : visible.length === 0 ? (
        <div className="rounded-2xl border border-slate-200 bg-white px-6 py-14 text-center text-sm text-slate-500">{MSG01}</div>
      ) : (
        <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
          <div className="overflow-x-auto">
            <table className="w-full min-w-[860px] text-left text-sm">
              <thead className="bg-slate-50 text-xs font-semibold text-slate-500">
                <tr>
                  <th className="px-4 py-3">{t("Phòng")}</th>
                  <th className="px-4 py-3">{t("Chi tiết tiêu thụ")}</th>
                  <th className="px-4 py-3 text-right">{t("Thành tiền")}</th>
                  <th className="px-4 py-3">{t("Trạng thái")}</th>
                  <th className="px-4 py-3 text-right">{t("Thao tác")}</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {visible.map((r) => (
                  <tr key={r.roomId} className="align-top">
                    <td className="px-4 py-3">
                      <p className="font-semibold text-slate-900">{r.roomCode}</p>
                      <p className="text-xs text-slate-500">{r.miniHouseName}</p>
                      <p className="text-xs text-slate-500">{r.residentName ?? t("Phòng trống")}</p>
                    </td>
                    <td className="px-4 py-3">
                      {r.lines.length > 0 ? <Lines lines={r.lines} /> : <span className="text-xs text-slate-500">{r.reason}</span>}
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-right font-semibold tabular-nums text-slate-900">{r.lines.length ? formatMoney(r.totalAmount) : "—"}</td>
                    <td className="px-4 py-3">
                      <Badge className={CHARGE_STATUS_STYLE[r.status]}>{CHARGE_STATUS_LABELS[r.status]}</Badge>
                      {r.invoiceNo && <p className="mt-1 text-xs text-slate-500">{r.invoiceNo}</p>}
                    </td>
                    <td className="px-4 py-3 text-right">
                      {r.status === "Ready" && (
                        <button type="button" disabled={busy !== null} onClick={() => setAsking(r)}
                          className="rounded-lg bg-blue-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
                          {busy === r.roomId ? t("Đang tạo…") : t("Tạo hóa đơn")}
                        </button>
                      )}
                      {r.status === "Billed" && r.invoiceId && (
                        <button type="button" onClick={() => onOpen(r.invoiceId!)} className="rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50">
                          {t("Xem hóa đơn")}
                        </button>
                      )}
                      {(r.status === "MissingReading" || r.status === "NoReadings") && (
                        <Link to="/utility" className="text-xs font-semibold text-blue-700 hover:underline">{t("Chốt số")}</Link>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}

      {asking && (
        <ConfirmDialog
          title={asking === "all" ? t("Tạo {0} hóa đơn điện nước kỳ {1}?", ready.length, formatPeriod(period)) : t("Tạo hóa đơn cho phòng {0}?", asking.roomCode)}
          confirmLabel={t("Tạo hóa đơn")}
          busy={busy !== null}
          onClose={() => setAsking(null)}
          onConfirm={() => void (asking === "all" ? generateAll() : generateOne(asking))}
        >
          <p>
            {t("Tổng tiền:")} <b className="text-slate-900">{formatMoney(asking === "all" ? stats.total : asking.totalAmount)}</b>
            {asking !== "all" && <> {t("· kỳ")} {formatPeriod(period)}</>}
          </p>
          <p>{t("Chỉ số đã tính tiền sẽ bị khóa. Cư dân nhận thông báo hóa đơn ngay sau khi tạo.")}</p>
        </ConfirmDialog>
      )}
    </div>
  );
}

// ------------------------------------------------------------------ UC-44

function BillsTab({ authFetch, reloadKey, onOpen, onError }: {
  authFetch: AuthFetch;
  reloadKey: number;
  onOpen: (bill: UtilityBill) => void;
  onError: (text: string) => void;
}) {
  const [period, setPeriod] = useState("");
  const [status, setStatus] = useState("");
  const [search, setSearch] = useState("");
  const [bills, setBills] = useState<UtilityBill[] | null>(null);
  const [selectedId, setSelectedId] = useState<string>();

  useEffect(() => {
    let current = true;
    setBills(null);
    utilityBillApi.list(authFetch, { periodMonth: period || undefined, status: status || undefined })
      .then(result => { if (current) setBills(result); })
      .catch((e) => { if (current) { setBills([]); onError(errorText(e)); } });
    return () => { current = false; };
  }, [authFetch, period, status, reloadKey, onError]);

  const months = Array.from({ length: RATE_RULES.monthsBack + 1 }, (_, i) => shiftPeriod(currentPeriod(), -i));
  const visible = (bills ?? []).filter((b) => !search.trim()
    || `${b.invoiceNo} ${b.roomCode} ${b.residentName ?? ""}`.toLowerCase().includes(search.trim().toLowerCase()));
  const page = usePagination(visible, 10);
  const selected = page.items.find(bill => bill.id === selectedId) ?? page.items[0];
  const amountFor = (state: UtilityBill["status"]) => formatMoney(visible.reduce((sum, bill) => sum + (bill.status === state ? bill.totalAmount : 0), 0));

  return (
    <div className="space-y-4">
      <section aria-label={t("Tổng hợp theo bộ lọc")} className="grid gap-3 sm:grid-cols-3">
        <Stat label={t("Tổng tiền hóa đơn còn hiệu lực")} value={bills ? formatMoney(visible.reduce((sum, bill) => bill.status === "Void" ? sum : sum + bill.totalAmount, 0)) : "—"} tone="blue" />
        <Stat label={t("Đã thanh toán")} value={bills ? amountFor("Paid") : "—"} tone="green" />
        <Stat label={t("Chờ thanh toán")} value={bills ? amountFor("Issued") : "—"} tone="amber" />
      </section>
      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 lg:flex-row lg:items-end">
        <label className="text-sm font-medium text-slate-700">
          {t("Kỳ")}
          <select value={period} onChange={(e) => setPeriod(e.target.value)} className={`${field} lg:w-44`}>
            <option value="">{t("Tất cả các kỳ")}</option>
            {months.map((m) => <option key={m} value={m}>{t("Tháng")} {formatPeriod(m)}</option>)}
          </select>
        </label>
        <label className="text-sm font-medium text-slate-700">
          {t("Trạng thái")}
          <select value={status} onChange={(e) => setStatus(e.target.value)} className={`${field} lg:w-44`}>
            <option value="">{t("Tất cả")}</option>
            <option value="Issued">{t("Chờ thanh toán")}</option>
            <option value="Paid">{t("Đã thanh toán")}</option>
            <option value="Void">{t("Đã hủy")}</option>
          </select>
        </label>
        <label className="relative flex-1 text-sm font-medium text-slate-700">
          <span className="sr-only">{t("Tìm hóa đơn")}</span>
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" aria-hidden="true" />
          <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={t("Số hóa đơn, phòng hoặc cư dân")} className={`${field} mt-0 pl-9`} />
        </label>
      </div>

      {bills === null ? (
        <div className="space-y-2 rounded-2xl border border-slate-200 bg-white p-4">{[1, 2, 3].map((i) => <div key={i} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}</div>
      ) : visible.length === 0 ? (
        <div className="rounded-2xl border border-slate-200 bg-white px-6 py-14 text-center text-sm text-slate-500">{MSG01}</div>
      ) : (
        <div className="grid items-start gap-5 xl:grid-cols-[minmax(0,1.5fr)_minmax(260px,1fr)]">
          <section className="min-w-0 rounded-2xl border border-slate-200 bg-white">
            <h2 className="border-b border-slate-200 px-4 py-3 text-lg font-semibold">{t("Danh sách hóa đơn")}</h2>
            <ul className="divide-y divide-slate-100">{page.items.map(bill => (
              <li key={bill.id}>
                <button type="button" aria-pressed={selected?.id === bill.id} onClick={() => setSelectedId(bill.id)}
                  className={`flex w-full flex-wrap items-center justify-between gap-2 px-4 py-3 text-left ${selected?.id === bill.id ? "bg-sky-50" : "hover:bg-slate-50"}`}>
                  <span className="min-w-0"><strong className="block break-all text-sm">{bill.invoiceNo}</strong><small className="text-slate-600">{t("Phòng")} {bill.roomCode} · {formatPeriod(bill.periodMonth)}</small></span>
                  <span className="flex flex-wrap items-center gap-2"><b className="text-sm tabular-nums">{formatMoney(bill.totalAmount)}</b><Badge className={BILL_STATUS_STYLE[bill.status]}>{BILL_STATUS_LABELS[bill.status]}</Badge></span>
                </button>
                {bill.id === selected?.id && <div className="px-4 pb-3 xl:hidden"><BillPreview bill={bill} onOpen={onOpen} /></div>}
              </li>
            ))}</ul>
            <Pagination state={page} unit={t("hóa đơn")} className="mx-3" />
          </section>
          {selected && <aside className="hidden rounded-2xl border border-slate-200 bg-white p-5 xl:block"><BillPreview bill={selected} onOpen={onOpen} /></aside>}
        </div>
      )}
    </div>
  );
}

function BillPreview({ bill, onOpen }: { bill: UtilityBill; onOpen: (bill: UtilityBill) => void }) {
  return <div className="space-y-4 pt-2">
    <div className="flex items-center gap-3"><ReceiptText aria-hidden="true" className="h-8 w-8 rounded-lg bg-sky-100 p-1.5 text-blue-700" /><h3 className="text-lg font-semibold">{t("Chi tiết hóa đơn")}</h3></div>
    <DetailList rows={[
      [t("Số hóa đơn"), bill.invoiceNo], [t("Phòng"), `${bill.roomCode} · ${bill.miniHouseName}`], [t("Cư dân"), bill.residentName ?? "—"],
      [t("Kỳ hóa đơn"), formatPeriod(bill.periodMonth)], [t("Hạn thanh toán"), formatDate(bill.dueDate)], [t("Tổng tiền"), formatMoney(bill.totalAmount)],
    ]} />
    <button type="button" className="rounded-xl bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700" onClick={() => onOpen(bill)}>{t("Mở hóa đơn")}</button>
  </div>;
}

function BillDialog({ bill, onClose, onVoid }: { bill: UtilityBill; onClose: () => void; onVoid: (reason: string) => Promise<void> }) {
  const [voiding, setVoiding] = useState(false);
  const [reason, setReason] = useState("");
  const [busy, setBusy] = useState(false);
  const reasonError = reason.trim().length > 0 && (reason.trim().length < 5 || reason.trim().length > 300) ? t("Lý do phải từ 5 đến 300 ký tự.") : null;
  return (
    <Dialog title={t("Hóa đơn {0}", bill.invoiceNo)} icon={<ReceiptText className="h-5 w-5 text-blue-600" />} onClose={onClose} wide>
      <div className="space-y-4 text-sm">
        <div className="flex flex-wrap items-center gap-2 text-xs text-slate-500">
          <Badge className={BILL_STATUS_STYLE[bill.status]}>{BILL_STATUS_LABELS[bill.status]}</Badge>
          <span>{t("Kỳ")} {formatPeriod(bill.periodMonth)}</span>·<span>{t("Phòng")} {bill.roomCode} ({bill.miniHouseName})</span>·
          <span>{bill.residentName ?? "—"}</span>·<span>{t("Hạn")} {formatDate(bill.dueDate)}</span>
        </div>
        <div className="overflow-hidden rounded-xl border border-slate-200">
          <table className="w-full text-left">
            <thead className="bg-slate-50 text-xs font-semibold text-slate-500">
              <tr>
                <th className="px-3 py-2">{t("Khoản")}</th>
                <th className="px-3 py-2 text-right">{t("Tiêu thụ")}</th>
                <th className="px-3 py-2 text-right">{t("Đơn giá")}</th>
                <th className="px-3 py-2 text-right">{t("Thành tiền")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-slate-100">
              {bill.lines.map((l, i) => (
                <tr key={i}>
                  <td className="px-3 py-2 text-slate-700">{l.description}</td>
                  <td className="whitespace-nowrap px-3 py-2 text-right tabular-nums">{formatNumber(l.quantity)} {l.unit}</td>
                  <td className="whitespace-nowrap px-3 py-2 text-right tabular-nums">{formatMoney(l.unitPrice)}</td>
                  <td className="whitespace-nowrap px-3 py-2 text-right font-semibold tabular-nums">{formatMoney(l.amount)}</td>
                </tr>
              ))}
            </tbody>
            <tfoot className="bg-slate-50">
              <tr>
                <td colSpan={3} className="px-3 py-2 text-right font-bold text-slate-900">{t("Tổng cộng")}</td>
                <td className="whitespace-nowrap px-3 py-2 text-right font-bold tabular-nums text-slate-900">{formatMoney(bill.totalAmount)}</td>
              </tr>
            </tfoot>
          </table>
        </div>
        <p className="text-xs text-slate-500">{t("Tiền điện nước được thu cùng tiền phòng trong khoản thu hằng tháng (trang Thanh toán).")}</p>
        {bill.status === "Issued" && !voiding && (
          <div className="flex items-center justify-between gap-3 rounded-xl border border-slate-200 px-4 py-3 text-xs text-slate-500">
            <span>{t("Lập sai (nhập nhầm chỉ số, sai đơn giá)? Hủy hóa đơn để sửa chỉ số rồi lập lại.")}</span>
            <button type="button" onClick={() => setVoiding(true)} className="shrink-0 rounded-lg border border-red-200 px-3 py-1.5 font-bold text-red-700 hover:bg-red-50">
              {t("Hủy hóa đơn")}
            </button>
          </div>
        )}
        {voiding && (
          <div className="space-y-2 rounded-xl border border-red-200 bg-red-50/50 p-4 text-xs">
            <p className="font-bold text-red-800">{t("Hủy hóa đơn")} {bill.invoiceNo}</p>
            <p className="text-slate-600">
              {t("Hóa đơn được giữ lại với trạng thái \"Đã hủy\", chỉ số được mở khóa để sửa. Nếu hóa đơn đã nằm trong khoản thu, hãy xóa khoản thu đó ở trang Thanh toán trước (khi chưa có thanh toán).")}
            </p>
            <textarea value={reason} onChange={(e) => setReason(e.target.value)} rows={2} maxLength={300} placeholder={t("Lý do, ví dụ: nhập nhầm chỉ số điện")}
              className="w-full rounded-lg border border-slate-300 px-3 py-2 text-xs focus:border-blue-500 focus:outline-none" />
            {reasonError && <p className="font-semibold text-red-600">{reasonError}</p>}
            <div className="flex justify-end gap-2">
              <button type="button" onClick={() => { setVoiding(false); setReason(""); }} className="rounded-lg border border-slate-300 px-3 py-1.5 font-bold text-slate-700 hover:bg-white">{t("Không hủy")}</button>
              <button type="button" disabled={busy || reason.trim().length < 5 || !!reasonError}
                onClick={() => { setBusy(true); void onVoid(reason).finally(() => setBusy(false)); }}
                className="rounded-lg bg-red-600 px-3 py-1.5 font-semibold text-white hover:bg-red-700 disabled:opacity-60">
                {busy ? t("Đang hủy...") : t("Xác nhận hủy")}
              </button>
            </div>
          </div>
        )}
      </div>
    </Dialog>
  );
}

// ------------------------------------------------------------------ small UI pieces

function Lines({ lines }: { lines: BillLine[] }) {
  return (
    <ul className="space-y-1 text-xs text-slate-600">
      {lines.map((l, i) => (
        <li key={i}>
          <span className="text-slate-800">{l.description}</span>
          <span className="block text-slate-500">{formatNumber(l.quantity)} {l.unit} × {formatMoney(l.unitPrice)} = <b className="text-slate-800">{formatMoney(l.amount)}</b></span>
        </li>
      ))}
    </ul>
  );
}

function Stat({ label, value, tone }: { label: string; value: string; tone?: "green" | "amber" | "blue" }) {
  const color = tone === "green" ? "text-emerald-700" : tone === "amber" ? "text-amber-700" : tone === "blue" ? "text-blue-700" : "text-slate-900";
  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-4">
      <p className="text-xs font-medium text-slate-500">{label}</p>
      <p className={`mt-1.5 text-xl font-bold ${color}`}>{value}</p>
    </div>
  );
}

function Badge({ className, children }: { className: string; children: React.ReactNode }) {
  return <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset ${className}`}>{children}</span>;
}
