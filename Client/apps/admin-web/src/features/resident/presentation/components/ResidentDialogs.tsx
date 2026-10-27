import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { BedDouble, FileText, Pencil, UserMinus, UserPlus, X } from "lucide-react";
import { useAuth } from "../../../auth";
import { residentApi, ResidentApiError } from "../../data/datasources/residentApi";
import {
  CONTRACT_STATUS_LABEL,
  GENDER_LABEL,
  OCCUPANCY_STATUS_LABEL,
  RESIDENT_STATUS_LABEL,
  type ResidentDetail,
  type ResidentGender,
  type ResidentItem,
  type SaveResidentPayload,
} from "../../domain/entities/resident";

export const field =
  "mt-1 w-full rounded-lg border bg-white px-3 py-2 text-sm text-slate-900 focus:outline-none focus:ring-2";
const fieldTone = (invalid: boolean) =>
  invalid ? "border-rose-400 focus:ring-rose-100" : "border-slate-300 focus:border-blue-500 focus:ring-blue-100";

export const formatDate = (iso: string | null) => (iso ? new Date(`${iso.slice(0, 10)}T00:00:00`).toLocaleDateString("vi-VN") : "—");

export function ResidentStatusBadge({ status }: { status: ResidentItem["status"] }) {
  const tone = status === "Active" ? "bg-emerald-50 text-emerald-700 ring-emerald-200" : "bg-slate-100 text-slate-600 ring-slate-200";
  return <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset ${tone}`}>{RESIDENT_STATUS_LABEL[status]}</span>;
}

/** Modal shell: Escape, Cancel or a click outside closes it without saving. */
export function Dialog({ title, icon, children, onClose, wide = false }: {
  title: string; icon?: ReactNode; children: ReactNode; onClose: () => void; wide?: boolean;
}) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm" onMouseDown={onClose}>
      <div role="dialog" aria-modal="true" aria-label={title}
        className={`max-h-[92vh] w-full overflow-y-auto rounded-2xl bg-white p-6 shadow-2xl ${wide ? "max-w-2xl" : "max-w-md"}`}
        onMouseDown={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between gap-4">
          <h2 className="flex items-center gap-2 text-lg font-bold text-slate-900">{icon}{title}</h2>
          <button type="button" onClick={onClose} aria-label="Đóng" className="rounded-lg p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600">
            <X className="h-4 w-4" />
          </button>
        </div>
        <div className="mt-4">{children}</div>
      </div>
    </div>
  );
}

const EMPTY: SaveResidentPayload = { fullName: "", identityNo: "", phone: "", email: "", dateOfBirth: "", hometownAddress: "", emergencyContactName: "", emergencyContactPhone: "", accountEmail: "" };

const fromItem = (r: ResidentItem): SaveResidentPayload => ({
  fullName: r.fullName,
  identityNo: r.identityNo,
  phone: r.phone ?? "",
  email: r.email ?? "",
  dateOfBirth: r.dateOfBirth ?? "",
  gender: r.gender ?? undefined,
  hometownAddress: r.hometownAddress ?? "",
  emergencyContactName: r.emergencyContactName ?? "",
  emergencyContactPhone: r.emergencyContactPhone ?? "",
  accountEmail: r.accountEmail ?? "",
});

/** UC-21 add / UC-23 update. The API's field error is shown under that input. */
export function ResidentFormDialog({ resident, onClose, onSaved }: {
  resident?: ResidentItem;
  onClose: () => void;
  onSaved: (resident: ResidentItem) => void;
}) {
  const { getAccessToken } = useAuth();
  const [form, setForm] = useState<SaveResidentPayload>(resident ? fromItem(resident) : EMPTY);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<{ message: string; field: string | null }>();
  const set = (key: keyof SaveResidentPayload) => (e: { target: { value: string } }) => {
    setForm((f) => ({ ...f, [key]: e.target.value }));
    if (error?.field === key) setError(undefined);
  };

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      onSaved(resident ? await residentApi.update(token, resident.id, form) : await residentApi.create(token, form));
    } catch (err) {
      setError({ message: (err as Error).message, field: err instanceof ResidentApiError ? err.field : null });
    } finally {
      setBusy(false);
    }
  }

  const input = (key: keyof SaveResidentPayload, label: string, props: Record<string, unknown> = {}) => (
    <label className="block font-medium text-slate-700">
      {label}
      <input value={(form[key] as string) ?? ""} onChange={set(key)} aria-invalid={error?.field === key} className={`${field} ${fieldTone(error?.field === key)}`} {...props} />
      {error?.field === key && <span className="mt-1 block text-xs font-normal text-rose-600">{error.message}</span>}
    </label>
  );

  return (
    <Dialog title={resident ? "Sửa thông tin cư dân" : "Thêm cư dân"} icon={<UserPlus className="h-5 w-5 text-blue-600" />} onClose={onClose} wide>
      <form onSubmit={submit} className="space-y-4 text-sm" noValidate>
        <div className="grid gap-4 sm:grid-cols-2">
          {input("fullName", "Họ và tên", { required: true, maxLength: 150, autoFocus: true })}
          {input("identityNo", "Số CCCD", { required: true, inputMode: "numeric", maxLength: 12, placeholder: "12 chữ số" })}
          {input("phone", "Số điện thoại", { type: "tel", placeholder: "0912345678" })}
          {input("email", "Email", { type: "email" })}
          {input("dateOfBirth", "Ngày sinh", { type: "date" })}
          <label className="block font-medium text-slate-700">
            Giới tính
            <select value={form.gender ?? ""} onChange={(e) => setForm((f) => ({ ...f, gender: (e.target.value || undefined) as ResidentGender | undefined }))}
              className={`${field} ${fieldTone(error?.field === "gender")}`}>
              <option value="">Không chọn</option>
              {(Object.keys(GENDER_LABEL) as ResidentGender[]).map((g) => <option key={g} value={g}>{GENDER_LABEL[g]}</option>)}
            </select>
          </label>
        </div>
        {input("hometownAddress", "Quê quán", { maxLength: 300, placeholder: "Ví dụ: Vĩnh Long" })}
        <div className="grid gap-4 sm:grid-cols-2">
          {input("emergencyContactName", "Người liên hệ khẩn cấp", { maxLength: 150 })}
          {input("emergencyContactPhone", "SĐT người liên hệ", { type: "tel" })}
        </div>
        {input("accountEmail", "Email tài khoản app SmartLiving (nếu có)", { type: "email", placeholder: "Để cư dân xem hoá đơn và báo sửa chữa trên điện thoại" })}
        {error && !error.field && <p role="alert" className="rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-rose-700">{error.message}</p>}
        <div className="flex justify-end gap-2 pt-2">
          <button type="button" onClick={onClose} disabled={busy} className="rounded-lg border border-slate-300 px-4 py-2 font-semibold text-slate-700 hover:bg-slate-50">Huỷ</button>
          <button type="submit" disabled={busy} className="rounded-lg bg-blue-600 px-4 py-2 font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
            {busy ? "Đang lưu…" : resident ? "Lưu thay đổi" : "Thêm cư dân"}
          </button>
        </div>
      </form>
    </Dialog>
  );
}

/** UC-22 detail with stays and contracts; UC-23 / UC-24 actions for an active resident. */
export function ResidentDetailDialog({ residentId, onClose, onChanged }: {
  residentId: string;
  onClose: () => void;
  onChanged: (message: string) => void;
}) {
  const { getAccessToken } = useAuth();
  const [detail, setDetail] = useState<ResidentDetail | null>(null);
  const [error, setError] = useState<string>();
  const [editing, setEditing] = useState(false);
  const [confirmRemove, setConfirmRemove] = useState(false);
  const [busy, setBusy] = useState(false);
  const [removeError, setRemoveError] = useState<string>();

  useEffect(() => {
    let mounted = true;
    (async () => {
      try {
        const token = await getAccessToken();
        if (token && mounted) setDetail(await residentApi.get(token, residentId));
      } catch (e) {
        if (mounted) setError((e as Error).message);
      }
    })();
    return () => {
      mounted = false;
    };
  }, [residentId, getAccessToken]);

  async function remove() {
    setBusy(true);
    setRemoveError(undefined);
    try {
      const token = await getAccessToken();
      if (!token || !detail) return;
      await residentApi.deactivate(token, residentId);
      onChanged(`${detail.resident.fullName} đã chuyển sang ngưng hoạt động.`);
    } catch (e) {
      setRemoveError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  const r = detail?.resident;
  return (
    <Dialog title={r ? r.fullName : "Cư dân"} onClose={onClose} wide>
      {error && <p role="alert" className="rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-700">{error}</p>}
      {!detail && !error && <div className="h-40 animate-pulse rounded-xl bg-slate-100" />}
      {detail && r && (
        <div className="space-y-6 text-sm">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <ResidentStatusBadge status={r.status} />
            {r.status === "Active" && (
              <div className="flex gap-2">
                <button type="button" onClick={() => setEditing(true)} className="inline-flex items-center gap-1.5 rounded-lg border border-slate-200 px-3 py-2 font-semibold text-slate-700 hover:bg-slate-50">
                  <Pencil className="h-4 w-4" aria-hidden="true" /> Sửa
                </button>
                <button type="button" onClick={() => { setConfirmRemove(true); setRemoveError(undefined); }} className="inline-flex items-center gap-1.5 rounded-lg border border-rose-200 px-3 py-2 font-semibold text-rose-700 hover:bg-rose-50">
                  <UserMinus className="h-4 w-4" aria-hidden="true" /> Ngưng hoạt động
                </button>
              </div>
            )}
          </div>

          <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
            <Info label="Số CCCD" value={r.identityNo} />
            <Info label="Số điện thoại" value={r.phone} />
            <Info label="Email" value={r.email} />
            <Info label="Ngày sinh" value={r.dateOfBirth ? formatDate(r.dateOfBirth) : null} />
            <Info label="Giới tính" value={r.gender ? GENDER_LABEL[r.gender] : null} />
            <Info label="Quê quán" value={r.hometownAddress} />
            <Info label="Liên hệ khẩn cấp" value={r.emergencyContactName ? `${r.emergencyContactName}${r.emergencyContactPhone ? ` · ${r.emergencyContactPhone}` : ""}` : null} />
            <Info label="Tài khoản app" value={r.accountEmail ?? "Chưa liên kết"} />
          </dl>

          <section>
            <h3 className="flex items-center gap-2 font-semibold text-slate-900"><BedDouble className="h-4 w-4 text-slate-400" aria-hidden="true" /> Lịch sử lưu trú</h3>
            {detail.stays.length === 0 ? (
              <p className="mt-2 text-slate-500">Chưa được xếp phòng.</p>
            ) : (
              <ul className="mt-2 divide-y divide-slate-100 rounded-xl border border-slate-200">
                {detail.stays.map((s) => (
                  <li key={s.occupancyId} className="flex flex-wrap items-center justify-between gap-2 px-4 py-2.5">
                    <span className="font-medium text-slate-900">{s.miniHouseName} · {s.roomCode}{s.isRepresentative ? " · đại diện phòng" : ""}</span>
                    <span className="text-slate-500">{formatDate(s.checkInDate)} – {s.checkOutDate ? formatDate(s.checkOutDate) : "nay"} · {OCCUPANCY_STATUS_LABEL[s.status] ?? s.status}</span>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section>
            <h3 className="flex items-center gap-2 font-semibold text-slate-900"><FileText className="h-4 w-4 text-slate-400" aria-hidden="true" /> Hợp đồng</h3>
            {detail.contracts.length === 0 ? (
              <p className="mt-2 text-slate-500">Chưa đứng tên hợp đồng nào.</p>
            ) : (
              <ul className="mt-2 divide-y divide-slate-100 rounded-xl border border-slate-200">
                {detail.contracts.map((c) => (
                  <li key={c.contractId} className="flex flex-wrap items-center justify-between gap-2 px-4 py-2.5">
                    <span className="font-medium text-slate-900">{c.contractNo} · phòng {c.roomCode}</span>
                    <span className="text-slate-500">{formatDate(c.startDate)} – {formatDate(c.endDate)} · {CONTRACT_STATUS_LABEL[c.status] ?? c.status}</span>
                  </li>
                ))}
              </ul>
            )}
          </section>
        </div>
      )}

      {editing && r && (
        <ResidentFormDialog resident={r} onClose={() => setEditing(false)} onSaved={(saved) => { setEditing(false); onChanged(`Đã cập nhật thông tin ${saved.fullName}.`); }} />
      )}
      {confirmRemove && r && (
        <Dialog title={`Ngưng hoạt động ${r.fullName}?`} icon={<UserMinus className="h-5 w-5 text-rose-600" />} onClose={() => setConfirmRemove(false)}>
          <p className="text-sm text-slate-600">
            Cư dân sẽ không còn trong danh sách xếp phòng và lập hợp đồng. Lịch sử lưu trú, hoá đơn và sửa chữa vẫn được giữ lại.
          </p>
          {removeError && <p role="alert" className="mt-4 rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-700">{removeError}</p>}
          <div className="mt-6 flex justify-end gap-2 text-sm">
            <button type="button" onClick={() => setConfirmRemove(false)} disabled={busy} className="rounded-lg border border-slate-300 px-4 py-2 font-semibold text-slate-700 hover:bg-slate-50">Huỷ</button>
            <button type="button" onClick={remove} disabled={busy} className="rounded-lg bg-rose-600 px-4 py-2 font-semibold text-white hover:bg-rose-700 disabled:opacity-50">
              {busy ? "Đang xử lý…" : "Ngưng hoạt động"}
            </button>
          </div>
        </Dialog>
      )}
    </Dialog>
  );
}

function Info({ label, value }: { label: string; value: string | null }) {
  return (
    <div>
      <dt className="text-xs font-medium text-slate-500">{label}</dt>
      <dd className="mt-0.5 font-medium text-slate-900">{value || "—"}</dd>
    </div>
  );
}
