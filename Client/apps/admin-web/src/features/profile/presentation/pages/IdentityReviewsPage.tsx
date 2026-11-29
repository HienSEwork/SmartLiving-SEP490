import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { useCallback, useEffect, useState } from "react";
import { AlertCircle, CheckCircle2 } from "lucide-react";
import { useSearchParams } from "react-router-dom";
import { useAuth } from "../../../auth";
import { IDENTITY_REJECT_REASON, type IdentityReview } from "../../domain/entities/profile";
import { profileApi, ProfileApiError } from "../../data/datasources/profileApi";
import { formatDateTime } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

type Toast = { kind: "success" | "error"; text: string };

const MSG15 = t("Đã có lỗi xảy ra. Vui lòng thử lại sau.");

function errorText(error: unknown): string {
  return error instanceof ProfileApiError ? error.message : MSG15;
}

const STATUS: Record<IdentityReview["status"], { label: string; style: string }> = {
  Uploaded: { label: t("Chờ xác minh"), style: "bg-amber-100 text-amber-700" },
  Reviewed: { label: t("Đã xác minh"), style: "bg-emerald-100 text-emerald-700" },
  Rejected: { label: t("Đã từ chối"), style: "bg-red-100 text-red-700" },
};

/**
 * FE-02 (owner): from the second ID card on, a resident's new card is verified here by the owner who manages them,
 * comparing it with the card it replaces.
 */
export function IdentityReviewsPage() {
  const { authFetch } = useAuth();
  const [reviews, setReviews] = useState<IdentityReview[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [showAll, setShowAll] = useState(false);
  const [busy, setBusy] = useState<string | null>(null);
  const [rejecting, setRejecting] = useState<IdentityReview | null>(null);
  const [toast, setToast] = useState<Toast | null>(null);
  // `?doc=<id>` (from the notification) highlights that card.
  const [searchParams] = useSearchParams();
  const highlighted = searchParams.get("doc");
  const [selectedId, setSelectedId] = useState<string | null>(highlighted);

  const showToast = useCallback((next: Toast) => {
    setToast(next);
    window.setTimeout(() => setToast(null), 3500);
  }, []);

  const load = useCallback(async () => {
    setError(null);
    try {
      setReviews((await profileApi.listIdentityReviews(authFetch)).data);
    } catch (e) {
      setReviews([]);
      setError(errorText(e));
    }
  }, [authFetch]);

  useEffect(() => {
    void load();
  }, [load]);

  const open = (id: string) => profileApi.openReviewDocument(authFetch, id).catch((e) => showToast({ kind: "error", text: errorText(e) }));

  const decide = async (review: IdentityReview, work: () => Promise<unknown>, success: string) => {
    setBusy(review.id);
    try {
      await work();
      showToast({ kind: "success", text: success });
      setRejecting(null);
      await load();
    } catch (e) {
      showToast({ kind: "error", text: errorText(e) });
    } finally {
      setBusy(null);
    }
  };

  const pending = (reviews ?? []).filter((r) => r.status === "Uploaded");
  const visible = showAll ? reviews ?? [] : pending;
  const selected = visible.find(review => review.id === selectedId) ?? visible[0];

  return (
    <div className="space-y-6">
      {toast && (
        <div role="status" className="fixed bottom-6 right-6 z-[70] flex items-center gap-2.5 rounded-xl bg-slate-900 px-4 py-3 text-sm font-medium text-white shadow-xl">
          {toast.kind === "success"
            ? <CheckCircle2 className="h-4 w-4 text-emerald-400" aria-hidden="true" />
            : <AlertCircle className="h-4 w-4 text-rose-400" aria-hidden="true" />}
          {toast.text}
        </div>
      )}

      <WorkspaceHeading title={t("Xác minh CCCD")} description={t("Đối chiếu giấy tờ cư dân vừa gửi với giấy tờ đang dùng trước khi xác minh.")} />

      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="text-sm font-semibold text-slate-900">
          {pending.length > 0 ? t("{0} CCCD đang chờ bạn xác minh", pending.length) : t("Không có CCCD nào đang chờ xác minh")}
        </p>
        <label className="flex items-center gap-2 text-xs font-semibold text-slate-500">
          <input type="checkbox" checked={showAll} onChange={(e) => setShowAll(e.target.checked)} />
          {t("Hiện cả CCCD đã xử lý")}
        </label>
      </div>

      {error ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-8 text-center">
          <p className="text-sm text-slate-500">{error}</p>
          <button type="button" onClick={() => void load()} className="mt-4 rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white">{t("Thử lại")}</button>
        </div>
      ) : reviews === null ? (
        <p className="p-8 text-center text-sm text-slate-500">{t("Đang tải...")}</p>
      ) : visible.length === 0 ? (
        <p className="rounded-2xl border border-slate-200 bg-white p-12 text-center text-sm font-semibold text-slate-900">{t("Không tìm thấy dữ liệu phù hợp.")}</p>
      ) : (
        <div className="grid items-start gap-4 lg:grid-cols-2">
          <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
            <h2 className="border-b border-slate-200 px-4 py-3 text-lg font-semibold">{t("Hồ sơ cư dân")}</h2>
            <ul className="divide-y divide-slate-100">{visible.map(review => <li key={review.id}>
              <button type="button" aria-pressed={selected?.id === review.id} onClick={() => {
                setSelectedId(review.id);
                if (window.matchMedia("(max-width: 1023px)").matches) requestAnimationFrame(() => document.getElementById("identity-review-detail")?.focus());
              }} className={`flex w-full flex-wrap items-center justify-between gap-3 p-4 text-left ${selected?.id === review.id ? "bg-sky-50" : "hover:bg-slate-50"}`}>
                <span><strong className="block text-sm">{review.residentName}</strong><small className="text-slate-600">{formatDateTime(review.uploadedAt)}</small></span>
                <span className={`rounded-full px-2 py-1 text-xs font-semibold ${STATUS[review.status].style}`}>{STATUS[review.status].label}</span>
              </button>
            </li>)}</ul>
          </section>
          {selected && <section id="identity-review-detail" tabIndex={-1} aria-label={t("Đối chiếu giấy tờ")} className="rounded-2xl border border-slate-200 bg-white p-5">
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div>
                  <p className="text-sm font-bold text-slate-900">{selected.residentName}</p>
                  <p className="text-[11px] text-slate-400">
                    {selected.residentPhone ?? t("Chưa có số điện thoại")} {t("· Tải lên lúc")} {formatDateTime(selected.uploadedAt)}
                  </p>
                </div>
                <span className={`rounded-lg px-2 py-1 text-[10px] font-bold ${STATUS[selected.status].style}`}>{STATUS[selected.status].label}</span>
              </div>

              <div className="mt-3 grid gap-2 sm:grid-cols-2">
                <button type="button" onClick={() => void open(selected.id)} className="rounded-lg border border-blue-600 px-3 py-2 text-xs font-bold text-blue-700 hover:bg-blue-50">
                  {t("Xem CCCD mới")}
                </button>
                {selected.previousDocumentId ? (
                  <button type="button" onClick={() => void open(selected.previousDocumentId!)} className="rounded-lg border border-slate-300 px-3 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50">
                    {t("Xem CCCD đang dùng (")}{formatDateTime(selected.previousUploadedAt)})
                  </button>
                ) : (
                  <span className="rounded-lg bg-slate-50 px-3 py-2 text-center text-[11px] text-slate-400">{t("Không còn CCCD cũ để so sánh")}</span>
                )}
              </div>

              {selected.status === "Rejected" && selected.rejectReason && <p className="mt-2 text-xs text-red-700">{t("Lý do từ chối:")} {selected.rejectReason}</p>}
              {selected.status !== "Uploaded" && <p className="mt-2 text-[11px] text-slate-400">{t("Đã xử lý lúc")} {formatDateTime(selected.reviewedAt)}</p>}

              {selected.status === "Uploaded" && (
                <div className="mt-3 flex justify-end gap-2">
                  <button
                    type="button"
                    disabled={busy === selected.id}
                    onClick={() => setRejecting(selected)}
                    className="rounded-lg border border-red-200 px-3 py-1.5 text-xs font-bold text-red-700 hover:bg-red-50 disabled:opacity-60"
                  >
                    {t("Từ chối")}
                  </button>
                  <button
                    type="button"
                    disabled={busy === selected.id}
                    onClick={() => void decide(selected, () => profileApi.verifyIdentityDocument(authFetch, selected.id), t("Đã xác minh CCCD của {0}.", selected.residentName))}
                    className="rounded-lg bg-blue-600 px-3 py-1.5 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-60"
                  >
                    {t("Xác minh")}
                  </button>
                </div>
              )}
          </section>}
        </div>
      )}

      {rejecting && (
        <RejectDialog
          review={rejecting}
          busy={busy === rejecting.id}
          onCancel={() => setRejecting(null)}
          onSubmit={(reason) =>
            void decide(rejecting, () => profileApi.rejectIdentityDocument(authFetch, rejecting.id, reason), t("Đã từ chối CCCD của {0}.", rejecting.residentName))
          }
        />
      )}
    </div>
  );
}

