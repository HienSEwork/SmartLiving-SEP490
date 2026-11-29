import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { useEffect, useMemo, useState } from "react";
import { useAuth } from "../../../auth";
import { createLocalServiceApi } from "../../data/localServiceApi";
import type { ListingStatus, SponsoredLocalService } from "../../domain/localService";
import { formatVnd } from "../../../minihouse";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { t } from "../../../../shared/i18n/language";

const card = "rounded-2xl border border-slate-200 bg-white p-5 sm:p-6";
const primary = "rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50";
const secondary = "rounded-lg border border-slate-300 bg-white px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50";
const inputClass = "mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100";
const LABEL: Record<ListingStatus, [string, string]> = {
  Draft: [t("Bản nháp"), "bg-slate-100 text-slate-700"],
  AwaitingSponsor: [t("Chờ bạn xác nhận"), "bg-amber-50 text-amber-700"],
  Pending: [t("Chờ quản trị viên duyệt"), "bg-blue-50 text-blue-700"],
  Published: [t("Đang công khai"), "bg-emerald-50 text-emerald-700"],
  Unpublished: [t("Đã duyệt · Đang ẩn"), "bg-slate-100 text-slate-600"],
  Rejected: [t("Bị từ chối"), "bg-rose-50 text-rose-700"],
};
const price = (from: number | null, to: number | null, note: string | null) =>
  from === null ? t("Chưa ghi giá") : `${formatVnd(from)}${to !== null ? ` – ${formatVnd(to)}` : ""}${note ? ` / ${note}` : ""}`;

/**
 * FE-18: the owner who invited a station (FE-17) confirms each listing that station submits, before an administrator
 * reviews it. Confirm only what you know is true: you vouch for the station.
 */
