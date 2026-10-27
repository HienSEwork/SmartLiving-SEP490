import { useCallback, useEffect, useState } from "react";
import { Building2, Check, ChevronDown, ExternalLink, Store, X } from "lucide-react";
import { useAuth } from "../../../auth";
import { userAdminApi } from "../../data/userAdminApi";
import { DOCUMENT_KIND_LABEL, type PendingReview, type ReviewDocument } from "../../domain/user-admin";
import { ConfirmDialog, EmptyState, ErrorBanner, fieldClass, formatDateTime } from "./AdminUi";

const KIND_LABEL = { minihouse: "Nhà trọ", provider: "Nhà cung cấp dịch vụ" } as const;

/** UC-95 Review Property and Provider Verification: approve or reject what is waiting, oldest first. */
export function ReviewsTab({ onDone, onCount }: { onDone: (message: string) => void; onCount: (count: number) => void }) {
  const { getAccessToken } = useAuth();
  const [items, setItems] = useState<PendingReview[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>();
  const [openDocs, setOpenDocs] = useState<Record<string, ReviewDocument[] | "loading" | string>>({});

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

  async function toggleDocs(item: PendingReview) {
    if (openDocs[item.id]) {
      setOpenDocs(({ [item.id]: _, ...rest }) => rest);
      return;
    }
    setOpenDocs((d) => ({ ...d, [item.id]: "loading" }));
    try {
      const token = await getAccessToken();
      if (!token) return;
      const docs = await userAdminApi.listMiniHouseDocuments(token, item.id);
      setOpenDocs((d) => ({ ...d, [item.id]: docs }));
    } catch (e) {
      setOpenDocs((d) => ({ ...d, [item.id]: (e as Error).message }));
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
      onDone(`${approved ? "Đã duyệt" : "Đã từ chối"} ${KIND_LABEL[item.kind].toLowerCase()} "${item.name}".`);
    } catch (e) {
      // The record may have been reviewed or removed meanwhile (AC-03): show why and refresh the queue.
      setDecisionError((e as Error).message);
      load();
    } finally {
      setBusy(false);
    }
  }

  if (loading && items.length === 0) {
    return <div className="space-y-3">{[1, 2].map((i) => <div key={i} className="h-24 animate-pulse rounded-2xl bg-white" />)}</div>;
  }

  return (
    <div className="space-y-4">
      {error && <ErrorBanner message={error} onRetry={load} />}
      {items.length === 0 && !error ? (
        <div className="rounded-2xl border border-slate-200 bg-white">
          <EmptyState>Không có hồ sơ nào đang chờ duyệt.</EmptyState>
        </div>
      ) : (
        <ul className="space-y-3">
          {items.map((item) => {
            const docs = openDocs[item.id];
            const Icon = item.kind === "minihouse" ? Building2 : Store;
            return (
              <li key={`${item.kind}-${item.id}`} className="rounded-2xl border border-slate-200 bg-white p-5">
                <div className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
                  <div className="flex gap-3.5">
                    <span className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
                      <Icon className="h-5 w-5" strokeWidth={1.7} aria-hidden="true" />
                    </span>
                    <div>
                      <p className="text-xs font-semibold text-blue-600">{KIND_LABEL[item.kind]}</p>
                      <p className="font-semibold text-slate-900">{item.name}</p>
                      <p className="text-sm text-slate-500">{item.address}</p>
                      <p className="mt-1 text-xs text-slate-400">Gửi duyệt lúc {formatDateTime(item.submittedAt)}</p>
                    </div>
                  </div>
                  <div className="flex shrink-0 gap-2">
                    <button type="button" onClick={() => { setDecision({ item, approved: false }); setReason(""); setDecisionError(undefined); }} className="inline-flex items-center gap-1.5 rounded-lg border border-rose-200 px-3 py-2 text-sm font-semibold text-rose-700 hover:bg-rose-50">
                      <X className="h-4 w-4" aria-hidden="true" /> Từ chối
                    </button>
                    <button type="button" onClick={() => { setDecision({ item, approved: true }); setDecisionError(undefined); }} className="inline-flex items-center gap-1.5 rounded-lg bg-blue-600 px-3 py-2 text-sm font-semibold text-white hover:bg-blue-700">
                      <Check className="h-4 w-4" aria-hidden="true" /> Duyệt
                    </button>
                  </div>
                </div>

                {item.kind === "minihouse" && (
                  <div className="mt-4 border-t border-slate-100 pt-3">
                    <button type="button" onClick={() => toggleDocs(item)} aria-expanded={!!docs} className="inline-flex items-center gap-1.5 text-sm font-semibold text-blue-700 hover:underline">
                      <ChevronDown className={`h-4 w-4 transition-transform ${docs ? "rotate-180" : ""}`} aria-hidden="true" />
                      {docs ? "Ẩn tài liệu pháp lý" : "Xem tài liệu pháp lý"}
                    </button>
                    {docs === "loading" && <p className="mt-2 text-sm text-slate-400">Đang tải tài liệu…</p>}
                    {typeof docs === "string" && docs !== "loading" && <div className="mt-2"><ErrorBanner message={docs} /></div>}
                    {Array.isArray(docs) && (
                      docs.length === 0 ? (
                        <p className="mt-2 text-sm text-slate-500">Toà nhà chưa có tài liệu nào.</p>
                      ) : (
                        <ul className="mt-2 grid gap-2 sm:grid-cols-2">
                          {docs.map((d) => (
                            <li key={d.id}>
                              <a href={d.fileUrl} target="_blank" rel="noreferrer" className="flex items-center justify-between gap-2 rounded-lg border border-slate-200 px-3 py-2 text-sm hover:border-blue-300">
                                <span>
                                  <span className="block font-medium text-slate-800">{DOCUMENT_KIND_LABEL[d.kind] ?? d.kind}</span>
                                  <span className="block text-xs text-slate-400">Tải lên {formatDateTime(d.uploadedAt)}</span>
                                </span>
                                <ExternalLink className="h-4 w-4 shrink-0 text-slate-400" aria-hidden="true" />
                              </a>
                            </li>
                          ))}
                        </ul>
                      )
                    )}
                  </div>
                )}
              </li>
            );
          })}
        </ul>
      )}

      {decision && (
        <ConfirmDialog
          title={`${decision.approved ? "Duyệt" : "Từ chối"} ${KIND_LABEL[decision.item.kind].toLowerCase()} "${decision.item.name}"?`}
          confirmLabel={decision.approved ? "Duyệt hồ sơ" : "Từ chối hồ sơ"}
          tone={decision.approved ? "primary" : "danger"}
          busy={busy}
          error={decisionError}
          confirmDisabled={!decision.approved && !reason.trim()}
          onConfirm={confirm}
          onClose={() => setDecision(null)}
        >
          {decision.approved ? (
            <p>Hồ sơ sẽ được xác thực và chủ sở hữu nhận được thông báo.</p>
          ) : (
            <label className="block">
              <span className="font-medium text-slate-700">Lý do từ chối (gửi cho chủ sở hữu)</span>
              <textarea value={reason} onChange={(e) => setReason(e.target.value.slice(0, 300))} rows={3} autoFocus className={`${fieldClass} mt-1`} />
            </label>
          )}
        </ConfirmDialog>
      )}
    </div>
  );
}
