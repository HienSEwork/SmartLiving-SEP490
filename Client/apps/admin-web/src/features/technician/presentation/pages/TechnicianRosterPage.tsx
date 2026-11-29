import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { useCallback, useEffect, useMemo, useState, type ReactNode } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../../../auth";
import { createTechnicianApi } from "../../data/datasources/technicianApi";
import {
  ACCOUNT_STATUS_LABEL,
  AVAILABILITY_LABEL,
  PROGRESS_LABEL,
  SPECIALTY_SUGGESTIONS,
  STATUS_LABEL,
  describeTechnicianError,
  type Technician,
  type TechnicianAccountStatus,
  type TechnicianAvailability,
  type TechnicianDetail,
  type TechnicianInput,
  type TechnicianQuery,
  type TechnicianStatus,
} from "../../domain/entities/technician";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { codeLabel, formatDateTime } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

const inputClass =
  "mt-1 w-full rounded-xl border border-slate-300 bg-white p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none";
const primaryBtn = "inline-flex items-center justify-center gap-1.5 rounded-xl bg-brand-600 px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-brand-700 disabled:opacity-50";
const secondaryBtn = "inline-flex items-center justify-center gap-1.5 rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-xs font-bold text-slate-900 transition-all hover:bg-slate-50 disabled:opacity-50";