export function SponsoredServicesPage() {
  const { authFetch } = useAuth();
  const api = useMemo(() => createLocalServiceApi(authFetch), [authFetch]);
  const [items, setItems] = useState<SponsoredLocalService[]>([]);
  const [loading, setLoading] = useState(true);
  const [reload, setReload] = useState(0);
  const [busy, setBusy] = useState<string | null>(null);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [declineId, setDeclineId] = useState<string | null>(null);
  const [reason, setReason] = useState("");
  const [view, setView] = useState<"waiting" | "handled" | "all">("waiting");
  const [selectedId, setSelectedId] = useState<string>();

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true); setError("");
    api.sponsored(controller.signal).then(value => { if (!controller.signal.aborted) setItems(value); })
      .catch(e => { if (!controller.signal.aborted) setError(e instanceof Error ? e.message : t("Không tải được danh sách dịch vụ.")); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, reload]);

  async function decide(item: SponsoredLocalService, approved: boolean) {
    if (busy) return;
    if (!approved && (!reason.trim() || reason.trim().length > 300)) { setError(t("Nhập lý do từ chối, tối đa 300 ký tự.")); return; }
    if (approved && !window.confirm(t("Xác nhận dịch vụ \"{0}\" của trạm {1}? Dịch vụ sẽ được gửi tới quản trị viên duyệt.", item.service.name, item.providerName))) return;
    setBusy(item.service.id); setError(""); setMessage("");
    try {
      await api.sponsorReview(item.service.id, approved, approved ? null : reason.trim());
      setMessage(approved ? t("Đã xác nhận dịch vụ \"{0}\". Quản trị viên sẽ duyệt tiếp.", item.service.name) : t("Đã từ chối dịch vụ \"{0}\" và báo cho trạm.", item.service.name));
      setDeclineId(null); setReason(""); setReload(value => value + 1);
    } catch (e) { setError(e instanceof Error ? e.message : t("Không thể xử lý dịch vụ.")); }
    finally { setBusy(null); }
  }

  const waiting = items.filter(i => i.service.publishStatus === "AwaitingSponsor");
  const visible = view === "all" ? items : view === "handled" ? items.filter(item => item.service.publishStatus !== "AwaitingSponsor") : waiting;
  const page = usePagination(visible, 10);

  const selected = page.items.find(item => item.service.id === selectedId) ?? page.items[0];
  const s = selected?.service;
  return <div className="space-y-6">
    <WorkspaceHeading title={t("Xác nhận dịch vụ")} description={t("Kiểm tra thông tin, giá và địa điểm của dịch vụ trước khi chuyển quản trị viên xét duyệt.")} />
    <div className="flex flex-wrap gap-2" aria-label={t("Trạng thái xác nhận")}>
      {([["waiting",t("Chờ xác nhận")], ["handled",t("Đã xử lý")], ["all",t("Tất cả")]] as const).map(([value,label]) =>
        <button key={value} type="button" aria-pressed={view === value} onClick={() => setView(value)} className={`rounded-lg px-3.5 py-2.5 text-sm font-semibold ${view === value ? "bg-blue-100 text-blue-800" : "text-slate-600 hover:bg-slate-100"}`}>{label}{value === "waiting" && ` (${waiting.length})`}</button>)}
    </div>
    {error && <p role="alert" className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">{error}</p>}
    {message && <p role="status" className="rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3 text-sm text-emerald-800">{message}</p>}
    <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1.75fr)_minmax(0,1fr)]">
    <section className={`${card} min-w-0`}>
      <div className="flex flex-wrap items-center justify-between gap-3">
        <h2 className="text-lg font-semibold text-slate-900">{t("Dịch vụ của trạm được giới thiệu")}</h2>
        <button type="button" disabled={loading} onClick={() => setReload(value => value + 1)} className="min-h-10 text-sm font-semibold text-blue-700 hover:underline">{t("Làm mới")}</button>
      </div>
      {loading ? <p className="py-4 text-sm text-slate-500">{t("Đang tải dịch vụ…")}</p>
        : visible.length === 0 ? <p className="py-4 text-sm text-slate-500">{view === "waiting" ? t("Không có dịch vụ nào đang chờ bạn xác nhận.") : t("Không có dịch vụ phù hợp.")}</p>
        : <><div className="mt-4 divide-y divide-slate-200 border-y border-slate-200">{page.items.map(item => <button type="button" key={item.service.id} aria-pressed={selected?.service.id === item.service.id}
          aria-controls="sponsored-detail" onClick={() => {
            setSelectedId(item.service.id); setDeclineId(null); setReason("");
            if (window.matchMedia("(max-width: 1279px)").matches) document.getElementById("sponsored-detail")?.focus();
          }} className={`flex w-full flex-wrap items-center gap-3 px-3 py-3 text-left ${selected?.service.id === item.service.id ? "bg-blue-50" : "hover:bg-slate-50"}`}>
          <span className="min-w-0 basis-36 grow"><strong className="block text-sm text-slate-900">{item.service.name}</strong><span className="text-xs text-slate-500">{item.providerName}</span></span>
          <span className="text-xs text-slate-600">{price(item.service.priceFrom,item.service.priceTo,item.service.priceNote)}</span>
          <span className={`rounded-full px-2.5 py-1 text-xs font-semibold ${LABEL[item.service.publishStatus][1]}`}>{LABEL[item.service.publishStatus][0]}</span>
        </button>)}</div><Pagination state={page} unit={t("dịch vụ")} /></>}
    </section>
    {selected && s && <article id="sponsored-detail" tabIndex={-1} className={`${card} min-w-0`}>
            <div className="flex flex-wrap items-start justify-between gap-3">
              <div><h3 className="text-base font-semibold text-slate-900">{s.name}</h3>
                <p className="mt-1 text-sm text-slate-600">{t("Trạm:")} <span className="font-medium text-slate-900">{selected.providerName}</span> · {selected.providerAddress}</p></div>
              <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ${LABEL[s.publishStatus][1]}`}>{LABEL[s.publishStatus][0]}</span>
            </div>
            <dl className="mt-3 grid gap-2 text-sm sm:grid-cols-2">
              <div><dt className="text-xs text-slate-500">{t("Giá")}</dt><dd>{price(s.priceFrom, s.priceTo, s.priceNote)}</dd></div>
              <div><dt className="text-xs text-slate-500">{t("Giờ hoạt động")}</dt><dd>{s.openingHours ?? t("Theo giờ của trạm")}</dd></div>
              <div className="sm:col-span-2"><dt className="text-xs text-slate-500">{t("Mô tả")}</dt><dd className="whitespace-pre-wrap">{s.description ?? t("Chưa có")}</dd></div>
              <div className="sm:col-span-2"><dt className="text-xs text-slate-500">{t("Vị trí")}</dt><dd>{s.latitude !== null && s.longitude !== null
                ? <a href={`https://www.google.com/maps?q=${s.latitude},${s.longitude}`} target="_blank" rel="noreferrer" className="font-semibold text-blue-700 hover:underline">{t("Vị trí riêng của dịch vụ · Xem trên bản đồ")}</a>
                : t("Dùng vị trí của trạm")}</dd></div>
              {s.rejectReason && <div className="sm:col-span-2"><dt className="text-xs text-slate-500">{t("Lý do từ chối")}</dt><dd className="text-rose-700">{s.rejectReason}</dd></div>}
            </dl>
            {s.publishStatus === "AwaitingSponsor" && <div className="mt-4 flex flex-wrap gap-2">
              <button type="button" disabled={!!busy} onClick={() => void decide(selected, true)} className={primary}>{busy === s.id ? t("Đang xử lý…") : t("Xác nhận")}</button>
              <button type="button" disabled={!!busy} onClick={() => { setDeclineId(s.id); setReason(""); setError(""); }} className={secondary}>{t("Từ chối")}</button>
            </div>}
            {declineId === s.id && <form onSubmit={event => { event.preventDefault(); void decide(selected, false); }} className="mt-3 rounded-xl border border-amber-200 bg-amber-50 p-3">
              <label className="block text-sm font-medium text-slate-700">{t("Lý do từ chối (trạm sẽ nhận được)")}<textarea required maxLength={300} rows={2} value={reason} onChange={event => setReason(event.target.value)} className={inputClass} /></label>
              <div className="mt-2 flex gap-2"><button type="submit" disabled={!!busy || !reason.trim()} className={primary}>{t("Gửi từ chối")}</button>
                <button type="button" disabled={!!busy} onClick={() => setDeclineId(null)} className={secondary}>{t("Hủy")}</button></div>
            </form>}
    </article>}
    </div>
  </div>;
}
