import { useEffect, useMemo, useState, type FormEvent } from "react";
import { useAuth } from "../../../auth";
import { t, locale } from "../../../../shared/i18n/language";
import { serviceReviewApi } from "../../data/serviceReviewApi";
import type { ServiceReview, ServiceReviewList } from "../../domain/serviceReview";
import { Stars } from "./Stars";
import { ReviewImages } from "./ReviewImages";

const MAX_PHOTOS = 3;
const MAX_PHOTO_BYTES = 5 * 1024 * 1024;

const primary = "rounded-xl bg-brand-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-brand-700 disabled:opacity-50";
const inputClass = "w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm outline-none focus:border-brand-500 focus:ring-2 focus:ring-brand-600/15";
const day = (iso: string) => new Date(iso).toLocaleDateString(locale);

/**
 * FE-18: ratings and comments of a service. A resident (canReview) can rate it after calling or copying the number on this page; the server checks that contact, so this form only explains the rule.
 */
export function ServiceReviewsPanel({ serviceId, canReview }: { serviceId: string; canReview: boolean }) {
  const { authFetch } = useAuth();
  const api = useMemo(() => serviceReviewApi(authFetch), [authFetch]);
  const [data, setData] = useState<ServiceReviewList | null>(null);
  const [error, setError] = useState("");
  const [rating, setRating] = useState(5);
  const [comment, setComment] = useState("");
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState("");
  const [reload, setReload] = useState(0);
  const [photos, setPhotos] = useState<File[]>([]);
  const [fileKey, setFileKey] = useState(0);
  const [mine, setMine] = useState<ServiceReview | null>(null);

  useEffect(() => {
    const controller = new AbortController(); setData(null); setError("");
    api.list(serviceId, controller.signal).then(v => { if (!controller.signal.aborted) setData(v); })
      .catch(e => { if (!controller.signal.aborted) setError(e instanceof Error ? e.message : t("Chưa tải được đánh giá.")); });
    return () => controller.abort();
  }, [api, serviceId, reload]);

  // The resident's own review fills the form, so sending again is an edit.
  useEffect(() => {
    if (!canReview) return;
    const controller = new AbortController();
    api.mine(serviceId, controller.signal).then(v => {
      if (controller.signal.aborted) return;
      setMine(v); if (v) { setRating(v.rating); setComment(v.comment ?? ""); }
    }).catch(() => undefined);
    return () => controller.abort();
  }, [api, serviceId, canReview, reload]);

  async function withdraw() {
    if (!window.confirm(t("Rút lại đánh giá của bạn? Đánh giá sẽ không còn hiện với mọi người."))) return;
    setBusy(true); setError(""); setMessage("");
    try {
      await api.withdraw(serviceId);
      setMessage(t("Đã rút lại đánh giá.")); setMine(null); setRating(5); setComment(""); setPhotos([]); setFileKey(v => v + 1); setReload(v => v + 1);
    }
    catch (e) { setError(e instanceof Error ? e.message : t("Không rút được đánh giá.")); }
    finally { setBusy(false); }
  }

  async function submit(event: FormEvent) {
    event.preventDefault(); setBusy(true); setError(""); setMessage("");
    try {
      await api.submit(serviceId, rating, comment);
      if (photos.length > 0) await api.uploadImages(serviceId, photos);
      setMessage(t("Đã lưu đánh giá của bạn.")); setPhotos([]); setFileKey(v => v + 1); setReload(v => v + 1);
    }
    catch (e) { setError(e instanceof Error ? e.message : t("Không gửi được đánh giá.")); }
    finally { setBusy(false); }
  }

  return <section className="mt-6 border-t border-slate-200 pt-4" aria-label={t("Đánh giá dịch vụ")}>
    <div className="flex items-baseline justify-between gap-2">
      <h3 className="font-bold">{t("Đánh giá")}</h3>
      {data && <span className="text-xs text-slate-500">
        {data.summary.average !== null ? <><Stars value={data.summary.average} /> {data.summary.average.toFixed(1)} · </> : null}
        {t("{0} đánh giá", data.summary.count)}
      </span>}
    </div>
    {data && data.summary.average === null && <p className="mt-1 text-xs text-slate-500">{t("Điểm trung bình hiện khi có từ 3 đánh giá.")}</p>}
    {error && <p role="alert" className="mt-3 rounded-xl bg-amber-50 p-3 text-sm text-amber-900">{error}</p>}
    {message && <p role="status" className="mt-3 text-sm text-brand-700">{message}</p>}
    {!data && !error && <p role="status" className="mt-3 text-sm">{t("Đang tải đánh giá…")}</p>}
    {data && data.items.length === 0 && <p className="mt-3 text-sm text-slate-600">{t("Chưa có đánh giá nào.")}</p>}
    <ul className="mt-3 space-y-3">{data?.items.map(r => <li key={r.id} className="rounded-xl bg-slate-50 p-3 text-sm">
      <div className="flex items-center justify-between gap-2"><span className="font-semibold">{r.reviewerName}</span><span className="text-xs text-slate-500">{day(r.createdAt)}</span></div>
      <Stars value={r.rating} />
      {r.comment && <p className="mt-1 whitespace-pre-wrap break-words">{r.comment}</p>}
      <ReviewImages ids={r.imageIds} />
      {r.replyText && <p className="mt-2 rounded-lg bg-white p-2 text-slate-700"><span className="font-semibold">{t("Nhà cung cấp phản hồi: ")}</span>{r.replyText}</p>}
    </li>)}</ul>
    {canReview && <form onSubmit={submit} className="mt-4 space-y-3 rounded-xl border border-slate-200 p-3">
      {mine && <p className="rounded-lg bg-brand-50 p-2 text-xs text-brand-700">{mine.status === "Hidden" ? t("Đánh giá của bạn đã bị quản trị viên ẩn.") : t("Bạn đã đánh giá dịch vụ này. Sửa nội dung bên dưới rồi gửi lại để cập nhật.")}</p>}
      <p className="text-xs text-slate-500">{t("Bạn cần bấm Gọi hoặc Sao chép số điện thoại của nhà cung cấp trên trang này, rồi đợi một lúc trước khi đánh giá. Gửi lại sẽ cập nhật đánh giá cũ.")}</p>
      <div className="flex items-center gap-1" role="radiogroup" aria-label={t("Số sao")}>{[1, 2, 3, 4, 5].map(n =>
        <button key={n} type="button" role="radio" aria-checked={rating === n} aria-label={t("{0} sao", n)} onClick={() => setRating(n)}
          className={`text-2xl leading-none ${n <= rating ? "text-amber-500" : "text-slate-300"}`}>★</button>)}</div>
      <label className="block text-sm font-semibold">{t("Nhận xét (không ghi số điện thoại hoặc đường dẫn)")}
        <textarea className={`${inputClass} mt-1`} rows={3} maxLength={1000} value={comment} onChange={e => setComment(e.target.value)} /></label>
      <div className="text-sm font-semibold">{t("Ảnh (tối đa 3, mỗi ảnh 5 MB)")}
        <input key={fileKey} type="file" accept="image/jpeg,image/png,image/webp" multiple className="mt-1 block w-full text-sm font-normal"
          onChange={e => {
            const chosen = Array.from(e.target.files ?? []);
            if (chosen.length > MAX_PHOTOS || chosen.some(f => f.size > MAX_PHOTO_BYTES)) {
              setError(t("Chọn tối đa 3 ảnh, mỗi ảnh không quá 5 MB.")); setPhotos([]); setFileKey(v => v + 1); return;
            }
            setError(""); setPhotos(chosen);
          }} />
        <span className="mt-1 block text-xs font-normal text-slate-500">{t("Chọn ảnh mới sẽ thay các ảnh đã gửi trước đó.")}</span>
      </div>
      <div className="flex flex-wrap gap-2">
        <button className={primary} disabled={busy || mine?.status === "Hidden"}>{busy ? t("Đang gửi…") : mine ? t("Cập nhật đánh giá") : t("Gửi đánh giá")}</button>
        {mine && mine.status !== "Hidden" && <button type="button" onClick={() => void withdraw()} disabled={busy}
          className="rounded-xl border border-red-300 px-4 py-2 text-sm font-semibold text-red-700 transition hover:bg-red-50 disabled:opacity-50">{t("Rút lại đánh giá")}</button>}
      </div>
    </form>}
  </section>;
}