/** FE-14 Technician Management (UC-65 … UC-67, UC-69). */
export function TechnicianRosterPage() {
  const { authFetch, user } = useAuth();
  const api = useMemo(() => createTechnicianApi(authFetch), [authFetch]);
  const isOwner = user?.role === "OWNER";

  const [query, setQuery] = useState<TechnicianQuery>({});
  const [technicians, setTechnicians] = useState<Technician[] | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [toast, setToast] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [editTarget, setEditTarget] = useState<Technician | null>(null);
  const [statusTarget, setStatusTarget] = useState<Technician | null>(null);
  const [inviteTarget, setInviteTarget] = useState<Technician | null>(null);
  const [revokeTarget, setRevokeTarget] = useState<Technician | null>(null);
  const [detailId, setDetailId] = useState<string | null>(null);
  const [reloadKey, setReloadKey] = useState(0);

  const load = useCallback(() => {
    setTechnicians(null);
    api.list(query).then(setTechnicians).catch((e) => {
      setTechnicians([]);
      setError(describeTechnicianError(e));
    });
  }, [api, query]);

  // Debounce typing in the search box.
  useEffect(() => {
    const timer = window.setTimeout(load, 250);
    return () => window.clearTimeout(timer);
  }, [load]);

  useEffect(() => {
    if (!toast) return;
    const timer = window.setTimeout(() => setToast(null), 3500);
    return () => window.clearTimeout(timer);
  }, [toast]);

  const done = (message: string) => {
    setToast(message);
    load();
    setReloadKey((k) => k + 1);
  };

  const list = technicians ?? [];
  const technicianPage = usePagination(list, 10);
  const stats = {
    total: list.length,
    available: list.filter((row) => row.status === "Active" && row.availability === "Available").length,
    busy: list.filter((row2) => row2.status === "Active" && row2.availability !== "Available").length,
    inactive: list.filter((row3) => row3.status === "Inactive").length,
  };
  const set = (patch: Partial<TechnicianQuery>) => setQuery((q) => ({ ...q, ...patch }));

  return (
    <div className="space-y-6">
      <WorkspaceHeading title={t("Kỹ thuật viên")} description={t("Theo dõi chuyên môn, tình trạng nhận việc và liên hệ của từng kỹ thuật viên.")} actions={<>
          <Link to="/maintenance" className={secondaryBtn}>{t("Điều phối bảo trì")}</Link>
          {isOwner && (
            <button type="button" onClick={() => setAdding(true)} className={primaryBtn}>
              <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}><path d="M12 4v16m8-8H4" /></svg>
              {t("Thêm kỹ thuật viên")}
            </button>
          )}
        </>} />

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Kpi label={t("Tổng kỹ thuật viên")} value={stats.total} hint={t("Theo bộ lọc hiện tại")} tone="text-slate-900" />
        <Kpi label={t("Sẵn sàng nhận việc")} value={stats.available} hint={t("Có thể nhận việc mới")} tone="text-emerald-700" />
        <Kpi label={t("Đang bận hoặc nghỉ")} value={stats.busy} hint={t("Tạm không nhận việc mới")} tone="text-amber-700" />
        <Kpi label={t("Ngưng hoạt động")} value={stats.inactive} hint={t("Ẩn khỏi danh sách phân công")} tone="text-slate-600" />
      </div>

      <div className="grid grid-cols-1 gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:grid-cols-2 lg:grid-cols-4">
        <label className="text-[11px] font-bold text-slate-500">{t("Tìm theo tên / SĐT")}
          <input className={inputClass} value={query.search ?? ""} onChange={(e) => set({ search: e.target.value })} placeholder={t("VD: Nước, 0900...")} />
        </label>
        <label className="text-[11px] font-bold text-slate-500">{t("Chuyên môn")}
          <input className={inputClass} list="specialties" value={query.specialty ?? ""} onChange={(e) => set({ specialty: e.target.value })} placeholder={t("Tất cả")} />
        </label>
        <label className="text-[11px] font-bold text-slate-500">{t("Trạng thái")}
          <select className={inputClass} value={query.status ?? ""} onChange={(e) => set({ status: e.target.value as TechnicianStatus | "" })}>
            <option value="">{t("Tất cả")}</option>
            {(["Active", "Inactive"] as TechnicianStatus[]).map((s) => <option key={s} value={s}>{STATUS_LABEL[s]}</option>)}
          </select>
        </label>
        <label className="text-[11px] font-bold text-slate-500">{t("Sẵn sàng")}
          <select className={inputClass} value={query.availability ?? ""} onChange={(e) => set({ availability: e.target.value as TechnicianAvailability | "" })}>
            <option value="">{t("Tất cả")}</option>
            {(["Available", "Busy", "Off"] as TechnicianAvailability[]).map((a) => <option key={a} value={a}>{AVAILABILITY_LABEL[a]}</option>)}
          </select>
        </label>
        <datalist id="specialties">{SPECIALTY_SUGGESTIONS.map((s) => <option key={s} value={s}>{codeLabel(s)}</option>)}</datalist>
      </div>

      {error && <Alert message={error} onClose={() => setError(null)} />}

      {technicians === null ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-8 text-center text-sm text-slate-500">{t("Đang tải danh sách kỹ thuật viên...")}</div>
      ) : list.length === 0 ? (
        <div className="rounded-2xl border border-slate-200 bg-white p-12 text-center">
          <p className="text-sm font-semibold text-slate-900">{t("Không có kỹ thuật viên phù hợp")}</p>
          <p className="mt-1 text-xs text-slate-500">{t("Thử đổi bộ lọc hoặc thêm kỹ thuật viên mới.")}</p>
        </div>
      ) : (
        <>
        <div className="grid grid-cols-1 gap-5 md:grid-cols-2">
          {technicianPage.items.map((row4) => (
            <div key={row4.id} className={`flex flex-col justify-between rounded-3xl border border-slate-200 bg-white p-6 shadow-sm transition-all hover:shadow-md ${row4.status === "Inactive" ? "opacity-70" : ""}`}>
              <div>
                <div className="flex items-start justify-between gap-3">
                  <div className="flex items-center gap-4">
                    <div className="flex h-14 w-14 shrink-0 items-center justify-center rounded-2xl bg-brand-100 text-lg font-extrabold text-brand-700">
                      {initials(row4.fullName)}
                    </div>
                    <div>
                      <h3 className="text-base font-bold text-slate-900">{row4.fullName}</h3>
                      <p className="mt-0.5 text-xs text-slate-500">{t("Điện thoại:")} {row4.phone}</p>
                      <span className="mt-1 inline-block rounded-md bg-brand-50 px-2 py-0.5 text-[11px] font-bold text-brand-700">{codeLabel(row4.specialty)}</span>
                    </div>
                  </div>
                  <div className="flex flex-col items-end gap-1">
                    <StatePill status={row4.status} availability={row4.availability} />
                  </div>
                </div>
                <div className="mt-5 grid grid-cols-3 gap-3 rounded-2xl border border-slate-200 bg-slate-50 p-3 text-xs">
                  <div><span className="text-[11px] text-slate-500">{t("Việc đang mở")}</span><p className="font-bold text-slate-900">{row4.openTaskCount}</p></div>
                  <div><span className="text-[11px] text-slate-500">{t("Đánh giá")}</span><p className="font-bold text-slate-900">{row4.rating !== null ? `⭐ ${row4.rating}` : "—"}</p></div>
                  <div><span className="text-[11px] text-slate-500">{t("Tài khoản")}</span><p className={`font-bold ${ACCOUNT_TONE[row4.accountStatus]}`}>{ACCOUNT_STATUS_LABEL[row4.accountStatus]}</p></div>
                </div>
                {row4.invitedEmail && (row4.accountStatus === "Invited" || row4.accountStatus === "InvitationExpired") && (
                  <p className="mt-2 text-[11px] text-slate-500">
                    {t("Đã mời")} <b className="text-slate-900">{row4.invitedEmail}</b>
                    {row4.accountStatus === "Invited" && row4.invitationExpiresAt ? t(" • hết hạn {0}", formatDate(row4.invitationExpiresAt)) : t(" • lời mời đã hết hạn, hãy gửi lại")}
                  </p>
                )}
              </div>
              <div className="mt-5 flex flex-wrap items-center justify-end gap-2 border-t border-slate-100 pt-4">
                <button type="button" onClick={() => setDetailId(row4.id)} className="rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs font-bold text-slate-900 hover:bg-slate-50">{t("Chi tiết")}</button>
                {isOwner && (
                  <>
                    {row4.status === "Active" && row4.accountStatus !== "Linked" && (
                      <button type="button" onClick={() => setInviteTarget(row4)} className="rounded-xl border border-brand-600 bg-brand-50 px-3 py-1.5 text-xs font-bold text-brand-700 hover:bg-brand-100">
                        {row4.accountStatus === "None" ? t("Mời tạo tài khoản") : t("Gửi lại lời mời")}
                      </button>
                    )}
                    {row4.accountStatus === "Invited" && (
                      <button type="button" onClick={() => setRevokeTarget(row4)} className="rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs font-bold text-rose-700 hover:bg-rose-50">{t("Thu hồi lời mời")}</button>
                    )}
                    <button type="button" onClick={() => setEditTarget(row4)} className="rounded-xl border border-slate-300 bg-white px-3 py-1.5 text-xs font-bold text-slate-900 hover:bg-slate-50">{t("Sửa")}</button>
                    <button
                      type="button"
                      onClick={() => setStatusTarget(row4)}
                      className={`rounded-xl px-3 py-1.5 text-xs font-bold ${row4.status === "Active" ? "border border-slate-300 bg-white text-slate-600 hover:border-rose-200 hover:bg-rose-50 hover:text-rose-700" : "bg-brand-600 text-white hover:bg-brand-700"}`}
                    >
                      {row4.status === "Active" ? t("Ngưng hoạt động") : t("Kích hoạt lại")}
                    </button>
                  </>
                )}
              </div>
            </div>
          ))}
        </div>
        <Pagination state={technicianPage} unit={t("kỹ thuật viên")} />
        </>
      )}

      {adding && (
        <TechnicianFormModal
          onClose={() => setAdding(false)}
          onSubmit={async (input) => {
            const created = await api.create(input);
            setAdding(false);
            done(t("Đã thêm {0}.", created.technician.fullName));
          }}
        />
      )}
      {editTarget && (
        <TechnicianFormModal
          initial={editTarget}
          onClose={() => setEditTarget(null)}
          onSubmit={async (input) => {
            await api.update(editTarget.id, input);
            setEditTarget(null);
            done(t("Đã cập nhật {0}. Lịch sử phân công vẫn được giữ nguyên.", input.fullName));
          }}
        />
      )}
      {statusTarget && (
        <StatusModal
          technician={statusTarget}
          onClose={() => setStatusTarget(null)}
          onSubmit={async (review) => {
            const next: TechnicianStatus = statusTarget.status === "Active" ? "Inactive" : "Active";
            await api.changeStatus(statusTarget.id, next, review);
            setStatusTarget(null);
            done(next === "Active" ? t("Đã kích hoạt lại {0}.", statusTarget.fullName) : t("{0} đã ngưng hoạt động.", statusTarget.fullName));
          }}
        />
      )}
      {inviteTarget && (
        <InviteModal
          technician={inviteTarget}
          onClose={() => setInviteTarget(null)}
          onSubmit={async (email) => {
            const result = await api.invite(inviteTarget.id, email);
            setInviteTarget(null);
            done(result.linked
              ? t("{0} đã có tài khoản kỹ thuật viên nên được liên kết ngay với {1}.", email, inviteTarget.fullName)
              : result.emailSent
                ? t("Đã gửi lời mời tới {0}. Liên kết có hiệu lực 7 ngày.", email)
                : t("Đã tạo lời mời nhưng chưa gửi được email tới {0}. Hãy bấm \"Gửi lại lời mời\".", email));
          }}
        />
      )}
      {revokeTarget && (
        <RevokeInvitationModal
          technician={revokeTarget}
          onClose={() => setRevokeTarget(null)}
          onSubmit={async () => {
            await api.revokeInvitation(revokeTarget.id);
            setRevokeTarget(null);
            done(t("Đã thu hồi lời mời của {0}. Liên kết cũ không còn dùng được.", revokeTarget.fullName));
          }}
        />
      )}
      {detailId && <DetailDrawer load={() => api.get(detailId)} reloadKey={reloadKey} onClose={() => setDetailId(null)} />}

      {toast && (
        <div className="fixed bottom-6 right-6 z-[60] rounded-2xl border border-brand-200 bg-white px-4 py-3 text-xs font-semibold text-brand-700 shadow-card-hover" role="status">
          ✔ {toast}
        </div>
      )}
    </div>
  );
}

