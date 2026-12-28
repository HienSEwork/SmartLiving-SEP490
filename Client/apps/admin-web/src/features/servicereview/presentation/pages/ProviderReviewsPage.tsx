import { useEffect, useMemo, useState } from "react";
import { useAuth } from "../../../auth";
import { t, locale } from "../../../../shared/i18n/language";
import { serviceReviewApi } from "../../data/serviceReviewApi";
import type { HiddenReview, OwnService, ServiceReviewList } from "../../domain/serviceReview";
import { Stars } from "../widgets/Stars";
import { ReviewImages } from "../widgets/ReviewImages";

const primary = "rounded-lg bg-blue-600 px-3 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50";
const secondary = "rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50";
const inputClass = "mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100";

/** FE-18: the provider reads reviews of its services, answers them, and reports false or abusive ones to an administrator. */
export function ProviderReviewsPage() {
  const { authFetch } = useAuth();
  const api = useMemo(() => serviceReviewApi(authFetch), [authFetch]);
  const [services, setServices] = useState<OwnService[]>([]);
  const [serviceId, setServiceId] = useState("");
  const [data, setData] = useState<ServiceReviewList | null>(null);
  const [hidden, setHidden] = useState<HiddenReview[]>([]);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [reload, setReload] = useState(0);
  const [active, setActive] = useState<{ id: string; kind: "reply" | "report" } | null>(null);
  const [text, setText] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    const c = new AbortController();
    api.ownServices(c.signal).then(list => { if (c.signal.aborted) return; const live = list.filter(s => s.publishStatus === "Published"); setServices(live); setServiceId(v => v || live[0]?.id || ""); })
      .catch(e => { if (!c.signal.aborted) setError(e instanceof Error ? e.message : t("Chưa tải được dịch vụ.")); });
    return () => c.abort();
  }, [api]);
  useEffect(() => {
    if (!serviceId) { setData(null); return; }
    const c = new AbortController(); setData(null);
    api.list(serviceId, c.signal).then(v => { if (!c.signal.aborted) setData(v); })
      .catch(e => { if (!c.signal.aborted) setError(e instanceof Error ? e.message : t("Chưa tải được đánh giá.")); });
    return () => c.abort();
  }, [api, serviceId, reload]);

  useEffect(() => {
    if (!serviceId) { setHidden([]); return; }
    const c = new AbortController();
    api.hidden(serviceId, c.signal).then(v => { if (!c.signal.aborted) setHidden(v); }).catch(() => { if (!c.signal.aborted) setHidden([]); });
    return () => c.abort();
  }, [api, serviceId, reload]);

  async function send() {
    if (!active) return; setBusy(true); setError(""); setMessage("");
    try {
      if (active.kind === "reply") { await api.reply(active.id, text.trim()); setMessage(t("Đã gửi phản hồi.")); }
      else { await api.report(active.id, text.trim()); setMessage(t("Đã gửi báo cáo cho quản trị viên.")); }
      setActive(null); setText(""); setReload(v => v + 1);
    } catch (e) { setError(e instanceof Error ? e.message : t("Không gửi được.")); }
    finally { setBusy(false); }
  }

  return <div className="space-y-5">
    <header><h1 className="page-title">{t("Đánh giá dịch vụ")}</h1>
      <p className="mt-2 text-sm text-slate-500">{t("Xem đánh giá của cư dân, phản hồi công khai hoặc báo cáo đánh giá sai sự thật. Bạn không xóa được đánh giá; quản trị viên sẽ xem xét báo cáo.")}</p></header>
    {error && <p role="alert" className="rounded-lg bg-rose-50 p-3 text-sm text-rose-800">{error}</p>}
    {message && <p role="status" className="rounded-lg bg-emerald-50 p-3 text-sm text-emerald-800">{message}</p>}
    {services.length === 0 && !error && <p className="rounded-2xl border border-slate-200 bg-white p-5 text-sm text-slate-600">{t("Bạn chưa có dịch vụ nào đang công khai.")}</p>}
    {services.length > 0 && <label className="block max-w-md text-sm font-semibold">{t("Dịch vụ")}
      <select className={inputClass} value={serviceId} onChange={e => { setServiceId(e.target.value); setActive(null); }}>{services.map(s => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>}
    {data && <div className="rounded-2xl border border-slate-200 bg-white p-5">
      <p className="text-sm text-slate-600">{t("{0} đánh giá", data.summary.count)}{data.summary.average !== null && <> · <Stars value={data.summary.average} /> {data.summary.average.toFixed(1)}</>}</p>
      {data.items.length === 0 && <p className="mt-3 text-sm text-slate-600">{t("Chưa có đánh giá nào.")}</p>}
      <ul className="mt-3 space-y-4">{data.items.map(r => <li key={r.id} className="rounded-xl border border-slate-200 p-4 text-sm">
        <div className="flex justify-between gap-2"><span className="font-semibold">{r.reviewerName}</span><span className="text-xs text-slate-500">{new Date(r.createdAt).toLocaleDateString(locale)}</span></div>
        <Stars value={r.rating} />
        {r.comment && <p className="mt-1 whitespace-pre-wrap break-words">{r.comment}</p>}
        <ReviewImages ids={r.imageIds} />
        {r.replyText && <p className="mt-2 rounded-lg bg-slate-50 p-2"><span className="font-semibold">{t("Phản hồi của bạn: ")}</span>{r.replyText}</p>}
        {active?.id === r.id ? <div className="mt-3">
          <label className="text-sm font-semibold">{active.kind === "reply" ? t("Nội dung phản hồi (tối đa 500 ký tự)") : t("Lý do báo cáo (tối đa 300 ký tự)")}
            <textarea className={inputClass} rows={3} maxLength={active.kind === "reply" ? 500 : 300} value={text} onChange={e => setText(e.target.value)} /></label>
          <div className="mt-2 flex gap-2"><button className={primary} disabled={busy || !text.trim()} onClick={() => void send()}>{t("Gửi")}</button><button className={secondary} onClick={() => setActive(null)}>{t("Hủy")}</button></div>
        </div> : <div className="mt-3 flex gap-2">
          <button className={secondary} onClick={() => { setActive({ id: r.id, kind: "reply" }); setText(r.replyText ?? ""); }}>{r.replyText ? t("Sửa phản hồi") : t("Phản hồi")}</button>
          <button className={secondary} onClick={() => { setActive({ id: r.id, kind: "report" }); setText(""); }}>{t("Báo cáo đánh giá")}</button>
        </div>}
      </li>)}</ul>
    </div>}
    {data && hidden.length > 0 && <div className="rounded-2xl border border-amber-200 bg-amber-50/50 p-5">
      <h2 className="font-bold">{t("Đánh giá đã bị quản trị viên ẩn")}</h2>
      <p className="mt-1 text-sm text-slate-600">{t("Những đánh giá này không còn hiện với cư dân và không tính vào điểm trung bình. Bạn không phản hồi hay báo cáo thêm được.")}</p>
      <ul className="mt-3 space-y-3">{hidden.map(h => <li key={h.review.id} className="rounded-xl border border-amber-200 bg-white p-4 text-sm">
        <div className="flex justify-between gap-2"><span className="font-semibold">{h.review.reviewerName}</span><span className="text-xs text-slate-500">{new Date(h.review.createdAt).toLocaleDateString(locale)}</span></div>
        <Stars value={h.review.rating} />
        {h.review.comment && <p className="mt-1 whitespace-pre-wrap break-words">{h.review.comment}</p>}
        <ReviewImages ids={h.review.imageIds} />
        <p className="mt-2 rounded-lg bg-amber-50 p-2"><span className="font-semibold">{t("Lý do ẩn: ")}</span>{h.reason ?? t("Không có ghi chú.")}</p>
      </li>)}</ul>
    </div>}
  </div>;
}
