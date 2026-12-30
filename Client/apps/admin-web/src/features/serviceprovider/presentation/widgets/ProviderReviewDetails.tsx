import { useEffect, useMemo, useState } from "react";
import { t } from "../../../../shared/i18n/language";
import { useAuth } from "../../../auth";
import { createBusinessProfileApi } from "../../data/businessProfileApi";
import { photosComplete, type BusinessProfile, type ProviderPhoto } from "../../domain/businessProfile";
import { ProviderPhotoGallery } from "./ProviderPhotoGallery";

/** Everything an administrator needs to decide on a station: contact, hours, map pin and the photos of the shop. */
export function ProviderReviewDetails({ providerId }: { providerId: string }) {
  const { authFetch } = useAuth();
  const api = useMemo(() => createBusinessProfileApi(authFetch), [authFetch]);
  const [profile, setProfile] = useState<BusinessProfile | null>(null);
  const [photos, setPhotos] = useState<ProviderPhoto[]>([]);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);
  useEffect(() => {
    const controller = new AbortController(); setLoading(true); setError("");
    Promise.all([api.management(controller.signal), api.photosOf(providerId, controller.signal)])
      .then(([all, own]) => { if (controller.signal.aborted) return; setProfile(all.find(p => p.id === providerId) ?? null); setPhotos(own); })
      .catch(e => { if (!controller.signal.aborted) setError(e instanceof Error ? e.message : t("Không tải được hồ sơ.")); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, providerId]);
  if (loading) return <p className="mt-3 text-sm text-slate-500">{t("Đang tải hồ sơ…")}</p>;
  if (error || !profile) return <p role="alert" className="mt-3 text-sm text-rose-700">{error || t("Không tìm thấy hồ sơ.")}</p>;
  return <div className="mt-3 rounded-xl bg-slate-50 p-4">
    <dl className="grid gap-3 text-sm sm:grid-cols-2">
      {[[t("Điện thoại"), profile.phone], [t("Giờ hoạt động"), profile.operatingHours || t("Chưa bổ sung")], [t("Địa chỉ"), profile.address], [t("Mô tả"), profile.description || t("Chưa bổ sung")]]
        .map(([label, value]) => <div key={label}><dt className="text-xs font-medium text-slate-500">{label}</dt><dd className="mt-0.5 whitespace-pre-wrap break-words text-slate-900">{value}</dd></div>)}
      <div><dt className="text-xs font-medium text-slate-500">{t("Vị trí")}</dt><dd className="mt-0.5">{profile.latitude !== null
        ? <a href={`https://www.google.com/maps?q=${profile.latitude},${profile.longitude}`} target="_blank" rel="noreferrer" className="font-semibold text-blue-700 hover:underline">{t("Xem trên bản đồ")}</a> : t("Chưa bổ sung")}</dd></div>
    </dl>
    <p className="mt-4 text-xs font-medium text-slate-500">{t("Ảnh cửa hàng (bấm vào ảnh để xem lớn)")}</p>
    {photos.length > 0 && <div className="mt-2"><ProviderPhotoGallery photos={photos} loadUrl={api.photoUrl} /></div>}
    {!photosComplete(photos) && <p className="mt-2 text-sm text-amber-700">{photos.length === 0 ? t("Trạm này chưa có ảnh nào.") : t("Chưa đủ ảnh: cần ít nhất 1 ảnh mặt tiền và 2 ảnh cận cảnh.")}</p>}
  </div>;
}