// ------------------------------------------------------------------ pieces
const ACCOUNT_TONE: Record<TechnicianAccountStatus, string> = {
  Linked: "text-emerald-700",
  Invited: "text-sky-700",
  InvitationExpired: "text-rose-700",
  None: "text-amber-700",
};

/** Invite (or invite again): the technician gets a one-time link to set their own password. */
function InviteModal({ technician, onClose, onSubmit }: {
  technician: Technician;
  onClose: () => void;
  onSubmit: (email: string) => Promise<void>;
}) {
  const [email, setEmail] = useState(technician.invitedEmail ?? "");
  const { busy, error, setError, run } = useSubmit();
  const again = technician.accountStatus !== "None";
  const submit = () => {
    const value = email.trim();
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) {
      setError(t("Vui lòng nhập email hợp lệ của kỹ thuật viên."));
      return;
    }
    void run(() => onSubmit(value));
  };
  return (
    <Modal
      title={again ? t("Gửi lại lời mời") : t("Mời tạo tài khoản")}
      subtitle={`${technician.fullName} • ${technician.phone}`}
      onClose={onClose}
      footer={
        <>
          <button type="button" className={secondaryBtn} onClick={onClose}>{t("Huỷ")}</button>
          <button type="button" className={primaryBtn} disabled={busy} onClick={submit}>{busy ? t("Đang gửi...") : t("Gửi lời mời")}</button>
        </>
      }
    >
      {error && <Alert message={error} onClose={() => setError(null)} />}
      <p className="rounded-xl bg-slate-50 p-3 text-xs text-slate-500">
        {t("Kỹ thuật viên nhận email có liên kết dùng một lần, hiệu lực 7 ngày, để tự đặt mật khẩu. Bạn không đặt và không biết mật khẩu của họ. Nếu email đã là tài khoản kỹ thuật viên, hệ thống liên kết ngay mà không gửi email.")}
        {again && t(" Gửi lại sẽ làm liên kết cũ hết hiệu lực.")}
      </p>
      <label className="block text-xs font-bold text-slate-900">
        {t("Email của kỹ thuật viên")} <span className="text-rose-500">*</span>
        <input type="email" className={inputClass} value={email} onChange={(e) => setEmail(e.target.value)} placeholder="VD: tho.dien@gmail.com" autoFocus />
      </label>
    </Modal>
  );
}

