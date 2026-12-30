import { useEffect, useState } from "react";
import { t } from "../../../../shared/i18n/language";

const KIND_LABEL = { Storefront: "Mặt tiền", Closeup: "Cận cảnh", Service: "Ảnh dịch vụ" } as const;

/** Photos of a business as thumbnails, shop front first; a click opens the photo larger in a new tab. */
export function ProviderPhotoGallery({ photos, loadUrl }: {
  photos: Array<{ id: string; kind: string }>;
  loadUrl: (id: string, signal: AbortSignal) => Promise<string>;
}) {
  const [urls, setUrls] = useState<Array<string | null>>([]);
  const key = photos.map(p => p.id).join(",");
  useEffect(() => {
    const controller = new AbortController(); const made: string[] = [];
    setUrls(photos.map(() => null));
    photos.forEach((photo, index) => loadUrl(photo.id, controller.signal).then(url => {
      if (controller.signal.aborted) { URL.revokeObjectURL(url); return; }
      made.push(url); setUrls(list => list.map((v, i) => i === index ? url : v));
    }).catch(() => undefined));
    return () => { controller.abort(); made.forEach(URL.revokeObjectURL); };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [key]);
  if (photos.length === 0) return null;
  return <ul className="flex flex-wrap gap-2">{photos.map((photo, i) => <li key={photo.id} className="text-center text-xs text-slate-500">
    {urls[i] ? <a href={urls[i]!} target="_blank" rel="noreferrer"><img src={urls[i]!} alt={t(KIND_LABEL[photo.kind as keyof typeof KIND_LABEL] ?? "Ảnh")} className="h-24 w-24 rounded-lg object-cover" /></a>
      : <div className="h-24 w-24 animate-pulse rounded-lg bg-slate-200" aria-hidden />}
    <span className="mt-1 block">{t(KIND_LABEL[photo.kind as keyof typeof KIND_LABEL] ?? "Ảnh")}</span></li>)}</ul>;
}
