import { useEffect, useMemo, useState } from "react";
import { useAuth } from "../../../auth";
import { t } from "../../../../shared/i18n/language";
import { serviceReviewApi } from "../../data/serviceReviewApi";

/** Photos of a review as small thumbnails; a click opens the photo larger in a new tab. */
export function ReviewImages({ ids }: { ids: string[] }) {
  const { authFetch } = useAuth();
  const api = useMemo(() => serviceReviewApi(authFetch), [authFetch]);
  const [urls, setUrls] = useState<Array<string | null>>([]);
  const key = ids.join(",");
  useEffect(() => {
    const controller = new AbortController(); const made: string[] = [];
    setUrls(ids.map(() => null));
    ids.forEach((id, index) => api.imageUrl(id, controller.signal).then(url => {
      if (controller.signal.aborted) { URL.revokeObjectURL(url); return; }
      made.push(url); setUrls(list => list.map((v, i) => i === index ? url : v));
    }).catch(() => undefined));
    return () => { controller.abort(); made.forEach(URL.revokeObjectURL); };
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [api, key]);
  if (ids.length === 0) return null;
  return <div className="mt-2 flex flex-wrap gap-2">{urls.map((url, i) => url
    ? <a key={ids[i]} href={url} target="_blank" rel="noreferrer"><img src={url} alt={t("Ảnh đánh giá {0}", i + 1)} className="h-20 w-20 rounded-lg object-cover" /></a>
    : <div key={ids[i]} className="h-20 w-20 animate-pulse rounded-lg bg-slate-200" aria-hidden />)}</div>;
}