function RevokeInvitationModal({ technician, onClose, onSubmit }: {
  technician: Technician;
  onClose: () => void;
  onSubmit: () => Promise<void>;
}) {
  const { busy, error, setError, run } = useSubmit();
  return (
    <Modal
      title={t("Thu hồi lời mời")}
      subtitle={technician.fullName}
      onClose={onClose}
      footer={
        <>
          <button type="button" className={secondaryBtn} onClick={onClose}>{t("Đóng")}</button>
          <button type="button" disabled={busy} onClick={() => void run(onSubmit)}
            className="inline-flex items-center justify-center rounded-xl bg-rose-600 px-4 py-2.5 text-xs font-bold text-white hover:bg-rose-700 disabled:opacity-50">
            {busy ? t("Đang thu hồi...") : t("Thu hồi lời mời")}
          </button>
        </>
      }
    >
      {error && <Alert message={error} onClose={() => setError(null)} />}
      <p className="text-xs text-slate-500">
        {t("Liên kết đã gửi tới")} <b className="text-slate-900">{technician.invitedEmail}</b> {t("sẽ không dùng được nữa. Bạn có thể mời lại bất cứ lúc nào.")}
      </p>
    </Modal>
  );
}

function initials(name: string): string {
  const parts = name.trim().split(/\s+/);
  return (parts.length > 1 ? parts[parts.length - 2][0] + parts[parts.length - 1][0] : parts[0]?.[0] ?? "?").toUpperCase();
}

