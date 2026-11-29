import { useCallback, useEffect, useMemo, useState } from "react";
import { Droplets, Home, Trash2, TrendingUp, X, Zap } from "lucide-react";
import { useAuth } from "../../../auth";
import { ConfirmDialog } from "./ConfirmDialog";
import { aiApi } from "../../data/datasources/aiApi";
import {
  anomalyAdvice,
  MSG01,
  periodText,
  SEVERITY_LABELS,
  UTILITY_LABELS,
  UTILITY_UNITS,
  type AnomalyAlert,
  type AnomalyFilter,
} from "../../domain/entities/ai";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { formatDateTime } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

const SEVERITY_STYLE = {
  High: "bg-rose-50 text-rose-700 ring-rose-200",
  Medium: "bg-amber-50 text-amber-700 ring-amber-200",
  Low: "bg-sky-50 text-sky-700 ring-sky-200",
} as const;

const select = "rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900";
const number = (v: number) => v.toLocaleString("vi-VN", { maximumFractionDigits: 2 });
const when = (value: string) => formatDateTime(value);
const RANK = { Low: 0, Medium: 1, High: 2 } as const;

function groupOf(items: AnomalyAlert[]): AnomalyAlert[][] {
  const groups = new Map<string, AnomalyAlert[]>();
  for (const a of items) {
    const key = `${a.roomId}-${a.periodMonth}`;
    groups.set(key, [...(groups.get(key) ?? []), a]);
  }
  return [...groups.values()].map((g) => g.sort((x, y) => (x.utilityType === "Electricity" ? 0 : 1) - (y.utilityType === "Electricity" ? 0 : 1)));
}

function Row({ a, onDismiss }: { a: AnomalyAlert; onDismiss?: (a: AnomalyAlert) => void }) {
  const unit = UTILITY_UNITS[a.utilityType];
  const water = a.utilityType === "Water";
  const Icon = water ? Droplets : Zap;
  return (
    <div className={`rounded-xl border-l-4 bg-slate-50/60 p-3 ${water ? "border-sky-400" : "border-amber-400"}`}>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="flex items-center gap-2 text-sm font-semibold text-slate-900">
          <span className={`flex h-7 w-7 items-center justify-center rounded-lg ${water ? "bg-sky-100 text-sky-600" : "bg-amber-100 text-amber-600"}`}>
            <Icon className="h-4 w-4" aria-hidden="true" />
          </span>
          {UTILITY_LABELS[a.utilityType]} {t("tăng")} {number(a.deviationPercent)}%
        </p>
        <div className="flex items-center gap-1">
          <span className={`rounded-full px-2 py-0.5 text-[11px] font-semibold ring-1 ring-inset ${SEVERITY_STYLE[a.severity]}`}>
            {SEVERITY_LABELS[a.severity]}
          </span>
          {onDismiss && (
            <button type="button" onClick={() => onDismiss(a)} aria-label={t("Xoá cảnh báo {0}", UTILITY_LABELS[a.utilityType].toLowerCase())} title={t("Xoá cảnh báo")}
              className="rounded-lg p-1.5 text-slate-400 hover:bg-rose-50 hover:text-rose-600">
              <Trash2 className="h-4 w-4" aria-hidden="true" />
            </button>
          )}
        </div>
      </div>
      <dl className="mt-2 grid grid-cols-3 gap-3 text-sm">
        <div>
          <dt className="text-xs text-slate-500">{t("Mức thường ngày")}</dt>
          <dd className="font-semibold tabular-nums text-slate-900">{number(a.baselineValue)} {unit}</dd>
        </div>
        <div>
          <dt className="text-xs text-slate-500">{t("Kỳ này")}</dt>
          <dd className="font-semibold tabular-nums text-rose-700">{number(a.currentValue)} {unit}</dd>
        </div>
        <div>
          <dt className="text-xs text-slate-500">{t("Chênh lệch")}</dt>
          <dd className="font-semibold tabular-nums text-slate-900">+{number(a.currentValue - a.baselineValue)} {unit}</dd>
        </div>
      </dl>
      <p className="mt-2 text-sm text-slate-600">{anomalyAdvice(a)}</p>
    </div>
  );
}

