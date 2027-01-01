import { useCallback, useEffect, useState, type ReactNode } from "react";
import { Droplets, Info, Pencil, Tag, X, Zap } from "lucide-react";
import {
  RATE_RULES,
  UNITS,
  UTILITY_LABELS,
  currentPeriod,
  formatMoney,
  formatPeriod,
  parsePrice,
  ratePriceError,
  shiftPeriod,
  type UtilityRate,
} from "../../domain/entities/utilityBill";
import { BillingApiError, utilityBillApi, type AuthFetch } from "../../data/datasources/utilityBillApi";
import { t } from "../../../../shared/i18n/language";

export const field =
  "mt-1 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm text-slate-900 focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100";

export function errorText(error: unknown): string {
  return error instanceof BillingApiError ? error.message : t("Đã có lỗi xảy ra. Vui lòng thử lại sau.");
}

/** Modal shell: Escape, Cancel or a click outside closes it without saving. */
export function Dialog({ title, icon, children, onClose, wide = false }: {
  title: string;
  icon?: ReactNode;
  children: ReactNode;
  onClose: () => void;
  wide?: boolean;
}) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm" onMouseDown={onClose}>
      <div role="dialog" aria-modal="true" aria-label={title}
        className={`max-h-[92vh] w-full overflow-y-auto rounded-2xl bg-white p-6 shadow-2xl ${wide ? "max-w-2xl" : "max-w-md"}`}
        onMouseDown={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between gap-4">
          <h2 className="flex items-center gap-2 text-lg font-bold text-slate-900">{icon}{title}</h2>
          <button type="button" onClick={onClose} aria-label={t("Đóng")} className="rounded-lg p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600">
            <X className="h-4 w-4" />
          </button>
        </div>
        <div className="mt-4">{children}</div>
      </div>
    </div>
  );
}

function Field({ label, error, hint, children }: { label: string; error?: string | null; hint?: string; children: ReactNode }) {
  return (
    <label className="block text-sm font-medium text-slate-700">
      {label}
      {children}
      {hint && !error && <span className="mt-1 block text-xs text-slate-500">{hint}</span>}
      {error && <span className="mt-1 block text-xs font-medium text-rose-600">{error}</span>}
    </label>
  );
}

/**
 * FE-09 UC-39 / UC-40: electricity and water rates of each Mini-House. A bill multiplies each room's consumption by the
 * rate of its period; changing a rate never rewrites issued bills.
 */