function Kpi({ label, value, hint, tone }: { label: string; value: number; hint: string; tone: string }) {
  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <span className="text-xs font-bold uppercase tracking-wider text-slate-500">{label}</span>
      <div className={`mt-3 text-3xl font-extrabold ${tone}`}>{value}</div>
      <div className="mt-1 text-xs text-slate-500">{hint}</div>
    </div>
  );
}

function AvailabilityPill({ availability }: { availability: TechnicianAvailability }) {
  const style = { Available: "bg-emerald-50 text-emerald-700", Busy: "bg-amber-50 text-amber-700", Off: "bg-slate-100 text-slate-600" }[availability];
  return <span className={`inline-flex rounded-full px-2.5 py-1 text-[11px] font-bold ${style}`}>{AVAILABILITY_LABEL[availability]}</span>;
}

/** One pill per card: a stopped technician reads "Ngưng hoạt động"; an active one shows whether they are free. */
function StatePill({ status, availability }: { status: TechnicianStatus; availability: TechnicianAvailability }) {
  if (status !== "Active") {
    return <span className="inline-flex rounded-full bg-slate-100 px-2.5 py-1 text-[11px] font-bold text-slate-500">{STATUS_LABEL[status]}</span>;
  }
  return <AvailabilityPill availability={availability} />;
}

