import { useEffect, useMemo, useState } from "react";
import { t } from "../../../../shared/i18n/language";
import { useAuth } from "../../../auth";
import { createBusinessProfileApi } from "../../data/businessProfileApi";
import { photosComplete, type ProviderPhoto } from "../../domain/businessProfile";
import { ProviderPhotoGallery } from "./ProviderPhotoGallery";

/** Photos of a provider for the administrator, who compares them with the address and map before approving. */
export function ProviderReviewPhotos({ providerId, version }: { providerId: string; version?: string }) {
  const { authFetch } = useAuth();
  const api = useMemo(() => createBusinessProfileApi(authFetch), [authFetch]);
  const [photos, setPhotos] = useState<ProviderPhoto[] | null>(null);
  const [failed, setFailed] = useState(false);
  useEffect(() => {
    const controller = new AbortController(); setPhotos(null); setFailed(false);
    api.photosOf(providerId, controller.signal).then(value => { if (!controller.signal.aborted) setPhotos(value); })
      .catch(() => { if (!controller.signal.aborted) setFailed(true); });
    return () => controller.abort();
  }, [api, providerId, version]);
  if (failed) return <p role="alert" className="mt-3 text-sm text-rose-700">{t("Không mở được ảnh.")}</p>;
  if (photos === null) return <p className="mt-3 text-xs text-slate-500">{t("Đang tải ảnh cửa hàng…")}</p>;
  return <div className="mt-3">
    <p className="text-xs font-medium text-slate-500">{t("Ảnh cửa hàng (bấm vào ảnh để xem lớn)")}</p>
    {photos.length > 0 && <div className="mt-2"><ProviderPhotoGallery photos={photos} loadUrl={api.photoUrl} /></div>}
    {!photosComplete(photos) && <p className="mt-2 text-sm text-amber-700">{photos.length === 0 ? t("Nhà cung cấp này chưa có ảnh nào.") : t("Chưa đủ ảnh: cần ít nhất 1 ảnh mặt tiền và 2 ảnh cận cảnh.")}</p>}
  </div>;
}
