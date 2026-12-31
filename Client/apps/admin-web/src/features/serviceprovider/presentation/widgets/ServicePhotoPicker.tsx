import { useState } from "react";
import { t } from "../../../../shared/i18n/language";
import { ProviderPhotoGallery } from "./ProviderPhotoGallery";

export const MAX_SERVICE_PHOTOS = 5;
const MAX_BYTES = 5 * 1024 * 1024;

/** Photos of one service. New files are uploaded at once and join the service when the form is saved. */
export function ServicePhotoPicker({ ids, onChange, upload, loadUrl, onBusy, onError }: {
  ids: string[]; onChange: (ids: string[]) => void;
  upload: (files: File[]) => Promise<string[]>;
  loadUrl: (id: string, signal?: AbortSignal) => Promise<string>;
  onBusy: (busy: boolean) => void; onError: (message: string) => void;
}) {
  const [busy, setBusy] = useState(false);
  const [inputKey, setInputKey] = useState(0);
  const left = MAX_SERVICE_PHOTOS - ids.length;

  async function choose(files: File[]) {
    setInputKey(v => v + 1);
    if (files.length === 0) return;
    if (files.length > left) { onError(t("Mỗi dịch vụ có tối đa {0} ảnh. Bạn chỉ thêm được {1} ảnh nữa.", MAX_SERVICE_PHOTOS, left)); return; }
    if (files.some(f => f.size > MAX_BYTES)) { onError(t("Mỗi ảnh không được quá 5 MB.")); return; }
    setBusy(true); onBusy(true); onError("");
    try { onChange([...ids, ...await upload(files)]); }
    catch (e) { onError(e instanceof Error ? e.message : t("Không tải được ảnh.")); }
    finally { setBusy(false); onBusy(false); }
  }

  return <section aria-label={t("Ảnh của dịch vụ")} className="rounded-xl border border-slate-200 p-4">
    <h3 className="text-sm font-semibold text-slate-900">{t("Ảnh của dịch vụ này")} * <span className={ids.length > 0 ? "text-emerald-700" : "text-amber-700"}>({ids.length}/{MAX_SERVICE_PHOTOS})</span></h3>
    <p className="mt-1 text-xs text-slate-500">{t("Chụp đúng dịch vụ bạn đang đăng, ví dụ máy giặt, món ăn hoặc bảng giá. Mỗi dịch vụ có ảnh riêng, khác với ảnh cửa hàng trong hồ sơ nhà cung cấp. Cần ít nhất 1 ảnh để gửi duyệt.")}</p>
    {ids.length > 0 && <ul className="mt-3 flex flex-wrap gap-3">{ids.map(id => <li key={id} className="text-center">
      <ProviderPhotoGallery photos={[{ id, kind: "Service" }]} loadUrl={loadUrl} />
      <button type="button" disabled={busy} onClick={() => onChange(ids.filter(x => x !== id))} className="mt-1 text-xs font-semibold text-rose-700 hover:underline">{t("Bỏ ảnh")}</button>
    </li>)}</ul>}
    {left > 0 && <label className="mt-3 block text-sm font-medium text-slate-700">{ids.length > 0 ? t("Thêm ảnh") : t("Chọn ảnh")}
      <input key={inputKey} type="file" accept="image/jpeg,image/png,image/webp" multiple disabled={busy} onChange={e => void choose(Array.from(e.target.files ?? []))} className="mt-1 block w-full text-sm font-normal" /></label>}
    {busy && <p role="status" className="mt-2 text-xs text-slate-500">{t("Đang tải ảnh…")}</p>}
  </section>;
}
