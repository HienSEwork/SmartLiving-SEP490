import { useCallback, useEffect, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { useAuth } from "../../../auth";
import { IDENTITY_REJECT_REASON, type IdentityReview } from "../../domain/entities/profile";
import { profileApi, ProfileApiError } from "../../data/datasources/profileApi";

type Toast = { kind: "success" | "error"; text: string };

const MSG15 = "Đã có lỗi xảy ra. Vui lòng thử lại sau.";

function errorText(error: unknown): string {
  return error instanceof ProfileApiError ? error.message : MSG15;
}

function formatDateTime(value: string | null): string {
  if (!value) return "—";
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" });
}

const STATUS: Record<IdentityReview["status"], { label: string; style: string }> = {
  Uploaded: { label: "Chờ xác minh", style: "bg-amber-100 text-amber-700" },
  Reviewed: { label: "Đã xác minh", style: "bg-emerald-100 text-emerald-700" },
  Rejected: { label: "Đã từ chối", style: "bg-red-100 text-red-700" },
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

  return (
    <div className="space-y-6">
      {toast && (
        <div role="status" className={`fixed right-6 top-6 z-[70] rounded-xl px-4 py-3 text-xs font-bold text-white shadow-lg ${toast.kind === "success" ? "bg-[#18B878]" : "bg-red-600"}`}>
          {toast.text}
        </div>
      )}

      <div>
        <div className="text-xs font-semibold uppercase tracking-wider text-[#18B878]">Cư dân</div>
        <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">Xác minh CCCD</h1>
        <p className="mt-1 text-sm text-[#60758A]">
          Khi cư dân tải căn cước công dân từ lần thứ 2 trở đi, bạn kiểm tra ảnh mới so với CCCD đang dùng rồi xác minh hoặc từ chối.
        </p>
      </div>

      <div className="flex flex-wrap items-center justify-between gap-3">
        <p className="text-sm font-semibold text-[#102A43]">
          {pending.length > 0 ? `${pending.length} CCCD đang chờ bạn xác minh` : "Không có CCCD nào đang chờ xác minh"}
        </p>
        <label className="flex items-center gap-2 text-xs font-semibold text-[#60758A]">
          <input type="checkbox" checked={showAll} onChange={(e) => setShowAll(e.target.checked)} />
          Hiện cả CCCD đã xử lý
        </label>
      </div>

      {error ? (
        <div className="rounded-3xl border border-[#E1E9E6] bg-white p-8 text-center">
          <p className="text-sm text-[#60758A]">{error}</p>
          <button type="button" onClick={() => void load()} className="mt-4 rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white">Thử lại</button>
        </div>
      ) : reviews === null ? (
        <p className="p-8 text-center text-sm text-[#60758A]">Đang tải...</p>
      ) : visible.length === 0 ? (
        <p className="rounded-3xl border border-[#E1E9E6] bg-white p-12 text-center text-sm font-semibold text-[#102A43]">Không tìm thấy dữ liệu phù hợp.</p>
      ) : (
        <ul className="space-y-3">
          {visible.map((r) => (
            <li
              key={r.id}
              className={`rounded-2xl border bg-white p-4 ${r.id === highlighted ? "border-[#18B878] ring-1 ring-[#18B878]" : "border-[#E1E9E6]"}`}
            >
              <div className="flex flex-wrap items-start justify-between gap-3">
                <div>
                  <p className="text-sm font-bold text-[#102A43]">{r.residentName}</p>
                  <p className="text-[11px] text-[#8C9BA8]">
                    {r.residentPhone ?? "Chưa có số điện thoại"} · Tải lên lúc {formatDateTime(r.uploadedAt)}
                  </p>
                </div>
                <span className={`rounded-lg px-2 py-1 text-[10px] font-bold ${STATUS[r.status].style}`}>{STATUS[r.status].label}</span>
              </div>

              <div className="mt-3 grid gap-2 sm:grid-cols-2">
                <button type="button" onClick={() => void open(r.id)} className="rounded-xl border border-[#18B878] px-3 py-2 text-xs font-bold text-[#18B878] hover:bg-[#E8F7F0]">
                  Xem CCCD mới
                </button>
                {r.previousDocumentId ? (
                  <button type="button" onClick={() => void open(r.previousDocumentId!)} className="rounded-xl border border-[#D5E5DD] px-3 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]">
                    Xem CCCD đang dùng ({formatDateTime(r.previousUploadedAt)})
                  </button>
                ) : (
                  <span className="rounded-xl bg-[#F4F8F6] px-3 py-2 text-center text-[11px] text-[#8C9BA8]">Không còn CCCD cũ để so sánh</span>
                )}
              </div>

              {r.status === "Rejected" && r.rejectReason && <p className="mt-2 text-xs text-red-700">Lý do từ chối: {r.rejectReason}</p>}
              {r.status !== "Uploaded" && <p className="mt-2 text-[11px] text-[#8C9BA8]">Đã xử lý lúc {formatDateTime(r.reviewedAt)}</p>}

              {r.status === "Uploaded" && (
                <div className="mt-3 flex justify-end gap-2">
                  <button
                    type="button"
                    disabled={busy === r.id}
                    onClick={() => setRejecting(r)}
                    className="rounded-lg border border-red-200 px-3 py-1.5 text-xs font-bold text-red-700 hover:bg-red-50 disabled:opacity-60"
                  >
                    Từ chối
                  </button>
                  <button
                    type="button"
                    disabled={busy === r.id}
                    onClick={() => void decide(r, () => profileApi.verifyIdentityDocument(authFetch, r.id), `Đã xác minh CCCD của ${r.residentName}.`)}
                    className="rounded-lg bg-[#18B878] px-3 py-1.5 text-xs font-bold text-white hover:bg-[#15a26a] disabled:opacity-60"
                  >
                    Xác minh
                  </button>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}

      {rejecting && (
        <RejectDialog
          review={rejecting}
          busy={busy === rejecting.id}
          onCancel={() => setRejecting(null)}
          onSubmit={(reason) =>
            void decide(rejecting, () => profileApi.rejectIdentityDocument(authFetch, rejecting.id, reason), `Đã từ chối CCCD của ${rejecting.residentName}.`)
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
    if (!text) setError("Vui lòng nhập lý do từ chối.");
    else if (text.length < min || text.length > max || /[<>]/.test(text)) setError(`Lý do từ chối phải dài ${min}-${max} ký tự.`);
    else onSubmit(text);
  };

  return (
    <div className="fixed inset-0 z-[60] flex items-center justify-center bg-black/40 p-4" onClick={onCancel} role="dialog" aria-modal="true">
      <div className="w-full max-w-md rounded-3xl bg-white p-6 shadow-2xl" onClick={(e) => e.stopPropagation()}>
        <h3 className="text-lg font-bold text-[#102A43]">Từ chối CCCD của {review.residentName}</h3>
        <p className="mt-1 text-xs text-[#60758A]">Cư dân sẽ nhận thông báo kèm lý do và có thể tải lại CCCD hợp lệ.</p>
        <textarea
          rows={3}
          maxLength={max}
          value={reason}
          onChange={(e) => {
            setReason(e.target.value);
            setError(null);
          }}
          placeholder="Ví dụ: Ảnh bị mờ, không đọc được số CCCD"
          className="mt-3 w-full rounded-xl border border-[#D5E5DD] bg-white px-3 py-2 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
        />
        {error && <p className="mt-1 text-[11px] font-semibold text-red-600">{error}</p>}
        <div className="mt-4 flex justify-end gap-3">
          <button type="button" onClick={onCancel} className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]">Hủy</button>
          <button type="button" disabled={busy} onClick={submit} className="rounded-xl bg-red-600 px-5 py-2 text-xs font-bold text-white hover:bg-red-700 disabled:opacity-60">
            Từ chối
          </button>
        </div>
      </div>
    </div>
  );
}
