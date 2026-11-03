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

const inputClass =
  "mt-1 w-full rounded-xl border border-[#D5E5DD] bg-white p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none";
const primaryBtn = "inline-flex items-center justify-center gap-1.5 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a] disabled:opacity-50";
const secondaryBtn = "inline-flex items-center justify-center gap-1.5 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6] disabled:opacity-50";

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
    available: list.filter((t) => t.status === "Active" && t.availability === "Available").length,
    busy: list.filter((t) => t.status === "Active" && t.availability !== "Available").length,
    inactive: list.filter((t) => t.status === "Inactive").length,
  };
  const set = (patch: Partial<TechnicianQuery>) => setQuery((q) => ({ ...q, ...patch }));

  return (
    <div className="space-y-6">
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="text-xs font-semibold uppercase tracking-wider text-[#18B878]">Vận hành & kỹ thuật</div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">Đội ngũ kỹ thuật viên</h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Quản lý chuyên môn, thông tin liên hệ, trạng thái sẵn sàng và khối lượng công việc của từng kỹ thuật viên.
          </p>
        </div>
        <div className="flex items-center gap-3">
          <Link to="/maintenance" className={secondaryBtn}>Điều phối bảo trì</Link>
          {isOwner && (
            <button type="button" onClick={() => setAdding(true)} className={primaryBtn}>
              <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor" strokeWidth={2}><path d="M12 4v16m8-8H4" /></svg>
              Thêm kỹ thuật viên
            </button>
          )}
        </div>
      </div>

      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <Kpi label="Tổng kỹ thuật viên" value={stats.total} hint="Theo bộ lọc hiện tại" tone="text-[#102A43]" />
        <Kpi label="Sẵn sàng nhận việc" value={stats.available} hint="Có thể nhận việc mới" tone="text-emerald-700" />
        <Kpi label="Đang bận hoặc nghỉ" value={stats.busy} hint="Tạm không nhận việc mới" tone="text-amber-700" />
        <Kpi label="Ngưng hoạt động" value={stats.inactive} hint="Ẩn khỏi danh sách phân công" tone="text-slate-600" />
      </div>

      <div className="grid grid-cols-1 gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm sm:grid-cols-2 lg:grid-cols-4">
        <label className="text-[11px] font-bold text-[#60758A]">Tìm theo tên / SĐT
          <input className={inputClass} value={query.search ?? ""} onChange={(e) => set({ search: e.target.value })} placeholder="VD: Nước, 0900..." />
        </label>
        <label className="text-[11px] font-bold text-[#60758A]">Chuyên môn
          <input className={inputClass} list="specialties" value={query.specialty ?? ""} onChange={(e) => set({ specialty: e.target.value })} placeholder="Tất cả" />
        </label>
        <label className="text-[11px] font-bold text-[#60758A]">Trạng thái
          <select className={inputClass} value={query.status ?? ""} onChange={(e) => set({ status: e.target.value as TechnicianStatus | "" })}>
            <option value="">Tất cả</option>
            {(["Active", "Inactive"] as TechnicianStatus[]).map((s) => <option key={s} value={s}>{STATUS_LABEL[s]}</option>)}
          </select>
        </label>
        <label className="text-[11px] font-bold text-[#60758A]">Sẵn sàng
          <select className={inputClass} value={query.availability ?? ""} onChange={(e) => set({ availability: e.target.value as TechnicianAvailability | "" })}>
            <option value="">Tất cả</option>
            {(["Available", "Busy", "Off"] as TechnicianAvailability[]).map((a) => <option key={a} value={a}>{AVAILABILITY_LABEL[a]}</option>)}
          </select>
        </label>
        <datalist id="specialties">{SPECIALTY_SUGGESTIONS.map((s) => <option key={s} value={s} />)}</datalist>
      </div>

      {error && <Alert message={error} onClose={() => setError(null)} />}

      {technicians === null ? (
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-8 text-center text-sm text-[#60758A]">Đang tải danh sách kỹ thuật viên...</div>
      ) : list.length === 0 ? (
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-12 text-center">
          <p className="text-sm font-semibold text-[#102A43]">Không có kỹ thuật viên phù hợp</p>
          <p className="mt-1 text-xs text-[#60758A]">Thử đổi bộ lọc hoặc thêm kỹ thuật viên mới.</p>
        </div>
      ) : (
        <>
        <div className="grid grid-cols-1 gap-5 md:grid-cols-2">
          {technicianPage.items.map((t) => (
            <div key={t.id} className={`flex flex-col justify-between rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-sm transition-all hover:shadow-md ${t.status === "Inactive" ? "opacity-70" : ""}`}>
              <div>
                <div className="flex items-start justify-between gap-3">
                  <div className="flex items-center gap-4">
                    <div className="flex h-14 w-14 shrink-0 items-center justify-center rounded-2xl bg-[#DDF5EA] text-lg font-extrabold text-[#126B57]">
                      {initials(t.fullName)}
                    </div>
                    <div>
                      <h3 className="text-base font-bold text-[#102A43]">{t.fullName}</h3>
                      <p className="mt-0.5 text-xs text-[#60758A]">Điện thoại: {t.phone}</p>
                      <span className="mt-1 inline-block rounded-md bg-[#EEF7F2] px-2 py-0.5 text-[11px] font-bold text-[#126B57]">{t.specialty}</span>
                    </div>
                  </div>
                  <div className="flex flex-col items-end gap-1">
                    <AvailabilityPill availability={t.availability} />
                    <StatusPill status={t.status} />
                  </div>
                </div>
                <div className="mt-5 grid grid-cols-3 gap-3 rounded-2xl border border-[#E1E9E6] bg-[#F8FAF9] p-3 text-xs">
                  <div><span className="text-[11px] text-[#60758A]">Việc đang mở</span><p className="font-bold text-[#102A43]">{t.openTaskCount}</p></div>
                  <div><span className="text-[11px] text-[#60758A]">Đánh giá</span><p className="font-bold text-[#102A43]">{t.rating !== null ? `⭐ ${t.rating}` : "—"}</p></div>
                  <div><span className="text-[11px] text-[#60758A]">Tài khoản</span><p className={`font-bold ${ACCOUNT_TONE[t.accountStatus]}`}>{ACCOUNT_STATUS_LABEL[t.accountStatus]}</p></div>
                </div>
                {t.invitedEmail && (t.accountStatus === "Invited" || t.accountStatus === "InvitationExpired") && (
                  <p className="mt-2 text-[11px] text-[#60758A]">
                    Đã mời <b className="text-[#102A43]">{t.invitedEmail}</b>
                    {t.accountStatus === "Invited" && t.invitationExpiresAt ? ` • hết hạn ${formatDate(t.invitationExpiresAt)}` : " • lời mời đã hết hạn, hãy gửi lại"}
                  </p>
                )}
              </div>
              <div className="mt-5 flex flex-wrap items-center justify-end gap-2 border-t border-slate-100 pt-4">
                <button type="button" onClick={() => setDetailId(t.id)} className="rounded-xl border border-[#D5E5DD] bg-white px-3 py-1.5 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]">Chi tiết</button>
                {isOwner && (
                  <>
                    {t.status === "Active" && t.accountStatus !== "Linked" && (
                      <button type="button" onClick={() => setInviteTarget(t)} className="rounded-xl border border-[#18B878] bg-[#EEF7F2] px-3 py-1.5 text-xs font-bold text-[#126B57] hover:bg-[#DDF5EA]">
                        {t.accountStatus === "None" ? "Mời tạo tài khoản" : "Gửi lại lời mời"}
                      </button>
                    )}
                    {t.accountStatus === "Invited" && (
                      <button type="button" onClick={() => setRevokeTarget(t)} className="rounded-xl border border-[#D5E5DD] bg-white px-3 py-1.5 text-xs font-bold text-rose-700 hover:bg-rose-50">Thu hồi lời mời</button>
                    )}
                    <button type="button" onClick={() => setEditTarget(t)} className="rounded-xl border border-[#D5E5DD] bg-white px-3 py-1.5 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]">Sửa</button>
                    <button
                      type="button"
                      onClick={() => setStatusTarget(t)}
                      className={`rounded-xl px-3 py-1.5 text-xs font-bold text-white ${t.status === "Active" ? "bg-rose-600 hover:bg-rose-700" : "bg-[#18B878] hover:bg-[#15a26a]"}`}
                    >
                      {t.status === "Active" ? "Ngưng hoạt động" : "Kích hoạt lại"}
                    </button>
                  </>
                )}
              </div>
            </div>
          ))}
        </div>
        <Pagination state={technicianPage} unit="kỹ thuật viên" />
        </>
      )}

      {adding && (
        <TechnicianFormModal
          onClose={() => setAdding(false)}
          onSubmit={async (input) => {
            const created = await api.create(input);
            setAdding(false);
            done(`Đã thêm ${created.technician.fullName}.`);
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
            done(`Đã cập nhật ${input.fullName}. Lịch sử phân công vẫn được giữ nguyên.`);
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
            done(next === "Active" ? `Đã kích hoạt lại ${statusTarget.fullName}.` : `${statusTarget.fullName} đã ngưng hoạt động.`);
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
              ? `${email} đã có tài khoản kỹ thuật viên nên được liên kết ngay với ${inviteTarget.fullName}.`
              : result.emailSent
                ? `Đã gửi lời mời tới ${email}. Liên kết có hiệu lực 7 ngày.`
                : `Đã tạo lời mời nhưng chưa gửi được email tới ${email}. Hãy bấm "Gửi lại lời mời".`);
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
            done(`Đã thu hồi lời mời của ${revokeTarget.fullName}. Liên kết cũ không còn dùng được.`);
          }}
        />
      )}
      {detailId && <DetailDrawer load={() => api.get(detailId)} reloadKey={reloadKey} onClose={() => setDetailId(null)} />}

      {toast && (
        <div className="fixed bottom-6 right-6 z-[60] rounded-2xl border border-[#BFE8D5] bg-white px-4 py-3 text-xs font-semibold text-[#126B57] shadow-card-hover" role="status">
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
      setError("Vui lòng nhập email hợp lệ của kỹ thuật viên.");
      return;
    }
    void run(() => onSubmit(value));
  };
  return (
    <Modal
      title={again ? "Gửi lại lời mời" : "Mời tạo tài khoản"}
      subtitle={`${technician.fullName} • ${technician.phone}`}
      onClose={onClose}
      footer={
        <>
          <button type="button" className={secondaryBtn} onClick={onClose}>Huỷ</button>
          <button type="button" className={primaryBtn} disabled={busy} onClick={submit}>{busy ? "Đang gửi..." : "Gửi lời mời"}</button>
        </>
      }
    >
      {error && <Alert message={error} onClose={() => setError(null)} />}
      <p className="rounded-xl bg-[#F8FAF9] p-3 text-xs text-[#60758A]">
        Kỹ thuật viên nhận email có liên kết dùng một lần, hiệu lực 7 ngày, để tự đặt mật khẩu. Bạn không đặt và không biết mật khẩu của họ.
        Nếu email đã là tài khoản kỹ thuật viên, hệ thống liên kết ngay mà không gửi email.
        {again && " Gửi lại sẽ làm liên kết cũ hết hiệu lực."}
      </p>
      <label className="block text-xs font-bold text-[#102A43]">
        Email của kỹ thuật viên <span className="text-rose-500">*</span>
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
      title="Thu hồi lời mời"
      subtitle={technician.fullName}
      onClose={onClose}
      footer={
        <>
          <button type="button" className={secondaryBtn} onClick={onClose}>Đóng</button>
          <button type="button" disabled={busy} onClick={() => void run(onSubmit)}
            className="inline-flex items-center justify-center rounded-xl bg-rose-600 px-4 py-2.5 text-xs font-bold text-white hover:bg-rose-700 disabled:opacity-50">
            {busy ? "Đang thu hồi..." : "Thu hồi lời mời"}
          </button>
        </>
      }
    >
      {error && <Alert message={error} onClose={() => setError(null)} />}
      <p className="text-xs text-[#60758A]">
        Liên kết đã gửi tới <b className="text-[#102A43]">{technician.invitedEmail}</b> sẽ không dùng được nữa. Bạn có thể mời lại bất cứ lúc nào.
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
    <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
      <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">{label}</span>
      <div className={`mt-3 text-3xl font-extrabold ${tone}`}>{value}</div>
      <div className="mt-1 text-xs text-[#60758A]">{hint}</div>
    </div>
  );
}