function Alert({ message, onClose }: { message: string; onClose?: () => void }) {
  return (
    <div className="flex items-start gap-2 rounded-xl border border-rose-200 bg-rose-50 p-3 text-xs text-rose-700" role="alert">
      <span className="flex-1">{message}</span>
      {onClose && <button type="button" onClick={onClose} className="font-bold" aria-label={t("Đóng")}>×</button>}
    </div>
  );
}

function Modal({ title, subtitle, onClose, children, footer }: {
  title: string; subtitle?: string; onClose: () => void; children: ReactNode; footer: ReactNode;
}) {
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm" onMouseDown={onClose}>
      <div className="flex max-h-[90vh] w-full max-w-md flex-col rounded-3xl border border-slate-200 bg-white shadow-2xl" onMouseDown={(e) => e.stopPropagation()} role="dialog" aria-modal="true">
        <div className="border-b border-slate-200 p-6 pb-4">
          <h3 className="text-lg font-bold text-slate-900">{title}</h3>
          {subtitle && <p className="mt-1 text-xs text-slate-500">{subtitle}</p>}
        </div>
        <div className="flex-1 space-y-3 overflow-y-auto p-6">{children}</div>
        <div className="flex justify-end gap-3 border-t border-slate-200 p-4 px-6">{footer}</div>
      </div>
    </div>
  );
}

function useSubmit() {
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const run = async (action: () => Promise<void>) => {
    setBusy(true);
    setError(null);
    try {
      await action();
    } catch (e) {
      setError(describeTechnicianError(e));
    } finally {
      setBusy(false);
    }
  };
  return { busy, error, setError, run };
}

/** UC-65 Add Technician / UC-67 Update Technician Information. */
function TechnicianFormModal({ initial, onClose, onSubmit }: {
  initial?: Technician; onClose: () => void; onSubmit: (input: TechnicianInput) => Promise<void>;
}) {
  const [fullName, setFullName] = useState(initial?.fullName ?? "");
  const [phone, setPhone] = useState(initial?.phone ?? "");
  const [specialty, setSpecialty] = useState(initial?.specialty ?? "");
  const [userEmail, setUserEmail] = useState("");
  const { busy, error, setError, run } = useSubmit();
  const submit = () => {
    if (!fullName.trim() || !phone.trim() || !specialty.trim()) {
      setError(t("Vui lòng nhập họ tên, số điện thoại và chuyên môn."));
      return;
    }
    void run(() => onSubmit({ fullName: fullName.trim(), phone: phone.trim(), specialty: specialty.trim(), userEmail: userEmail.trim() || undefined }));
  };
  return (
    <Modal
      title={initial ? t("Cập nhật kỹ thuật viên") : t("Thêm kỹ thuật viên")}
      subtitle={initial ? t("Thay đổi chỉ áp dụng cho thông tin liên hệ và chuyên môn; lịch sử phân công được giữ nguyên.") : t("Kỹ thuật viên sẽ được thêm vào đội ngũ của bạn.")}
      onClose={onClose}
      footer={
        <>
          <button type="button" className={secondaryBtn} onClick={onClose}>{t("Huỷ")}</button>
          <button type="button" className={primaryBtn} disabled={busy} onClick={submit}>{busy ? t("Đang lưu...") : t("Lưu")}</button>
        </>
      }
    >
      {error && <Alert message={error} />}
      <label className="block text-xs font-bold text-slate-900">{t("Họ và tên *")}
        <input className={inputClass} maxLength={150} value={fullName} onChange={(e) => setFullName(e.target.value)} placeholder={t("VD: Phạm Văn Sơn")} />
      </label>
      <label className="block text-xs font-bold text-slate-900">{t("Số điện thoại *")}
        <input className={inputClass} maxLength={20} value={phone} onChange={(e) => setPhone(e.target.value)} placeholder="VD: 0912345678" />
        <span className="mt-1 block text-[11px] font-normal text-slate-500">{t("8–15 chữ số, không trùng với kỹ thuật viên khác của bạn.")}</span>
      </label>
      <label className="block text-xs font-bold text-slate-900">{t("Chuyên môn *")}
        <input className={inputClass} list="specialty-options" maxLength={80} value={specialty} onChange={(e) => setSpecialty(e.target.value)} placeholder={t("VD: Điện")} />
        <datalist id="specialty-options">{SPECIALTY_SUGGESTIONS.map((s) => <option key={s} value={s}>{codeLabel(s)}</option>)}</datalist>
      </label>
      {!initial && (
        <label className="block text-xs font-bold text-slate-900">{t("Email tài khoản SmartLiving (tuỳ chọn)")}
          <input type="email" className={inputClass} value={userEmail} onChange={(e) => setUserEmail(e.target.value)} placeholder="VD: technician@smartliving.local" />
          <span className="mt-1 block text-[11px] font-normal text-slate-500">
            {t("Tài khoản phải được quản trị viên cấp vai trò Kỹ thuật viên trước. Nếu chưa liên kết tài khoản, kỹ thuật viên sẽ chưa thể nhận việc.")}
          </span>
        </label>
      )}
    </Modal>
  );
}

