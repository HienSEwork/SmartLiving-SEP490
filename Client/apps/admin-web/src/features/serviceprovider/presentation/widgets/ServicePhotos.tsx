import { useEffect, useState } from "react";
import { t } from "../../../../shared/i18n/language";
import { ProviderPhotoGallery } from "./ProviderPhotoGallery";

/** Read-only photos of one service, for its detail. */
export function ServicePhotos({ serviceId, api }: {
  serviceId: string;
  api: { photosOf: (id: string, signal?: AbortSignal) => Promise<string[]>; photoUrl: (id: string, signal?: AbortSignal) => Promise<string> };
}) {
  const [ids, setIds] = useState<string[] | null>(null);
  const [failed, setFailed] = useState(false);
  useEffect(() => {
    const controller = new AbortController(); setIds(null); setFailed(false);
    api.photosOf(serviceId, controller.signal).then(v => { if (!controller.signal.aborted) setIds(v); }).catch(() => { if (!controller.signal.aborted) setFailed(true); });
    return () => controller.abort();
  }, [api, serviceId]);
  return <div className="mt-4"><p className="mb-2 text-sm text-slate-500">{t("Ảnh của dịch vụ")}</p>
    {failed ? <p className="text-sm text-rose-700">{t("Không tải được ảnh.")}</p> : ids === null ? <p className="text-sm text-slate-500">{t("Đang tải ảnh…")}</p>
      : ids.length === 0 ? <p className="text-sm text-amber-700">{t("Dịch vụ này chưa có ảnh riêng.")}</p>
      : <ProviderPhotoGallery photos={ids.map(id => ({ id, kind: "Service" }))} loadUrl={api.photoUrl} />}
  </div>;
}