function AvailabilityPill({ availability }: { availability: TechnicianAvailability }) {
  const style = { Available: "bg-emerald-50 text-emerald-700", Busy: "bg-amber-50 text-amber-700", Off: "bg-slate-100 text-slate-600" }[availability];
  return <span className={`inline-flex rounded-full px-2.5 py-1 text-[11px] font-bold ${style}`}>{AVAILABILITY_LABEL[availability]}</span>;
}

function StatusPill({ status }: { status: TechnicianStatus }) {
  return (
    <span className={`inline-flex rounded-full px-2.5 py-1 text-[11px] font-semibold ${status === "Active" ? "bg-[#DDF5EA] text-[#126B57]" : "bg-rose-50 text-rose-700"}`}>
      {STATUS_LABEL[status]}
    </span>
  );
}

function Alert({ message, onClose }: { message: string; onClose?: () => void }) {
  return (
    <div className="flex items-start gap-2 rounded-xl border border-rose-200 bg-rose-50 p-3 text-xs text-rose-700" role="alert">
      <span className="flex-1">{message}</span>
      {onClose && <button type="button" onClick={onClose} className="font-bold" aria-label="Đóng">×</button>}
    </div>
  );
}

function Modal({ title, subtitle, onClose, children, footer }: {
  title: string; subtitle?: string; onClose: () => void; children: ReactNode; footer: ReactNode;
}) {
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm" onMouseDown={onClose}>
      <div className="flex max-h-[90vh] w-full max-w-md flex-col rounded-3xl border border-[#E1E9E6] bg-white shadow-2xl" onMouseDown={(e) => e.stopPropagation()} role="dialog" aria-modal="true">
        <div className="border-b border-[#E1E9E6] p-6 pb-4">
          <h3 className="text-lg font-bold text-[#102A43]">{title}</h3>
          {subtitle && <p className="mt-1 text-xs text-[#60758A]">{subtitle}</p>}
        </div>
        <div className="flex-1 space-y-3 overflow-y-auto p-6">{children}</div>
        <div className="flex justify-end gap-3 border-t border-[#E1E9E6] p-4 px-6">{footer}</div>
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
      setError("Vui lòng nhập họ tên, số điện thoại và chuyên môn.");
      return;
    }
    void run(() => onSubmit({ fullName: fullName.trim(), phone: phone.trim(), specialty: specialty.trim(), userEmail: userEmail.trim() || undefined }));
  };
  return (
    <Modal
      title={initial ? "Cập nhật kỹ thuật viên" : "Thêm kỹ thuật viên"}
      subtitle={initial ? "Thay đổi chỉ áp dụng cho thông tin liên hệ và chuyên môn; lịch sử phân công được giữ nguyên." : "Kỹ thuật viên sẽ được thêm vào đội ngũ của bạn."}
      onClose={onClose}
      footer={
        <>
          <button type="button" className={secondaryBtn} onClick={onClose}>Huỷ</button>
          <button type="button" className={primaryBtn} disabled={busy} onClick={submit}>{busy ? "Đang lưu..." : "Lưu"}</button>
        </>
      }
    >
      {error && <Alert message={error} />}
      <label className="block text-xs font-bold text-[#102A43]">Họ và tên *
        <input className={inputClass} maxLength={150} value={fullName} onChange={(e) => setFullName(e.target.value)} placeholder="VD: Phạm Văn Sơn" />
      </label>
      <label className="block text-xs font-bold text-[#102A43]">Số điện thoại *
        <input className={inputClass} maxLength={20} value={phone} onChange={(e) => setPhone(e.target.value)} placeholder="VD: 0912345678" />
        <span className="mt-1 block text-[11px] font-normal text-[#8C9BA8]">8–15 chữ số, không trùng với kỹ thuật viên khác của bạn.</span>
      </label>
      <label className="block text-xs font-bold text-[#102A43]">Chuyên môn *
        <input className={inputClass} list="specialty-options" maxLength={80} value={specialty} onChange={(e) => setSpecialty(e.target.value)} placeholder="VD: Điện" />
        <datalist id="specialty-options">{SPECIALTY_SUGGESTIONS.map((s) => <option key={s} value={s} />)}</datalist>
      </label>
      {!initial && (
        <label className="block text-xs font-bold text-[#102A43]">Email tài khoản SmartLiving (tuỳ chọn)
          <input type="email" className={inputClass} value={userEmail} onChange={(e) => setUserEmail(e.target.value)} placeholder="VD: technician@smartliving.local" />
          <span className="mt-1 block text-[11px] font-normal text-[#8C9BA8]">
            Tài khoản phải được quản trị viên cấp vai trò Kỹ thuật viên trước. Nếu chưa liên kết tài khoản, kỹ thuật viên sẽ chưa thể nhận việc.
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
      title={activating ? "Kích hoạt lại kỹ thuật viên" : "Ngưng hoạt động kỹ thuật viên"}
      subtitle={technician.fullName}
      onClose={onClose}
      footer={
        <>
          <button type="button" className={secondaryBtn} onClick={onClose}>Đóng</button>
          <button
            type="button"
            disabled={busy}
            onClick={() => void run(() => onSubmit(activating ? { phone: phone.trim(), specialty: specialty.trim() } : undefined))}
            className={activating ? primaryBtn : "inline-flex items-center rounded-xl bg-rose-600 px-4 py-2.5 text-xs font-bold text-white hover:bg-rose-700 disabled:opacity-50"}
          >
            {busy ? "Đang lưu..." : activating ? "Xác nhận kích hoạt" : "Ngưng hoạt động"}
          </button>
        </>
      }
    >
      {error && <Alert message={error} />}
      {activating ? (
        <>
          <p className="text-xs text-[#60758A]">Hãy xác nhận lại liên hệ và chuyên môn trước khi cho kỹ thuật viên nhận việc trở lại.</p>
          <label className="block text-xs font-bold text-[#102A43]">Số điện thoại đã xác minh *
            <input className={inputClass} value={phone} onChange={(e) => setPhone(e.target.value)} />
          </label>
          <label className="block text-xs font-bold text-[#102A43]">Chuyên môn đã xác minh *
            <input className={inputClass} list="specialty-review" value={specialty} onChange={(e) => setSpecialty(e.target.value)} />
            <datalist id="specialty-review">{SPECIALTY_SUGGESTIONS.map((s) => <option key={s} value={s} />)}</datalist>
          </label>
        </>
      ) : (
        <p className="text-xs text-[#60758A]">
          Kỹ thuật viên sẽ bị ẩn khỏi danh sách phân công. Không thể ngưng hoạt động khi còn việc chưa hoàn thành
          (hiện có <b>{technician.openTaskCount}</b> việc đang mở).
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
  const t = detail?.technician;
  return (
    <div className="fixed inset-0 z-40 flex justify-end bg-black/30" onMouseDown={onClose}>
      <aside className="flex h-full w-full max-w-xl flex-col bg-[#F8FAF9] shadow-2xl" onMouseDown={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between border-b border-[#E1E9E6] bg-white p-6">
          <div>
            <div className="text-lg font-bold text-[#102A43]">{t?.fullName ?? "Chi tiết kỹ thuật viên"}</div>
            {t && <div className="mt-1 text-xs text-[#60758A]">{t.specialty} • {t.phone}</div>}
          </div>
          <button type="button" onClick={onClose} className="rounded-full p-1.5 text-xl leading-none text-[#60758A] hover:bg-[#F4F8F6]" aria-label="Đóng">×</button>
        </div>
        <div className="flex-1 space-y-5 overflow-y-auto p-6">
          {error && <Alert message={error} />}
          {!detail && !error && <p className="text-sm text-[#60758A]">Đang tải...</p>}
          {t && detail && (
            <>
              <div className="flex flex-wrap gap-2"><AvailabilityPill availability={t.availability} /><StatusPill status={t.status} /></div>
              <dl className="grid grid-cols-2 gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 text-xs">
                <div><dt className="text-[11px] text-[#60758A]">Tài khoản đăng nhập</dt><dd className="font-semibold">{t.userId ? "Đã liên kết" : "Chưa liên kết"}</dd></div>
                <div><dt className="text-[11px] text-[#60758A]">Việc đang mở</dt><dd className="font-semibold">{t.openTaskCount}</dd></div>
                <div><dt className="text-[11px] text-[#60758A]">Thêm vào lúc</dt><dd className="font-semibold">{formatDate(t.createdAt)}</dd></div>
                <div><dt className="text-[11px] text-[#60758A]">Cập nhật</dt><dd className="font-semibold">{formatDate(t.updatedAt)}</dd></div>
              </dl>
              <section>
                <h4 className="mb-2 text-[11px] font-bold uppercase tracking-wider text-[#60758A]">Phân công đang mở ({detail.openAssignments.length})</h4>
                {detail.openAssignments.length === 0 ? (
                  <p className="text-xs italic text-[#8C9BA8]">Không có việc nào đang mở.</p>
                ) : (
                  <ul className="space-y-2">
                    {detail.openAssignments.map((a) => (
                      <li key={a.id} className="rounded-2xl border border-[#E1E9E6] bg-white p-3 text-xs">
                        <div className="flex justify-between gap-2">
                          <span className="font-mono font-bold text-[#102A43]">{a.requestNo}</span>
                          <span className="rounded-full bg-amber-50 px-2 py-0.5 text-[11px] font-semibold text-amber-700">{PROGRESS_LABEL[a.progress] ?? a.progress}</span>
                        </div>
                        <div className="mt-1 font-semibold text-[#102A43]">{a.title}</div>
                        <div className="text-[11px] text-[#60758A]">Phòng {a.roomCode} • {a.miniHouseName} • giao lúc {formatDate(a.assignedAt)}</div>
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

function formatDate(value: string): string {
  const date = new Date(/Z$|[+-]\d\d:\d\d$/.test(value) ? value : `${value}Z`);
  return Number.isNaN(date.getTime()) ? "—" : date.toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" });
}
