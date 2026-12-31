import { useEffect, useState } from "react";
import { PHOTO_RULES, photosComplete, type ProviderPhoto, type ProviderPhotoKind } from "../../domain/businessProfile";
import { t } from "../../../../shared/i18n/language";
import { ProviderPhotoGallery } from "./ProviderPhotoGallery";

const MAX_BYTES = 5 * 1024 * 1024;
const SECTIONS: Array<{ kind: ProviderPhotoKind; title: string; hint: string }> = [
  { kind: "Storefront", title: t("Ảnh mặt tiền"), hint: t("Chụp toàn cảnh cửa hàng, thấy rõ bảng hiệu và số nhà để cư dân nhận ra từ ngoài đường.") },
  { kind: "Closeup", title: t("Ảnh cận cảnh"), hint: t("Chụp gần biển hiệu, quầy hàng hoặc sản phẩm. Ảnh cận giúp quản trị viên xác nhận cửa hàng có thật và giúp cư dân dễ tìm đúng chỗ.") },
];

/** Photos a station must send before it is submitted for review: 1 to 2 shop-front photos and 2 to 4 close-ups. */
export function ProviderPhotoUploader({ api, editable, onComplete }: {
  api: { photos: (signal?: AbortSignal) => Promise<ProviderPhoto[]>; uploadPhotos: (kind: ProviderPhotoKind, files: File[]) => Promise<ProviderPhoto[]>; photoUrl: (id: string, signal?: AbortSignal) => Promise<string> };
  editable: boolean; onComplete: (complete: boolean) => void;
}) {
  const [photos, setPhotos] = useState<ProviderPhoto[]>([]);
  const [busy, setBusy] = useState<ProviderPhotoKind | null>(null);
  const [error, setError] = useState("");
  const [inputKey, setInputKey] = useState(0);
  useEffect(() => {
    const controller = new AbortController();
    api.photos(controller.signal).then(value => { if (!controller.signal.aborted) { setPhotos(value); onComplete(photosComplete(value)); } })
      .catch(() => undefined);
    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [api]);

  async function choose(kind: ProviderPhotoKind, files: File[]) {
    setError(""); setInputKey(v => v + 1);
    if (files.length === 0) return;
    const { min, max } = PHOTO_RULES[kind];
    if (files.length > max || files.some(f => f.size > MAX_BYTES)) { setError(t("Chọn tối đa {0} ảnh cho mục này, mỗi ảnh không quá 5 MB.", max)); return; }
    if (files.length < min) { setError(t("Mục này cần ít nhất {0} ảnh. Hãy chọn đủ {0} ảnh một lần.", min)); return; }
    setBusy(kind);
    try { const value = await api.uploadPhotos(kind, files); setPhotos(value); onComplete(photosComplete(value)); }
    catch (e) { setError(e instanceof Error ? e.message : t("Không tải được ảnh.")); }
    finally { setBusy(null); }
  }

  return <section className="rounded-2xl border border-slate-200 bg-white p-5 sm:p-6" aria-label={t("Ảnh cửa hàng")}>
    <h2 className="text-base font-semibold text-slate-900">{t("Ảnh cửa hàng (bắt buộc)")}</h2>
    <p className="mt-1 text-sm text-slate-500">{t("Ảnh này chứng minh cửa hàng của bạn có thật: quản trị viên xem để duyệt hồ sơ, cư dân xem để nhận ra cửa hàng. Cần ít nhất 1 ảnh mặt tiền và 2 ảnh cận cảnh. Ảnh của từng dịch vụ thì đăng riêng khi bạn tạo dịch vụ.")}</p>
    {error && <p role="alert" className="mt-3 rounded-lg bg-rose-50 p-3 text-sm text-rose-700">{error}</p>}
    <div className="mt-4 grid gap-5 sm:grid-cols-2">{SECTIONS.map(({ kind, title, hint }) => {
      const mine = photos.filter(p => p.kind === kind); const { min, max } = PHOTO_RULES[kind];
      return <div key={kind}>
        <h3 className="text-sm font-semibold text-slate-800">{title} <span className={mine.length >= min ? "text-emerald-700" : "text-amber-700"}>{t("({0}/{1} tối thiểu, tối đa {2})", mine.length, min, max)}</span></h3>
        <p className="mt-1 text-xs text-slate-500">{hint}</p>
        <div className="mt-3"><ProviderPhotoGallery photos={mine} loadUrl={(id, signal) => api.photoUrl(id, signal)} /></div>
        {editable && <label className="mt-3 block text-sm font-medium text-slate-700">{mine.length > 0 ? t("Chọn ảnh mới (thay ảnh cũ)") : t("Chọn ảnh")}
          <input key={inputKey} type="file" accept="image/jpeg,image/png,image/webp" multiple disabled={busy !== null}
            onChange={e => void choose(kind, Array.from(e.target.files ?? []))} className="mt-1 block w-full text-sm font-normal" /></label>}
        {busy === kind && <p role="status" className="mt-2 text-xs text-slate-500">{t("Đang tải ảnh…")}</p>}
      </div>;
    })}</div>
  </section>;
}