/** UC-69: deactivation is blocked by open work; reactivation needs the reviewed phone and specialty. */
function StatusModal({ technician, onClose, onSubmit }: {
  technician: Technician; onClose: () => void; onSubmit: (review?: { phone: string; specialty: string }) => Promise<void>;
}) {
  const activating = technician.status === "Inactive";
  const [phone, setPhone] = useState(technician.phone);
  const [specialty, setSpecialty] = useState(technician.specialty);
  const { busy, error, run } = useSubmit();
  return (
    <Modal
      title={activating ? t("Kích hoạt lại kỹ thuật viên") : t("Ngưng hoạt động kỹ thuật viên")}
      subtitle={technician.fullName}
      onClose={onClose}
      footer={
        <>
          <button type="button" className={secondaryBtn} onClick={onClose}>{t("Đóng")}</button>
          <button
            type="button"
            disabled={busy}
            onClick={() => void run(() => onSubmit(activating ? { phone: phone.trim(), specialty: specialty.trim() } : undefined))}
            className={activating ? primaryBtn : "inline-flex items-center rounded-xl bg-rose-600 px-4 py-2.5 text-xs font-bold text-white hover:bg-rose-700 disabled:opacity-50"}
          >
            {busy ? t("Đang lưu...") : activating ? t("Xác nhận kích hoạt") : t("Ngưng hoạt động")}
          </button>
        </>
      }
    >
      {error && <Alert message={error} />}
      {activating ? (
        <>
          <p className="text-xs text-slate-500">{t("Hãy xác nhận lại liên hệ và chuyên môn trước khi cho kỹ thuật viên nhận việc trở lại.")}</p>
          <label className="block text-xs font-bold text-slate-900">{t("Số điện thoại đã xác minh *")}
            <input className={inputClass} value={phone} onChange={(e) => setPhone(e.target.value)} />
          </label>
          <label className="block text-xs font-bold text-slate-900">{t("Chuyên môn đã xác minh *")}
            <input className={inputClass} list="specialty-review" value={specialty} onChange={(e) => setSpecialty(e.target.value)} />
            <datalist id="specialty-review">{SPECIALTY_SUGGESTIONS.map((s) => <option key={s} value={s}>{codeLabel(s)}</option>)}</datalist>
          </label>
        </>
      ) : (
        <p className="text-xs text-slate-500">
          {t("Kỹ thuật viên sẽ bị ẩn khỏi danh sách phân công. Không thể ngưng hoạt động khi còn việc chưa hoàn thành (hiện có")} <b>{technician.openTaskCount}</b> {t("việc đang mở).")}
        </p>
      )}
    </Modal>
  );
}