export function RatePanel({ authFetch, onSaved, onError }: {
  authFetch: AuthFetch;
  onSaved: (text: string) => void;
  onError: (text: string) => void;
}) {
  const [rows, setRows] = useState<UtilityRate[] | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [editing, setEditing] = useState<UtilityRate | null>(null);

  const load = useCallback(() => {
    setLoadError(null);
    utilityBillApi.rates(authFetch).then(setRows).catch((e) => setLoadError(errorText(e)));
  }, [authFetch]);

  useEffect(load, [load]);

  if (loadError) {
    return (
      <div className="rounded-2xl border border-slate-200 bg-white p-8 text-center">
        <p className="text-sm text-slate-500">{loadError}</p>
        <button type="button" onClick={load} className="mt-4 rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white">{t("Thử lại")}</button>
      </div>
    );
  }
  if (!rows) return <p className="text-sm text-slate-500">{t("Đang tải...")}</p>;

  const houses = [...new Map(rows.map((r) => [r.miniHouseId, r.miniHouseName])).entries()];
  const missing = rows.filter((r) => r.currentPrice === null && r.upcomingPrice === null).length;

  return (
    <div className="space-y-4">
      <div className="flex items-start gap-3 rounded-2xl border border-blue-100 bg-blue-50 px-4 py-3 text-sm text-blue-900">
        <Info className="mt-0.5 h-4 w-4 shrink-0" aria-hidden="true" />
        <p>{t("Đơn giá áp dụng từ tháng bạn chọn trở đi. Hóa đơn đã tạo giữ nguyên giá cũ; kỳ chưa tạo hóa đơn tính theo giá của chính tháng đó.")}</p>
      </div>
      {missing > 0 && (
        <p role="alert" className="rounded-xl border border-amber-200 bg-amber-50 px-4 py-3 text-sm text-amber-800">
          {t("Còn")} {missing} {t("đơn giá chưa cài. Phòng của nhà chưa có đơn giá sẽ không tạo được hóa đơn.")}
        </p>
      )}
      {houses.length === 0 ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-8 text-center text-sm text-slate-500">{t("Bạn chưa có nhà trọ đang hoạt động.")}</div>
      ) : (
        <div className="grid gap-4 lg:grid-cols-2">
          {houses.map(([id, name]) => (
            <section key={id} className="rounded-2xl border border-slate-200 bg-white p-5">
              <h3 className="flex items-center gap-2 font-bold text-slate-900"><Tag className="h-4 w-4 text-blue-600" aria-hidden="true" /> {name}</h3>
              <ul className="mt-3 divide-y divide-slate-100">
                {rows.filter((r) => r.miniHouseId === id).map((r) => {
                  const Icon = r.utilityType === "Water" ? Droplets : Zap;
                  return (
                    <li key={r.utilityType} className="flex flex-wrap items-center justify-between gap-3 py-3">
                      <div className="flex items-center gap-3">
                        <span className={`flex h-9 w-9 items-center justify-center rounded-xl ${r.utilityType === "Water" ? "bg-sky-50 text-sky-600" : "bg-amber-50 text-amber-600"}`}>
                          <Icon className="h-4 w-4" aria-hidden="true" />
                        </span>
                        <div>
                          <div className="text-sm font-semibold text-slate-900">
                            {UTILITY_LABELS[r.utilityType]}:{" "}
                            {r.currentPrice !== null
                              ? <span className="tabular-nums">{formatMoney(r.currentPrice)}/{r.unit}</span>
                              : <span className="font-medium text-amber-700">{t("chưa cài đơn giá")}</span>}
                          </div>
                          <div className="text-xs text-slate-500">
                            {r.currentFrom && t("Áp dụng từ tháng {0}", formatPeriod(r.currentFrom))}
                            {r.upcomingPrice !== null && r.upcomingFrom && (
                              <span className="ml-1 font-semibold text-blue-700">
                                {r.currentFrom ? "· " : ""}{t("Từ tháng")} {formatPeriod(r.upcomingFrom)}: {formatMoney(r.upcomingPrice)}/{r.unit}
                              </span>
                            )}
                          </div>
                        </div>
                      </div>
                      <button type="button" onClick={() => setEditing(r)}
                        className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50">
                        <Pencil className="h-3.5 w-3.5" aria-hidden="true" /> {r.currentPrice === null && r.upcomingPrice === null ? t("Cài đơn giá") : t("Đổi giá")}
                      </button>
                    </li>
                  );
                })}
              </ul>
            </section>
          ))}
        </div>
      )}

      {editing && (
        <RateDialog
          authFetch={authFetch}
          rate={editing}
          onClose={() => setEditing(null)}
          onSaved={(next) => {
            setRows(next);
            setEditing(null);
            onSaved(t("Đã lưu đơn giá {0} cho {1}.", UTILITY_LABELS[editing.utilityType].toLowerCase(), editing.miniHouseName));
          }}
          onError={onError}
        />
      )}
    </div>
  );
}

