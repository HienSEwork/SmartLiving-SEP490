import { useEffect, useMemo, useState } from "react";
import { useAuth } from "../../../auth";
import { t, locale } from "../../../../shared/i18n/language";
import { serviceReviewApi } from "../../data/serviceReviewApi";
import type { AdminReview, ReportStatus, ReviewReport, ReviewStatus } from "../../domain/serviceReview";
import { Stars } from "../widgets/Stars";
import { ReviewImages } from "../widgets/ReviewImages";

const primary = "rounded-lg bg-blue-600 px-3 py-2 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50";
const secondary = "rounded-lg border border-slate-300 bg-white px-3 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50";
const STATUS_LABEL: Record<ReviewStatus, string> = { Visible: "Đang hiện", Hidden: "Đã bị ẩn", Withdrawn: "Cư dân đã rút" };
const TABS: Array<[ReportStatus | "All", string]> = [["All", "Tất cả đánh giá"], ["Open", "Chờ xử lý"], ["Upheld", "Đã ẩn đánh giá"], ["Dismissed", "Đã giữ đánh giá"]];

/** FE-18: the administrator decides reviews reported by providers: hide the review or keep it, with a note that stays on record. */
export function ReviewReportsPage() {
  const { authFetch } = useAuth();
  const api = useMemo(() => serviceReviewApi(authFetch), [authFetch]);
  const [status, setStatus] = useState<ReportStatus | "All">("Open");
  const [all, setAll] = useState<AdminReview[] | null>(null);
  const [reviewStatus, setReviewStatus] = useState<ReviewStatus | "">("");
  const [items, setItems] = useState<ReviewReport[] | null>(null);
  const [error, setError] = useState("");
  const [message, setMessage] = useState("");
  const [reload, setReload] = useState(0);
  const [openId, setOpenId] = useState<string | null>(null);
  const [note, setNote] = useState("");
  const [busy, setBusy] = useState(false);

  useEffect(() => {
    if (status !== "All") return;
    const c = new AbortController(); setAll(null); setError("");
    api.all(reviewStatus, c.signal).then(v => { if (!c.signal.aborted) setAll(v); })
      .catch(e => { if (!c.signal.aborted) setError(e instanceof Error ? e.message : t("Chưa tải được đánh giá.")); });
    return () => c.abort();
  }, [api, status, reviewStatus]);

  useEffect(() => {
    if (status === "All") return;
    const c = new AbortController(); setItems(null); setError("");
    api.reports(status, c.signal).then(v => { if (!c.signal.aborted) setItems(v); })
      .catch(e => { if (!c.signal.aborted) setError(e instanceof Error ? e.message : t("Chưa tải được báo cáo.")); });
    return () => c.abort();
  }, [api, status, reload]);

  async function decide(id: string, hide: boolean) {
    setBusy(true); setError(""); setMessage("");
    try { await api.resolve(id, hide, note.trim()); setMessage(hide ? t("Đã ẩn đánh giá.") : t("Đã giữ đánh giá.")); setOpenId(null); setNote(""); setReload(v => v + 1); }
    catch (e) { setError(e instanceof Error ? e.message : t("Không xử lý được báo cáo.")); }
    finally { setBusy(false); }
  }

  return <div className="space-y-5">
    <header><h1 className="page-title">{t("Quản lý đánh giá")}</h1>
      <p className="mt-2 text-sm text-slate-500">{t("Xem mọi đánh giá và xử lý báo cáo của nhà cung cấp về đánh giá sai sự thật hoặc xúc phạm. Ghi chú xử lý là bắt buộc và được lưu lại.")}</p></header>
    <div className="flex flex-wrap gap-2">{TABS.map(([value, label]) =>
      <button key={value} aria-pressed={status === value} onClick={() => { setStatus(value); setOpenId(null); setMessage(""); }} className={status === value ? primary : secondary}>{t(label)}</button>)}</div>
    {error && <p role="alert" className="rounded-lg bg-rose-50 p-3 text-sm text-rose-800">{error}</p>}
    {message && <p role="status" className="rounded-lg bg-emerald-50 p-3 text-sm text-emerald-800">{message}</p>}
    {status === "All" && <>
      <label className="block max-w-xs text-sm font-semibold">{t("Trạng thái đánh giá")}
        <select className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm" value={reviewStatus} onChange={e => setReviewStatus(e.target.value as ReviewStatus | "")}>
          <option value="">{t("Tất cả")}</option>{(Object.keys(STATUS_LABEL) as ReviewStatus[]).map(s => <option key={s} value={s}>{t(STATUS_LABEL[s])}</option>)}</select></label>
      {!all && !error && <p role="status" className="text-sm">{t("Đang tải…")}</p>}
      {all?.length === 0 && <p className="rounded-2xl border border-slate-200 bg-white p-5 text-sm text-slate-600">{t("Chưa có đánh giá nào.")}</p>}
      <ul className="space-y-4">{all?.map(r => <li key={r.id} className="rounded-2xl border border-slate-200 bg-white p-5 text-sm">
        <div className="flex flex-wrap justify-between gap-2"><span className="font-bold">{r.serviceName}</span><span className="text-xs text-slate-500">{new Date(r.createdAt).toLocaleDateString(locale)}</span></div>
        <p className="mt-1 text-xs text-slate-500">{r.reviewerName} · {t(STATUS_LABEL[r.status])}{r.reportCount > 0 && <> · {t("{0} lần bị báo cáo", r.reportCount)}</>}</p>
        <div className="mt-2 rounded-xl bg-slate-50 p-3"><Stars value={r.rating} />{r.comment && <p className="mt-1 whitespace-pre-wrap break-words">{r.comment}</p>}
          <ReviewImages ids={r.imageIds} />
          {r.replyText && <p className="mt-2 text-slate-600"><span className="font-semibold">{t("Phản hồi: ")}</span>{r.replyText}</p>}</div>
      </li>)}</ul>
    </>}
    {status !== "All" && !items && !error && <p role="status" className="text-sm">{t("Đang tải…")}</p>}
    {status !== "All" && items?.length === 0 && <p className="rounded-2xl border border-slate-200 bg-white p-5 text-sm text-slate-600">{t("Không có báo cáo nào.")}</p>}
    {status !== "All" && <ul className="space-y-4">{items?.map(r => <li key={r.id} className="rounded-2xl border border-slate-200 bg-white p-5 text-sm">
      <div className="flex flex-wrap justify-between gap-2"><span className="font-bold">{r.serviceName}</span><span className="text-xs text-slate-500">{new Date(r.createdAt).toLocaleDateString(locale)}</span></div>
      <div className="mt-2 rounded-xl bg-slate-50 p-3"><Stars value={r.rating} />{r.comment && <p className="mt-1 whitespace-pre-wrap break-words">{r.comment}</p>}
        <ReviewImages ids={r.imageIds} />
        {r.replyText && <p className="mt-2 text-slate-600"><span className="font-semibold">{t("Phản hồi: ")}</span>{r.replyText}</p>}</div>
      <p className="mt-3"><span className="font-semibold">{t("Lý do báo cáo: ")}</span>{r.reason}</p>
      {r.status !== "Open" && <p className="mt-2 text-slate-600"><span className="font-semibold">{t("Ghi chú xử lý: ")}</span>{r.resolveNote}</p>}
      {r.status === "Open" && (openId === r.id ? <div className="mt-3">
        <label className="font-semibold">{t("Ghi chú xử lý (bắt buộc, tối đa 300 ký tự)")}
          <textarea className="mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2" rows={2} maxLength={300} value={note} onChange={e => setNote(e.target.value)} /></label>
        <div className="mt-2 flex flex-wrap gap-2">
          <button className={primary} disabled={busy || !note.trim()} onClick={() => void decide(r.id, true)}>{t("Ẩn đánh giá")}</button>
          <button className={secondary} disabled={busy || !note.trim()} onClick={() => void decide(r.id, false)}>{t("Giữ đánh giá")}</button>
          <button className={secondary} onClick={() => setOpenId(null)}>{t("Hủy")}</button></div>
      </div> : <button className={`${secondary} mt-3`} onClick={() => { setOpenId(r.id); setNote(""); }}>{t("Xử lý")}</button>)}
    </li>)}</ul>}
  </div>;
}