/** UC-66 details with the assignments still open. */
function DetailDrawer({ load, reloadKey, onClose }: { load: () => Promise<TechnicianDetail>; reloadKey: number; onClose: () => void }) {
  const [detail, setDetail] = useState<TechnicianDetail | null>(null);
  const [error, setError] = useState<string | null>(null);
  useEffect(() => {
    let cancelled = false;
    load().then((d) => !cancelled && setDetail(d)).catch((e) => !cancelled && setError(describeTechnicianError(e)));
    return () => {
      cancelled = true;
    };
  }, [reloadKey]); // `load` changes on every render; reload only when the roster changes
  const row5 = detail?.technician;
  return (
    <div className="fixed inset-0 z-40 flex justify-end bg-black/30" onMouseDown={onClose}>
      <aside className="flex h-full w-full max-w-xl flex-col bg-slate-50 shadow-2xl" onMouseDown={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between border-b border-slate-200 bg-white p-6">
          <div>
            <div className="text-lg font-bold text-slate-900">{row5?.fullName ?? t("Chi tiết kỹ thuật viên")}</div>
            {row5 && <div className="mt-1 text-xs text-slate-500">{codeLabel(row5.specialty)} • {row5.phone}</div>}
          </div>
          <button type="button" onClick={onClose} className="rounded-full p-1.5 text-xl leading-none text-slate-500 hover:bg-slate-50" aria-label={t("Đóng")}>×</button>
        </div>
        <div className="flex-1 space-y-5 overflow-y-auto p-6">
          {error && <Alert message={error} />}
          {!detail && !error && <p className="text-sm text-slate-500">{t("Đang tải...")}</p>}
          {row5 && detail && (
            <>
              <div className="flex flex-wrap gap-2"><StatePill status={row5.status} availability={row5.availability} /></div>
              <dl className="grid grid-cols-2 gap-3 rounded-2xl border border-slate-200 bg-white p-4 text-xs">
                <div><dt className="text-[11px] text-slate-500">{t("Tài khoản đăng nhập")}</dt><dd className="font-semibold">{row5.userId ? t("Đã liên kết") : t("Chưa liên kết")}</dd></div>
                <div><dt className="text-[11px] text-slate-500">{t("Việc đang mở")}</dt><dd className="font-semibold">{row5.openTaskCount}</dd></div>
                <div><dt className="text-[11px] text-slate-500">{t("Thêm vào lúc")}</dt><dd className="font-semibold">{formatDate(row5.createdAt)}</dd></div>
                <div><dt className="text-[11px] text-slate-500">{t("Cập nhật")}</dt><dd className="font-semibold">{formatDate(row5.updatedAt)}</dd></div>
              </dl>
              <section>
                <h4 className="mb-2 text-[11px] font-bold uppercase tracking-wider text-slate-500">{t("Phân công đang mở (")}{detail.openAssignments.length})</h4>
                {detail.openAssignments.length === 0 ? (
                  <p className="text-xs italic text-slate-500">{t("Không có việc nào đang mở.")}</p>
                ) : (
                  <ul className="space-y-2">
                    {detail.openAssignments.map((a) => (
                      <li key={a.id} className="rounded-2xl border border-slate-200 bg-white p-3 text-xs">
                        <div className="flex justify-between gap-2">
                          <span className="font-mono font-bold text-slate-900">{a.requestNo}</span>
                          <span className="rounded-full bg-amber-50 px-2 py-0.5 text-[11px] font-semibold text-amber-700">{PROGRESS_LABEL[a.progress] ?? a.progress}</span>
                        </div>
                        <div className="mt-1 font-semibold text-slate-900">{a.title}</div>
                        <div className="text-[11px] text-slate-500">{t("Phòng")} {a.roomCode} • {a.miniHouseName} {t("• giao lúc")} {formatDate(a.assignedAt)}</div>
                      </li>
                    ))}
                  </ul>
                )}
              </section>
            </>
          )}
        </div>
      </aside>
    </div>
  );
}

const formatDate = (value: string) => formatDateTime(value);