function RejectDialog({ review, busy, onCancel, onSubmit }: { review: IdentityReview; busy: boolean; onCancel: () => void; onSubmit: (reason: string) => void }) {
  const [reason, setReason] = useState("");
  const [error, setError] = useState<string | null>(null);
  const { min, max } = IDENTITY_REJECT_REASON;

  const submit = () => {
    const text = reason.trim().replace(/\s+/g, " ");
    if (!text) setError(t("Vui lòng nhập lý do từ chối."));
    else if (text.length < min || text.length > max || /[<>]/.test(text)) setError(t("Lý do từ chối phải dài {0}-{1} ký tự.", min, max));
    else onSubmit(text);
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-slate-900/40 p-4" onClick={onCancel} role="dialog" aria-modal="true">
      <div className="w-full max-w-md rounded-2xl bg-white p-6 shadow-2xl" onClick={(e) => e.stopPropagation()}>
        <h3 className="text-lg font-bold text-slate-900">{t("Từ chối CCCD của")} {review.residentName}</h3>
        <p className="mt-1 text-xs text-slate-500">{t("Cư dân sẽ nhận thông báo kèm lý do và có thể tải lại CCCD hợp lệ.")}</p>
        <textarea
          rows={3}
          maxLength={max}
          value={reason}
          onChange={(e) => {
            setReason(e.target.value);
            setError(null);
          }}
          placeholder={t("Ví dụ: Ảnh bị mờ, không đọc được số CCCD")}
          className="mt-3 w-full rounded-lg border border-slate-300 bg-white px-3 py-2 text-xs text-slate-900 focus:border-blue-500 focus:ring-2 focus:ring-blue-100 focus:outline-none"
        />
        {error && <p className="mt-1 text-[11px] font-semibold text-red-600">{error}</p>}
        <div className="mt-4 flex justify-end gap-3">
          <button type="button" onClick={onCancel} className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50">{t("Hủy")}</button>
          <button type="button" disabled={busy} onClick={submit} className="rounded-lg bg-red-600 px-5 py-2 text-xs font-semibold text-white hover:bg-red-700 disabled:opacity-60">
            {t("Từ chối")}
          </button>
        </div>
      </div>
    </div>
  );
}
