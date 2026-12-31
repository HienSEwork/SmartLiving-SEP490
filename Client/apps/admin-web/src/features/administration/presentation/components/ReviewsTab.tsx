import { ErrorToast } from "../../../../shared/ui/Toaster";
import { useCallback, useEffect, useState, type Dispatch, type SetStateAction } from "react";
import { Building2, Check, ChevronDown, Clock, ExternalLink, FileText, History, Store, X } from "lucide-react";
import { useAuth } from "../../../auth";
import { isExternalLink, userAdminApi } from "../../data/userAdminApi";
import { AUDIT_ACTION_LABEL, DOCUMENT_KIND_LABEL, type AuditLogItem, type PendingReview, type ProviderReviewDetail, type ReviewDocument } from "../../domain/user-admin";
import { ConfirmDialog, EmptyState, ErrorBanner, fieldClass, formatDateTime } from "./AdminUi";
import { ProviderReviewPhotos } from "../../../serviceprovider";
import { Link } from "react-router-dom";
import { t } from "../../../../shared/i18n/language";

const KIND_LABEL = { minihouse: t("Nhà trọ"), provider: t("Nhà cung cấp dịch vụ") } as const;
type KindFilter = "all" | PendingReview["kind"];
type Loaded<T> = T | "loading" | { error: string };