/** UC-39 / UC-40: new rate from a month (the same month as the latest rate corrects it). */
export function RateDialog({ authFetch, rate, onClose, onSaved, onError }: {
  authFetch: AuthFetch;
  rate: UtilityRate;
  onClose: () => void;
  onSaved: (rows: UtilityRate[]) => void;
  onError: (text: string) => void;
}) {
  const type = rate.utilityType;
  const thisMonth = currentPeriod();
  const latest = rate.upcomingFrom ?? rate.currentFrom;
  const started = !!rate.currentFrom;
  const first = started ? shiftPeriod(thisMonth, 1) : thisMonth;
  const last = shiftPeriod(thisMonth, RATE_RULES.monthsAhead);
  const months = Array.from({ length: RATE_RULES.monthsAhead + 1 }, (_, i) => shiftPeriod(first, i)).filter((m) => m <= last);
  const [price, setPrice] = useState(String(rate.upcomingPrice ?? rate.currentPrice ?? ""));
  const [from, setFrom] = useState(months[0]);
  const [touched, setTouched] = useState(false);
  const [serverError, setServerError] = useState<{ field: string | null; text: string } | null>(null);
  const [busy, setBusy] = useState(false);
  const priceError = touched ? ratePriceError(price, type) : null;
  const correcting = from === latest;
  const replacing = !!rate.upcomingFrom && from !== rate.upcomingFrom;

  const save = async () => {
    setTouched(true);
    if (ratePriceError(price, type)) return;
    setBusy(true);
    setServerError(null);
    try {
      onSaved(await utilityBillApi.setRate(authFetch, { miniHouseId: rate.miniHouseId, utilityType: type, unitPrice: parsePrice(price), effectiveFrom: from }));
    } catch (e) {
      if (e instanceof BillingApiError && e.field) setServerError({ field: e.field, text: e.message });
      else onError(errorText(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <Dialog title={t("Đơn giá {0} · {1}", UTILITY_LABELS[type].toLowerCase(), rate.miniHouseName)} icon={type === "Water" ? <Droplets className="h-5 w-5" /> : <Zap className="h-5 w-5" />} onClose={onClose}>
      <div className="space-y-4">
        <Field label={t("Đơn giá (đ/{0}) *", UNITS[type])} error={priceError ?? (serverError?.field === "unitPrice" ? serverError.text : null)}
          hint={type === "Water" ? t("Ví dụ 15000. Tối đa 200.000 đ/m³.") : t("Ví dụ 3500. Tối đa 20.000 đ/kWh.")}>
          <input className={field} inputMode="numeric" autoFocus value={price} onChange={(e) => { setPrice(e.target.value); setServerError(null); }}
            onBlur={() => setTouched(true)} aria-invalid={!!priceError} />
        </Field>
        <Field label={t("Áp dụng từ tháng *")} error={serverError?.field === "effectiveFrom" ? serverError.text : null}
          hint={replacing
            ? t("Đơn giá từ tháng {0} chưa áp dụng sẽ được thay bằng đơn giá này.", formatPeriod(rate.upcomingFrom!))
            : correcting ? t("Cùng tháng với đơn giá đang có: đơn giá đó sẽ được sửa lại.") : t("Đơn giá trước đó dùng đến hết tháng liền trước.")}>
          <select className={field} value={from} onChange={(e) => { setFrom(e.target.value); setServerError(null); }}>
            {months.map((m) => <option key={m} value={m}>{t("Tháng")} {formatPeriod(m)}{m === thisMonth ? t(" (tháng này)") : ""}</option>)}
          </select>
        </Field>
        <p className="rounded-lg bg-slate-50 px-3 py-2 text-xs text-slate-500">
          {started
            ? t("Tháng này vẫn tính theo đơn giá cũ đã báo cho cư dân. Đơn giá mới áp dụng từ tháng {0}; hóa đơn đã tạo giữ nguyên giá cũ.", formatPeriod(from))
            : <>{t("Hóa đơn đã tạo giữ nguyên giá cũ. Các kỳ từ tháng")} {formatPeriod(from)} {t("chưa tạo hóa đơn sẽ tính theo giá mới.")}</>}
        </p>
        <div className="flex justify-end gap-3">
          <button type="button" onClick={onClose} className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50">{t("Hủy")}</button>
          <button type="button" disabled={busy} onClick={() => void save()} className="rounded-lg bg-blue-600 px-5 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-60">
            {busy ? t("Đang lưu...") : t("Lưu đơn giá")}
          </button>
        </div>
      </div>
    </Dialog>
  );
}
