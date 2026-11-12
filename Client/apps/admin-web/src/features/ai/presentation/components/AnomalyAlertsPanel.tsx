import { useCallback, useEffect, useState } from "react";
import { Droplets, TrendingUp, Zap } from "lucide-react";
import { useAuth } from "../../../auth";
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

const SEVERITY_STYLE = {
  High: "bg-rose-50 text-rose-700 ring-rose-200",
  Medium: "bg-amber-50 text-amber-700 ring-amber-200",
  Low: "bg-sky-50 text-sky-700 ring-sky-200",
} as const;

const select = "rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900";
const number = (v: number) => v.toLocaleString("vi-VN", { maximumFractionDigits: 2 });
const when = (value: string) => new Date(value.endsWith("Z") ? value : `${value}Z`).toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" });

export function AnomalyAlertsPanel({ isOwner }: { isOwner: boolean }) {
  const { authFetch } = useAuth();
  const [filter, setFilter] = useState<AnomalyFilter>({ utilityType: "", severity: "" });
  const [items, setItems] = useState<AnomalyAlert[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const page = usePagination(items ?? [], 10);

  const load = useCallback(async () => {
    setError(null);
    setItems(null);
    try {
      setItems(await aiApi.anomalies(authFetch, filter));
    } catch (e) {
      setError(e instanceof Error ? e.message : "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.");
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
            <TrendingUp className="h-4 w-4 text-blue-600" aria-hidden="true" /> Cảnh báo tiêu thụ bất thường
          </h2>
          <p className="mt-1 text-sm text-slate-500">
            {isOwner
              ? "AI so sánh lượng điện, nước mỗi kỳ với mức thường ngày của từng phòng trong nhà trọ của bạn."
              : "AI so sánh lượng điện, nước mỗi kỳ của phòng bạn với mức thường ngày để phát hiện rò rỉ hoặc dùng quá mức."}
          </p>
        </div>
        <div className="flex gap-2">
          <label className="text-sm">
            <span className="sr-only">Loại</span>
            <select value={filter.utilityType} onChange={(e) => setFilter((f) => ({ ...f, utilityType: e.target.value as AnomalyFilter["utilityType"] }))} className={select}>
              <option value="">Điện và nước</option>
              <option value="Electricity">Điện</option>
              <option value="Water">Nước</option>
            </select>
          </label>
          <label className="text-sm">
            <span className="sr-only">Mức độ</span>
            <select value={filter.severity} onChange={(e) => setFilter((f) => ({ ...f, severity: e.target.value as AnomalyFilter["severity"] }))} className={select}>
              <option value="">Mọi mức độ</option>
              <option value="High">Cao</option>
              <option value="Medium">Trung bình</option>
              <option value="Low">Thấp</option>
            </select>
          </label>
        </div>
      </div>

      {error ? (
        <div role="alert" className="flex items-center justify-between rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
          <button type="button" onClick={() => void load()} className="font-semibold hover:underline">Thử lại</button>
        </div>
      ) : items === null ? (
        <div className="space-y-2">{[1, 2, 3].map((i) => <div key={i} className="h-20 animate-pulse rounded-2xl bg-slate-100" />)}</div>
      ) : items.length === 0 ? (
        <div className="rounded-2xl border border-slate-200 bg-white px-6 py-12 text-center text-sm text-slate-500">
          {filter.utilityType || filter.severity ? MSG01 : "Chưa có cảnh báo nào. Lượng điện, nước đang ở mức bình thường."}
        </div>
      ) : (
        <>
          <ul className="space-y-3">
            {page.items.map((a) => {
              const unit = UTILITY_UNITS[a.utilityType];
              const Icon = a.utilityType === "Water" ? Droplets : Zap;
              return (
                <li key={a.id} className="rounded-2xl border border-slate-200 bg-white p-4">
                  <div className="flex flex-wrap items-start justify-between gap-2">
                    <div className="flex items-start gap-3">
                      <span className={`flex h-9 w-9 shrink-0 items-center justify-center rounded-xl ${a.utilityType === "Water" ? "bg-sky-50 text-sky-600" : "bg-amber-50 text-amber-600"}`}>
                        <Icon className="h-4 w-4" aria-hidden="true" />
                      </span>
                      <div>
                        <p className="font-semibold text-slate-900">
                          {UTILITY_LABELS[a.utilityType]} tăng {number(a.deviationPercent)}% · Phòng {a.roomCode}
                        </p>
                        <p className="text-xs text-slate-500">{a.miniHouseName} · Kỳ {periodText(a.periodMonth)} · Phát hiện lúc {when(a.createdAt)}</p>
                      </div>
                    </div>
                    <span className={`rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset ${SEVERITY_STYLE[a.severity]}`}>
                      Mức {SEVERITY_LABELS[a.severity].toLowerCase()}
                    </span>
                  </div>
                  <dl className="mt-3 grid grid-cols-2 gap-3 text-sm sm:grid-cols-3">
                    <div>
                      <dt className="text-xs text-slate-500">Mức thường ngày</dt>
                      <dd className="font-semibold tabular-nums text-slate-900">{number(a.baselineValue)} {unit}</dd>
                    </div>
                    <div>
                      <dt className="text-xs text-slate-500">Kỳ này</dt>
                      <dd className="font-semibold tabular-nums text-rose-700">{number(a.currentValue)} {unit}</dd>
                    </div>
                    <div className="col-span-2 sm:col-span-1">
                      <dt className="text-xs text-slate-500">Chênh lệch</dt>
                      <dd className="font-semibold tabular-nums text-slate-900">+{number(a.currentValue - a.baselineValue)} {unit}</dd>
                    </div>
                  </dl>
                  <p className="mt-3 rounded-lg bg-slate-50 p-3 text-sm text-slate-600">{anomalyAdvice(a)}</p>
                </li>
              );
            })}
          </ul>
          <Pagination state={page} unit="cảnh báo" />
        </>
      )}
    </section>
  );
}