export function AnomalyAlertsPanel({ isOwner }: { isOwner: boolean }) {
  const { authFetch } = useAuth();
  const [filter, setFilter] = useState<AnomalyFilter>({ utilityType: "", severity: "", status: "" });
  const dismissed = filter.status === "Dismissed";
  const [items, setItems] = useState<AnomalyAlert[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const groups = useMemo(() => groupOf(items ?? []), [items]);
  const page = usePagination(groups, 10);
  const [removing, setRemoving] = useState<AnomalyAlert | null>(null);
  const [busy, setBusy] = useState(false);
  const [notice, setNotice] = useState<{ kind: "success" | "error"; text: string } | null>(null);

  const dismiss = async () => {
    if (!removing) return;
    setBusy(true);
    try {
      const { message } = await aiApi.dismiss(authFetch, removing.id);
      setItems((list) => (list ?? []).filter((x) => x.id !== removing.id));
      setNotice({ kind: "success", text: message ?? t("Đã xoá cảnh báo.") });
    } catch (e) {
      setNotice({ kind: "error", text: e instanceof Error ? e.message : t("Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.") });
    } finally {
      setBusy(false);
      setRemoving(null);
    }
  };

  const load = useCallback(async () => {
    setError(null);
    setItems(null);
    try {
      setItems(await aiApi.anomalies(authFetch, filter));
    } catch (e) {
      setError(e instanceof Error ? e.message : t("Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau."));
    }
  }, [authFetch, filter]);

  useEffect(() => {
    void load();
  }, [load]);

  return (
    <section className="space-y-4">
      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-5 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <h2 className="flex items-center gap-2 font-semibold text-slate-900">
            <TrendingUp className="h-4 w-4 text-blue-600" aria-hidden="true" /> {t("Cảnh báo tiêu thụ bất thường")}
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            {isOwner
              ? t("AI so sánh lượng điện, nước mỗi kỳ với mức thường ngày của từng phòng trong nhà trọ của bạn.")
              : t("AI so sánh lượng điện, nước mỗi kỳ của phòng bạn với mức thường ngày để phát hiện rò rỉ hoặc dùng quá mức.")}
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          {isOwner && (
            <label className="text-sm">
              <span className="sr-only">{t("Trạng thái")}</span>
              <select value={filter.status} onChange={(e) => { setNotice(null); setFilter((f) => ({ ...f, status: e.target.value as AnomalyFilter["status"] })); }} className={select}>
                <option value="">{t("Đang theo dõi")}</option>
                <option value="Dismissed">{t("Đã xoá")}</option>
              </select>
            </label>
          )}
          <label className="text-sm">
            <span className="sr-only">{t("Loại")}</span>
            <select value={filter.utilityType} onChange={(e) => setFilter((f) => ({ ...f, utilityType: e.target.value as AnomalyFilter["utilityType"] }))} className={select}>
              <option value="">{t("Điện và nước")}</option>
              <option value="Electricity">{t("Điện")}</option>
              <option value="Water">{t("Nước")}</option>
            </select>
          </label>
          <label className="text-sm">
            <span className="sr-only">{t("Mức độ")}</span>
            <select value={filter.severity} onChange={(e) => setFilter((f) => ({ ...f, severity: e.target.value as AnomalyFilter["severity"] }))} className={select}>
              <option value="">{t("Mọi mức độ")}</option>
              <option value="High">Cao</option>
              <option value="Medium">{t("Trung bình")}</option>
              <option value="Low">{t("Thấp")}</option>
            </select>
          </label>
        </div>
      </div>

      {notice && (
        <div role="status" className={`flex items-start justify-between gap-3 rounded-xl border px-4 py-3 text-sm ${notice.kind === "success" ? "border-emerald-200 bg-emerald-50 text-emerald-800" : "border-rose-200 bg-rose-50 text-rose-700"}`}>
          {notice.text}
          <button type="button" onClick={() => setNotice(null)} aria-label={t("Đóng")} className="shrink-0"><X className="h-4 w-4" /></button>
        </div>
      )}

      {removing && (
        <ConfirmDialog title={t("Xoá cảnh báo?")} confirmLabel={t("Xoá")} tone="danger" busy={busy} onConfirm={() => void dismiss()} onClose={() => setRemoving(null)}>
          <p>{t("Cảnh báo")} <b>{UTILITY_LABELS[removing.utilityType].toLowerCase()} {t("tăng")} {number(removing.deviationPercent)}%</b> {t("của phòng")} {removing.roomCode}{t(", kỳ")} {periodText(removing.periodMonth)} {t("sẽ được xoá khỏi danh sách của bạn và của cư dân.")}</p>
          <p>{t("Chỉ nên xoá khi đã kiểm tra xong (ví dụ đã sửa chỗ rò rỉ hoặc ghi nhầm chỉ số). Cảnh báo vẫn được lưu trong lịch sử hệ thống.")}</p>
        </ConfirmDialog>
      )}

      {error ? (
        <div role="alert" className="flex items-center justify-between rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
          <button type="button" onClick={() => void load()} className="font-semibold hover:underline">{t("Thử lại")}</button>
        </div>
      ) : items === null ? (
        <div className="space-y-2">{[1, 2, 3].map((i) => <div key={i} className="h-20 animate-pulse rounded-2xl bg-slate-100" />)}</div>
      ) : items.length === 0 ? (
        <div className="rounded-2xl border border-slate-200 bg-white px-6 py-12 text-center text-sm text-slate-500">
          {dismissed ? t("Chưa có cảnh báo nào đã xoá.") : filter.utilityType || filter.severity ? MSG01 : t("Chưa có cảnh báo nào. Lượng điện, nước đang ở mức bình thường.")}
        </div>
      ) : (
        <>
          <ul className="space-y-3">
            {page.items.map((group) => {
              const first = group[0];
              const worst = group.reduce((w, a) => (RANK[a.severity] > RANK[w.severity] ? a : w), first);
              return (
                <li key={`${first.roomId}-${first.periodMonth}`} className={`rounded-2xl border border-slate-200 p-4 ${dismissed ? "bg-slate-50 opacity-80" : "bg-white"}`}>
                  <div className="flex flex-wrap items-start justify-between gap-2">
                    <div className="flex items-start gap-3">
                      <span className="flex h-9 w-9 shrink-0 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
                        <Home className="h-4 w-4" aria-hidden="true" />
                      </span>
                      <div>
                        <p className="font-semibold text-slate-900">
                          {t("Phòng")} {first.roomCode} {t("· Kỳ")} {periodText(first.periodMonth)}
                        </p>
                        <p className="text-xs text-slate-500">
                          {first.miniHouseName} · {group.map((a) => UTILITY_LABELS[a.utilityType]).join(t(" và "))} {t("tăng bất thường · Phát hiện lúc")} {when(first.createdAt)}
                        </p>
                      </div>
                    </div>
                    <div className="flex flex-wrap items-center gap-1.5">
                      {dismissed && <span className="rounded-full bg-slate-100 px-2.5 py-0.5 text-xs font-semibold text-slate-600 ring-1 ring-inset ring-slate-200">{t("Đã xoá")}</span>}
                      <span className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset ${SEVERITY_STYLE[worst.severity]}`}>
                        {t("Mức")} {SEVERITY_LABELS[worst.severity].toLowerCase()}
                      </span>
                    </div>
                  </div>
                  <div className="mt-3 space-y-3">
                    {group.map((a) => <Row key={a.id} a={a} onDismiss={isOwner && !dismissed ? setRemoving : undefined} />)}
                  </div>
                </li>
              );
            })}
          </ul>
          <Pagination state={page} unit={t("kỳ cảnh báo")} />
        </>
      )}
    </section>
  );
}