/** UC-95 Review Property and Provider Verification: approve or reject what is waiting, oldest first. */
export function ReviewsTab({ onDone, onCount }: { onDone: (message: string) => void; onCount: (count: number) => void }) {
  const { getAccessToken } = useAuth();
  const [items, setItems] = useState<PendingReview[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>();
  const [openDocs, setOpenDocs] = useState<Record<string, Loaded<ReviewDocument[]>>>({});
  const [openProfiles, setOpenProfiles] = useState<Record<string, Loaded<ProviderReviewDetail>>>({});
  const [openHistory, setOpenHistory] = useState<Record<string, Loaded<AuditLogItem[]>>>({});
  const [kind, setKind] = useState<KindFilter>("all");
  const [fileError, setFileError] = useState<string>();

  const [decision, setDecision] = useState<{ item: PendingReview; approved: boolean } | null>(null);
  const [reason, setReason] = useState("");
  const [busy, setBusy] = useState(false);
  const [decisionError, setDecisionError] = useState<string>();

  const load = useCallback(async () => {
    setLoading(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      const list = await userAdminApi.listPendingReviews(token);
      setItems(list);
      onCount(list.length);
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, [getAccessToken, onCount]);

  useEffect(() => {
    load();
  }, [load]);

  async function toggle<T>(
    item: PendingReview,
    state: Record<string, Loaded<T>>,
    setState: Dispatch<SetStateAction<Record<string, Loaded<T>>>>,
    fetcher: (token: string) => Promise<T>,
  ) {
    if (state[item.id]) {
      setState(({ [item.id]: _, ...rest }) => rest);
      return;
    }
    setState((s) => ({ ...s, [item.id]: "loading" }));
    try {
      const token = await getAccessToken();
      if (!token) return;
      const data = await fetcher(token);
      setState((s) => ({ ...s, [item.id]: data }));
    } catch (e) {
      setState((s) => ({ ...s, [item.id]: { error: (e as Error).message } }));
    }
  }

  async function openDocument(item: PendingReview, doc: ReviewDocument) {
    setFileError(undefined);
    if (isExternalLink(doc.fileUrl)) {
      window.open(doc.fileUrl, "_blank", "noopener,noreferrer");
      return;
    }
    // Open the tab first (allowed by the click), then load the private file into it.
    const tab = window.open("", "_blank");
    try {
      const token = await getAccessToken();
      if (!token) return;
      const url = await userAdminApi.openMiniHouseDocument(token, item.id, doc.id);
      if (tab) tab.location.href = url;
      else window.location.assign(url);
      window.setTimeout(() => URL.revokeObjectURL(url), 60_000);
    } catch (e) {
      tab?.close();
      setFileError((e as Error).message);
    }
  }

  async function confirm() {
    if (!decision) return;
    setBusy(true);
    setDecisionError(undefined);
    const { item, approved } = decision;
    try {
      const token = await getAccessToken();
      if (!token) return;
      await userAdminApi.review(token, item.kind, item.id, approved, approved ? undefined : reason);
      const rest = items.filter((i) => i.id !== item.id);
      setItems(rest);
      onCount(rest.length);
      setDecision(null);
      onDone(`${approved ? t("Đã duyệt") : t("Đã từ chối")} ${KIND_LABEL[item.kind].toLowerCase()} "${item.name}".`);
    } catch (e) {
      // Another administrator may have decided meanwhile (409) or the file was removed (AC-03): show why and refresh.
      setDecisionError((e as Error).message);
      load();
    } finally {
      setBusy(false);
    }
  }

  if (loading && items.length === 0) {
    return <div className="space-y-3">{[1, 2].map((i) => <div key={i} className="h-24 animate-pulse rounded-2xl bg-white" />)}</div>;
  }

  const shown = items.filter((i) => kind === "all" || i.kind === kind);
  const filters: [KindFilter, string][] = [["all", t("Tất cả")], ["minihouse", t("Duyệt nhà trọ")], ["provider", t("Duyệt nhà cung cấp dịch vụ")]];

  return (
    <div className="space-y-4">
      <div className="flex flex-wrap items-center gap-2" role="group" aria-label={t("Loại hồ sơ")}>
        {filters.map(([value, label]) => (
          <button key={value} type="button" aria-pressed={kind === value} onClick={() => setKind(value)} className={`rounded-full border px-4 py-1.5 text-sm font-semibold ${kind === value ? "border-blue-600 bg-blue-600 text-white" : "border-slate-300 bg-white text-slate-700 hover:bg-slate-50"}`}>
            {label} ({items.filter((i) => value === "all" || i.kind === value).length})
          </button>
        ))}
      </div>
      <p className="text-sm text-slate-500">
        {t("Ở đây chỉ duyệt hồ sơ nhà trọ và hồ sơ nhà cung cấp. Từng dịch vụ được duyệt riêng ở trang")}{" "}
        <Link to="/local-services" className="font-semibold text-blue-700 hover:underline">{t("Dịch vụ địa phương")}</Link>.
      </p>
      {error && <ErrorBanner message={error} onRetry={load} />}
      <ErrorToast message={fileError} />
      {shown.length === 0 && !error ? (
        <div className="rounded-2xl border border-slate-200 bg-white">
          <EmptyState>{t("Không có hồ sơ nào đang chờ duyệt.")}</EmptyState>
        </div>
      ) : (
        <ul className="space-y-3">
          {shown.map((item) => {
            const docs = openDocs[item.id];
            const provider = openProfiles[item.id];
            const history = openHistory[item.id];
            const Icon = item.kind === "minihouse" ? Building2 : Store;
            const late = item.waitingDays >= 3;
            return (
              <li key={`${item.kind}-${item.id}`} className="rounded-2xl border border-slate-200 bg-white p-5">
                <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
                  <div className="flex gap-3.5">
                    <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
                      <Icon className="h-5 w-5" strokeWidth={1.7} aria-hidden="true" />
                    </span>
                    <div>
                      <span className={`mb-1 inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ${item.kind === "minihouse" ? "bg-blue-50 text-blue-700" : "bg-amber-50 text-amber-800"}`}>{KIND_LABEL[item.kind]}</span>
                      <p className="font-semibold text-slate-900">{item.name}</p>
                      <p className="text-sm text-slate-500">{item.address}</p>
                      {item.ownerEmail && (
                        <p className="mt-1 text-sm text-slate-600">
                          {t("Chủ hồ sơ:")} <span className="font-medium">{item.ownerName}</span> <span className="text-slate-400">({item.ownerEmail})</span>
                        </p>
                      )}
                      <p className="mt-1 flex flex-wrap items-center gap-2 text-xs text-slate-400">
                        <span>{t("Gửi duyệt lúc")} {formatDateTime(item.submittedAt)}</span>
                        <span className={`inline-flex items-center gap-1 rounded-full px-2 py-0.5 font-semibold ${late ? "bg-amber-50 text-amber-700" : "bg-slate-100 text-slate-500"}`}>
                          <Clock className="h-3 w-3" aria-hidden="true" />
                          {item.waitingDays === 0 ? t("Gửi hôm nay") : t("Đã chờ {0} ngày", item.waitingDays)}
                        </span>
                        {item.kind === "minihouse" && <span>{item.documentCount} {t("tài liệu")}</span>}
                      </p>
                    </div>
                  </div>
                  <div className="flex shrink-0 gap-2">
                    <button type="button" onClick={() => { setDecision({ item, approved: false }); setReason(""); setDecisionError(undefined); }} className="inline-flex items-center gap-1.5 rounded-lg border border-rose-200 px-3 py-2 text-sm font-semibold text-rose-700 hover:bg-rose-50">
                      <X className="h-4 w-4" aria-hidden="true" /> {t("Từ chối")}
                    </button>
                    <button type="button" onClick={() => { setDecision({ item, approved: true }); setDecisionError(undefined); }} className="inline-flex items-center gap-1.5 rounded-lg bg-blue-600 px-3 py-2 text-sm font-semibold text-white hover:bg-blue-700">
                      <Check className="h-4 w-4" aria-hidden="true" /> {t("Duyệt")}
                    </button>
                  </div>
                </div>

                <div className="mt-4 flex flex-wrap gap-x-5 gap-y-2 border-t border-slate-100 pt-3">
                  {item.kind === "minihouse" && (
                    <button type="button" onClick={() => toggle(item, openDocs, setOpenDocs, (token) => userAdminApi.listMiniHouseDocuments(token, item.id))} aria-expanded={!!docs} className="inline-flex items-center gap-1.5 text-sm font-semibold text-blue-700 hover:underline">
                      <ChevronDown className={`h-4 w-4 transition-transform ${docs ? "rotate-180" : ""}`} aria-hidden="true" />
                      {docs ? t("Ẩn tài liệu pháp lý") : t("Xem tài liệu pháp lý")}
                    </button>
                  )}
                  {item.kind === "provider" && (
                    <button type="button" onClick={() => toggle(item, openProfiles, setOpenProfiles, (token) => userAdminApi.getProviderReview(token, item.id))} aria-expanded={!!provider} className="inline-flex items-center gap-1.5 text-sm font-semibold text-blue-700 hover:underline">
                      <ChevronDown className={`h-4 w-4 transition-transform ${provider ? "rotate-180" : ""}`} aria-hidden="true" />
                      {provider ? t("Ẩn chi tiết hồ sơ") : t("Xem chi tiết và ảnh cửa hàng")}
                    </button>
                  )}
                  <button type="button" onClick={() => toggle(item, openHistory, setOpenHistory, (token) => userAdminApi.listReviewHistory(token, item.kind, item.id))} aria-expanded={!!history} className="inline-flex items-center gap-1.5 text-sm font-semibold text-slate-600 hover:underline">
                    <History className="h-4 w-4" aria-hidden="true" />
                    {history ? t("Ẩn lịch sử xét duyệt") : t("Lịch sử xét duyệt")}
                  </button>
                </div>

                {docs === "loading" && <p className="mt-2 text-sm text-slate-400">{t("Đang tải tài liệu…")}</p>}
                {docs && typeof docs === "object" && "error" in docs && <div className="mt-2"><ErrorBanner message={docs.error} /></div>}
                {Array.isArray(docs) && (
                  docs.length === 0 ? (
                    <p className="mt-2 text-sm text-slate-500">{t("Toà nhà chưa có tài liệu nào.")}</p>
                  ) : (
                    <ul className="mt-2 grid gap-2 sm:grid-cols-2">
                      {docs.map((d) => (
                        <li key={d.id}>
                          <button type="button" onClick={() => openDocument(item, d)} className="flex w-full items-center justify-between gap-2 rounded-lg border border-slate-200 px-3 py-2 text-left text-sm hover:border-blue-300">
                            <span className="flex items-center gap-2">
                              <FileText className="h-4 w-4 shrink-0 text-slate-400" aria-hidden="true" />
                              <span>
                                <span className="block font-medium text-slate-800">{DOCUMENT_KIND_LABEL[d.kind] ?? d.kind}</span>
                                <span className="block text-xs text-slate-400">
                                  {isExternalLink(d.fileUrl) ? t("Liên kết ngoài") : t("Tệp tải lên")} · {formatDateTime(d.uploadedAt)}
                                </span>
                              </span>
                            </span>
                            <ExternalLink className="h-4 w-4 shrink-0 text-slate-400" aria-hidden="true" />
                          </button>
                        </li>
                      ))}
                    </ul>
                  )
                )}

                {provider === "loading" && <p className="mt-2 text-sm text-slate-400">{t("Đang tải hồ sơ…")}</p>}
                {provider && typeof provider === "object" && "error" in provider && <div className="mt-2"><ErrorBanner message={provider.error} /></div>}
                {provider && typeof provider === "object" && "profile" in provider && <ProviderDetail detail={provider} />}

                {history === "loading" && <p className="mt-2 text-sm text-slate-400">{t("Đang tải lịch sử…")}</p>}
                {history && typeof history === "object" && "error" in history && <div className="mt-2"><ErrorBanner message={history.error} /></div>}
                {Array.isArray(history) && (
                  history.length === 0 ? (
                    <p className="mt-2 text-sm text-slate-500">{t("Hồ sơ chưa được xét duyệt lần nào.")}</p>
                  ) : (
                    <ol className="mt-2 space-y-1.5 text-sm">
                      {history.map((h) => (
                        <li key={h.id} className="rounded-lg bg-slate-50 px-3 py-2">
                          <span className="font-medium text-slate-800">{AUDIT_ACTION_LABEL[h.action] ?? h.action}</span>
                          <span className="text-slate-500"> · {formatDateTime(h.createdAt)} · {h.actorName ?? t("Hệ thống")}</span>
                          {h.detail && <p className="text-slate-600">{h.detail}</p>}
                        </li>
                      ))}
                    </ol>
                  )
                )}
              </li>
            );
          })}
        </ul>
      )}

      {decision && (
        <ConfirmDialog
          title={`${decision.approved ? t("Duyệt") : t("Từ chối")} ${KIND_LABEL[decision.item.kind].toLowerCase()} "${decision.item.name}"?`}
          confirmLabel={decision.approved ? t("Duyệt hồ sơ") : t("Từ chối hồ sơ")}
          tone={decision.approved ? "primary" : "danger"}
          busy={busy}
          error={decisionError}
          confirmDisabled={!decision.approved && !reason.trim()}
          onConfirm={confirm}
          onClose={() => setDecision(null)}
        >
          {decision.approved ? (
            <p>{t("Hồ sơ sẽ được xác thực, chủ sở hữu nhận được thông báo và quyết định được ghi vào nhật ký hệ thống.")}</p>
          ) : (
            <label className="block">
              <span className="font-medium text-slate-700">{t("Lý do từ chối (gửi cho chủ sở hữu)")}</span>
              <textarea value={reason} onChange={(e) => setReason(e.target.value.slice(0, 300))} rows={3} autoFocus className={`${fieldClass} mt-1`} />
              <span className="mt-1 block text-right text-xs text-slate-400">{reason.length}/300</span>
            </label>
          )}
        </ConfirmDialog>
      )}
    </div>
  );
}

/** What to check before approving a provider: contact, map pin, who vouches for it and signs of a copied registration. */
function ProviderDetail({ detail: { profile, warnings } }: { detail: ProviderReviewDetail }) {
  const missing = t("Chưa bổ sung");
  const hasPin = profile.latitude !== null && profile.longitude !== null;
  const label = "text-xs font-medium text-slate-500";
  return (
    <div className="mt-2 rounded-lg bg-slate-50 p-3">
      <dl className="grid gap-3 text-sm sm:grid-cols-2">
        <div><dt className={label}>{t("Điện thoại")}</dt><dd><a href={`tel:${profile.phone}`} className="font-semibold text-blue-700 hover:underline">{profile.phone}</a></dd></div>
        <div><dt className={label}>{t("Giờ hoạt động")}</dt><dd className="text-slate-900">{profile.operatingHours || missing}</dd></div>
        <div>
          <dt className={label}>{t("Tọa độ")}</dt>
          <dd className="text-slate-900">
            {hasPin ? (
              <a href={`https://www.google.com/maps?q=${profile.latitude},${profile.longitude}`} target="_blank" rel="noreferrer" className="font-semibold text-blue-700 hover:underline">
                {profile.latitude}, {profile.longitude} {t("· Xem trên bản đồ")}
              </a>
            ) : missing}
          </dd>
        </div>
        <div><dt className={label}>{t("Được giới thiệu bởi")}</dt><dd className="text-slate-900">{profile.invitedByName ?? (profile.invitedBy ? t("Tài khoản đã xóa") : t("Nhà cung cấp tự đăng ký"))}</dd></div>
        <div className="sm:col-span-2"><dt className={label}>{t("Mô tả")}</dt><dd className="whitespace-pre-line break-words text-slate-900">{profile.description || missing}</dd></div>
      </dl>
      <ProviderReviewPhotos providerId={profile.id} />
      {warnings.length > 0 && (
        <ul role="alert" className="mt-3 list-disc space-y-1 rounded-lg border border-amber-200 bg-amber-50 py-2 pl-7 pr-3 text-sm text-amber-800">
          {warnings.map((text) => <li key={text}>{text}</li>)}
        </ul>
      )}
      <p className="mt-3 text-xs text-slate-500">{t("Trước khi duyệt: mở bản đồ để kiểm tra ghim có đúng mặt tiền cửa hàng tại địa chỉ đã khai, và gọi thử số điện thoại.")}</p>
    </div>
  );
}
