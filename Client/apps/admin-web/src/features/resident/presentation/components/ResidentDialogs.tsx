import { ErrorToast } from "../../../../shared/ui/Toaster";
import { useEffect, useState, type FormEvent, type ReactNode } from "react";
import { BedDouble, FileText, History, KeyRound, Pencil, UserMinus, UserPlus, X } from "lucide-react";
import { useAuth } from "../../../auth";
import { residentApi, ResidentApiError } from "../../data/datasources/residentApi";
import {
  CONTRACT_STATUS_LABEL,
  GENDER_LABEL,
  OCCUPANCY_STATUS_LABEL,
  RESIDENT_STATUS_LABEL,
  type IssuedAccount,
  type ResidentDetail,
  type ResidentGender,
  type ResidentItem,
  type ResidentRoomOption,
  type SaveResidentPayload,
} from "../../domain/entities/resident";
import { formatDate as formatDay, formatDateTime, todayInVietnam } from "../../../../shared/lib/format";
import { RESIDENT_EVENT_LABEL } from "../../../../shared/lib/residentHistory";
import { t } from "../../../../shared/i18n/language";

export const field =
  "mt-1 w-full rounded-lg border bg-white px-3 py-2 text-sm text-slate-900 focus:outline-none focus:ring-2";
const fieldTone = (invalid: boolean) =>
  invalid ? "border-rose-400 focus:ring-rose-100" : "border-slate-300 focus:border-blue-500 focus:ring-blue-100";

export const formatDate = (iso: string | null) => formatDay(iso?.slice(0, 10));

export function ResidentStatusBadge({ status }: { status: ResidentItem["status"] }) {
  const tone = status === "Active" ? "bg-emerald-50 text-emerald-700 ring-emerald-200" : "bg-slate-100 text-slate-600 ring-slate-200";
  return <span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ring-1 ring-inset ${tone}`}>{RESIDENT_STATUS_LABEL[status]}</span>;
}

/** Modal shell: Escape, Cancel or a click outside closes it without saving. A locked one closes only by its buttons. */
export function Dialog({ title, icon, children, onClose, wide = false, locked = false }: {
  title: string; icon?: ReactNode; children: ReactNode; onClose: () => void; wide?: boolean; locked?: boolean;
}) {
  useEffect(() => {
    if (locked) return;
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose, locked]);
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm" onMouseDown={locked ? undefined : onClose}>
      <div role="dialog" aria-modal="true" aria-label={title}
        className={`max-h-[92vh] w-full overflow-y-auto rounded-2xl bg-white p-6 shadow-2xl ${wide ? "max-w-2xl" : "max-w-md"}`}
        onMouseDown={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between gap-4">
          <h2 className="flex items-center gap-2 text-lg font-bold text-slate-900">{icon}{title}</h2>
          <button type="button" onClick={onClose} aria-label={t("Đóng")} className="rounded-lg p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600">
            <X className="h-4 w-4" />
          </button>
        </div>
        <div className="mt-4">{children}</div>
      </div>
    </div>
  );
}

const EMPTY: SaveResidentPayload = { fullName: "", identityNo: "", phone: "", email: "", dateOfBirth: "", hometownAddress: "", emergencyContactName: "", emergencyContactPhone: "", accountEmail: "" };

const today = todayInVietnam;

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
  // A new resident always moves into a room; an existing one keeps the room managed in Lưu trú.
  const [rooms, setRooms] = useState<ResidentRoomOption[]>([]);
  const [roomsLoaded, setRoomsLoaded] = useState(!!resident);
  const [roomId, setRoomId] = useState("");
  const [checkInDate, setCheckInDate] = useState(today);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<{ message: string; field: string | null }>();
  useEffect(() => {
    if (resident) return;
    let cancelled = false;
    (async () => {
      try {
        const token = await getAccessToken();
        if (!token) return;
        const list = await residentApi.rooms(token);
        if (!cancelled) setRooms(list.filter((r) => r.occupants < r.capacity));
      } catch (err) {
        if (!cancelled) setError({ message: (err as Error).message, field: null });
      } finally {
        if (!cancelled) setRoomsLoaded(true);
      }
    })();
    return () => { cancelled = true; };
  }, [resident, getAccessToken]);

  const selectedRoom = rooms.find((r) => r.roomId === roomId);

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
      if (!resident && !roomId) {
        setError({ message: t("Vui lòng chọn phòng cho cư dân."), field: "roomId" });
        return;
      }
      // A new resident has one email: their sign-in, which is also the contact address.
      onSaved(resident
        ? await residentApi.update(token, resident.id, form)
        : await residentApi.create(token, { ...form, email: form.accountEmail, roomId, checkInDate, isRepresentative: false }));
    } catch (err) {
      const failed = err instanceof ResidentApiError ? err.field : null;
      setError({ message: (err as Error).message, field: !resident && failed === "email" ? "accountEmail" : failed });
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
    <Dialog title={resident ? t("Sửa thông tin cư dân") : t("Thêm cư dân")} icon={<UserPlus className="h-5 w-5 text-blue-600" />} onClose={onClose} wide>
      <form onSubmit={submit} className="space-y-4 text-sm" noValidate>
        {!resident && (
          <section className="space-y-3 rounded-xl border border-blue-100 bg-blue-50/50 p-4">
            <h3 className="flex items-center gap-2 font-semibold text-slate-900"><BedDouble className="h-4 w-4 text-blue-600" aria-hidden="true" /> {t("Phòng ở")}</h3>
            {roomsLoaded && rooms.length === 0 ? (
              <p className="text-slate-600">{t("Chưa có phòng còn chỗ. Hãy thêm phòng trong mục Phòng trọ hoặc làm thủ tục trả phòng trước.")}</p>
            ) : (
              <div className="grid gap-4 sm:grid-cols-2">
                <label className="block font-medium text-slate-700 sm:col-span-2">
                  {t("Chọn phòng")}
                  <select value={roomId} onChange={(e) => { setRoomId(e.target.value); if (error?.field === "roomId") setError(undefined); }}
                    aria-invalid={error?.field === "roomId"} className={`${field} ${fieldTone(error?.field === "roomId")}`}>
                    <option value="">{roomsLoaded ? t("Chọn phòng còn chỗ") : t("Đang tải phòng…")}</option>
                    {rooms.map((r) => (
                      <option key={r.roomId} value={r.roomId}>{r.miniHouseName} · {r.roomCode} ({r.occupants}/{r.capacity} {t("người)")}</option>
                    ))}
                  </select>
                  {error?.field === "roomId" && <span className="mt-1 block text-xs font-normal text-rose-600">{error.message}</span>}
                </label>
                <label className="block font-medium text-slate-700">
                  {t("Ngày vào ở")}
                  <input type="date" value={checkInDate} onChange={(e) => setCheckInDate(e.target.value)} aria-invalid={error?.field === "checkInDate"}
                    className={`${field} ${fieldTone(error?.field === "checkInDate")}`} />
                  {error?.field === "checkInDate" && <span className="mt-1 block text-xs font-normal text-rose-600">{error.message}</span>}
                </label>
                <p className="self-end pb-2 text-xs text-slate-500">
                  {selectedRoom?.hasRepresentative ? t("Phòng đã có người đại diện.") : t("Người đầu tiên của phòng sẽ là người đại diện.")}
                </p>
              </div>
            )}
          </section>
        )}
        <div className="grid gap-4 sm:grid-cols-2">
          {input("fullName", t("Họ và tên"), { required: true, maxLength: 150, autoFocus: true })}
          {input("identityNo", t("Số CCCD"), { required: true, inputMode: "numeric", maxLength: 12, placeholder: t("12 chữ số") })}
          {input("phone", t("Số điện thoại"), { type: "tel", placeholder: "0912345678" })}
          {resident
            ? input("email", "Email", { type: "email" })
            : input("accountEmail", t("Email đăng nhập"), { type: "email", required: true, placeholder: "cudan@example.com" })}
          {input("dateOfBirth", t("Ngày sinh"), { type: "date" })}
          <label className="block font-medium text-slate-700">
            {t("Giới tính")}
            <select value={form.gender ?? ""} onChange={(e) => setForm((f) => ({ ...f, gender: (e.target.value || undefined) as ResidentGender | undefined }))}
              className={`${field} ${fieldTone(error?.field === "gender")}`}>
              <option value="">{t("Không chọn")}</option>
              {(Object.keys(GENDER_LABEL) as ResidentGender[]).map((g) => <option key={g} value={g}>{GENDER_LABEL[g]}</option>)}
            </select>
          </label>
        </div>
        {input("hometownAddress", t("Quê quán"), { maxLength: 300, placeholder: t("Ví dụ: Vĩnh Long") })}
        <div className="grid gap-4 sm:grid-cols-2">
          {input("emergencyContactName", t("Người liên hệ khẩn cấp"), { maxLength: 150 })}
          {input("emergencyContactPhone", t("SĐT người liên hệ"), { type: "tel" })}
        </div>
        {resident && input("accountEmail", t("Email đăng nhập"), { type: "email", placeholder: "cudan@example.com" })}
        <p className="rounded-lg bg-blue-50 px-3 py-2 text-xs text-slate-600">
          {!resident
            ? t("Hệ thống tạo tài khoản cho cư dân bằng email này. Nếu email đã có tài khoản cư dân, cư dân chỉ cần bấm đồng ý liên kết.")
            : resident.accountEmail
              ? t("Để trống email đăng nhập sẽ gỡ liên kết tài khoản.")
              : t("Cư dân chưa có tài khoản. Nhập email đăng nhập để cấp tài khoản.")}
        </p>
        <ErrorToast message={error && !error.field ? error.message : null} />
        <div className="flex justify-end gap-2 pt-2">
          <button type="button" onClick={onClose} disabled={busy} className="rounded-lg border border-slate-300 px-4 py-2 font-semibold text-slate-700 hover:bg-slate-50">{t("Huỷ")}</button>
          <button type="submit" disabled={busy} className="rounded-lg bg-blue-600 px-4 py-2 font-semibold text-white hover:bg-blue-700 disabled:opacity-50">
            {busy ? t("Đang lưu…") : resident ? t("Lưu thay đổi") : t("Thêm cư dân")}
          </button>
        </div>
      </form>
    </Dialog>
  );
}

/**
 * UC-21: the sign-in just created for a resident, shown once for the owner to hand over. It closes only by its
 * buttons, so a stray click does not lose the temporary password.
 */
export function IssuedAccountDialog({ name, account, onClose }: { name: string; account: IssuedAccount; onClose: () => void }) {
  const [copied, setCopied] = useState(false);

  async function copy() {
    try {
      await navigator.clipboard.writeText(`${t("Email đăng nhập")}: ${account.email}\n${t("Mật khẩu tạm")}: ${account.temporaryPassword}`);
      setCopied(true);
    } catch {
      setCopied(false); // no clipboard access: the values stay on screen to be written down
    }
  }

  return (
    <Dialog title={t("Tài khoản của {0}", name)} icon={<KeyRound className="h-5 w-5 text-blue-600" />} onClose={onClose} locked>
      <div className="space-y-4 text-sm">
        <p className="text-slate-600">{t("Đưa thông tin này cho cư dân. Mật khẩu tạm chỉ hiện một lần.")}</p>
        <dl className="space-y-3 rounded-xl border border-blue-100 bg-blue-50/50 p-4">
          <div>
            <dt className="text-xs font-medium text-slate-500">{t("Email đăng nhập")}</dt>
            <dd className="mt-0.5 break-all font-semibold text-slate-900">{account.email}</dd>
          </div>
          <div>
            <dt className="text-xs font-medium text-slate-500">{t("Mật khẩu tạm")}</dt>
            <dd className="mt-0.5 select-all font-mono text-lg font-bold tracking-wider text-slate-900">{account.temporaryPassword}</dd>
          </div>
        </dl>
        <p className="text-xs text-slate-500">
          {t("Cư dân đặt mật khẩu riêng trong lần đăng nhập đầu tiên.")}{" "}
          {account.emailSent
            ? t("Đã gửi email báo tạo tài khoản (không kèm mật khẩu).")
            : t("Chưa gửi được email báo. Hãy đưa thông tin trực tiếp cho cư dân.")}
        </p>
        <div className="flex justify-end gap-2">
          <button type="button" onClick={() => void copy()} className="rounded-lg border border-slate-300 px-4 py-2 font-semibold text-slate-700 hover:bg-slate-50">
            {copied ? t("Đã sao chép") : t("Sao chép")}
          </button>
          <button type="button" onClick={onClose} className="rounded-lg bg-blue-600 px-4 py-2 font-semibold text-white hover:bg-blue-700">{t("Xong")}</button>
        </div>
      </div>
    </Dialog>
  );
}

/** UC-22 detail with stays and contracts; UC-23 / UC-24 actions for an active resident. */
export function ResidentDetailDialog({ residentId, onClose, onChanged }: {
  residentId: string;
  onClose: () => void;
  onChanged: (message: string, saved?: ResidentItem) => void;
}) {
  const { getAccessToken } = useAuth();
  const [detail, setDetail] = useState<ResidentDetail | null>(null);
  const [error, setError] = useState<string>();
  const [editing, setEditing] = useState(false);
  const [confirmRemove, setConfirmRemove] = useState(false);
  const [reissuing, setReissuing] = useState(false);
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
      onChanged(t("{0} đã chuyển sang ngưng hoạt động.", detail.resident.fullName));
    } catch (e) {
      setRemoveError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  const r = detail?.resident;
  return (
    <Dialog title={r ? r.fullName : t("Cư dân")} onClose={onClose} wide>
      <ErrorToast message={error} />
      {!detail && !error && <div className="h-40 animate-pulse rounded-xl bg-slate-100" />}
      {detail && r && (
        <div className="space-y-6 text-sm">
          <div className="flex flex-wrap items-center justify-between gap-3">
            <ResidentStatusBadge status={r.status} />
            {r.status === "Active" && (
              <div className="flex gap-2">
                <button type="button" onClick={() => setEditing(true)} className="inline-flex items-center gap-1.5 rounded-lg border border-slate-200 px-3 py-2 font-semibold text-slate-700 hover:bg-slate-50">
                  <Pencil className="h-4 w-4" aria-hidden="true" /> {t("Sửa")}
                </button>
                <button type="button" onClick={() => { setConfirmRemove(true); setRemoveError(undefined); }} className="inline-flex items-center gap-1.5 rounded-lg border border-rose-200 px-3 py-2 font-semibold text-rose-700 hover:bg-rose-50">
                  <UserMinus className="h-4 w-4" aria-hidden="true" /> {t("Ngưng hoạt động")}
                </button>
              </div>
            )}
          </div>

          <dl className="grid gap-x-6 gap-y-3 sm:grid-cols-2">
            <Info label={t("Số CCCD")} value={r.identityNo} />
            <Info label={t("Số điện thoại")} value={r.phone} />
            <Info label="Email" value={r.email} />
            <Info label={t("Ngày sinh")} value={r.dateOfBirth ? formatDate(r.dateOfBirth) : null} />
            <Info label={t("Giới tính")} value={r.gender ? GENDER_LABEL[r.gender] : null} />
            <Info label={t("Quê quán")} value={r.hometownAddress} />
            <Info label={t("Liên hệ khẩn cấp")} value={r.emergencyContactName ? `${r.emergencyContactName}${r.emergencyContactPhone ? ` · ${r.emergencyContactPhone}` : ""}` : null} />
            <Info label={t("Tài khoản đăng nhập")} value={r.accountEmail ? (r.accountLinkStatus === "Pending" ? `${r.accountEmail} · ${t("Chờ cư dân đồng ý")}` : r.accountEmail) : t("Chưa liên kết")} />
          </dl>

          {r.status === "Active" && r.awaitingFirstSignIn && (
            <div className="flex flex-wrap items-center justify-between gap-3 rounded-xl border border-amber-200 bg-amber-50 px-4 py-3">
              <p className="text-slate-700">{t("Cư dân chưa đăng nhập lần đầu. Nếu mất mật khẩu tạm hoặc nhập sai email, bạn có thể cấp lại.")}</p>
              <button type="button" onClick={() => setReissuing(true)} className="inline-flex items-center gap-1.5 rounded-lg border border-slate-300 bg-white px-3 py-2 font-semibold text-slate-700 hover:bg-slate-50">
                <KeyRound className="h-4 w-4" aria-hidden="true" /> {t("Cấp lại mật khẩu tạm")}
              </button>
            </div>
          )}
          {r.status === "Inactive" && r.accountLinkStatus === "Linked" && (
            <p className="rounded-xl bg-slate-50 px-4 py-3 text-slate-600">{t("Cư dân đã rời đi nhưng vẫn đăng nhập được để xem hoá đơn cũ và thanh toán khoản còn nợ. Khi thuê lại, tài khoản này được dùng tiếp.")}</p>
          )}

          <section>
            <h3 className="flex items-center gap-2 font-semibold text-slate-900"><BedDouble className="h-4 w-4 text-slate-400" aria-hidden="true" /> {t("Lịch sử lưu trú")}</h3>
            {detail.stays.length === 0 ? (
              <p className="mt-2 text-slate-500">{t("Chưa được xếp phòng.")}</p>
            ) : (
              <ul className="mt-2 divide-y divide-slate-100 rounded-xl border border-slate-200">
                {detail.stays.map((s) => (
                  <li key={s.occupancyId} className="flex flex-wrap items-center justify-between gap-2 px-4 py-2.5">
                    <span className="font-medium text-slate-900">{s.miniHouseName} · {s.roomCode}{s.isRepresentative ? t(" · đại diện phòng") : ""}</span>
                    <span className="text-slate-500">{formatDate(s.checkInDate)} – {s.checkOutDate ? formatDate(s.checkOutDate) : "nay"} · {OCCUPANCY_STATUS_LABEL[s.status] ?? s.status}</span>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section>
            <h3 className="flex items-center gap-2 font-semibold text-slate-900"><FileText className="h-4 w-4 text-slate-400" aria-hidden="true" /> {t("Hợp đồng")}</h3>
            {detail.contracts.length === 0 ? (
              <p className="mt-2 text-slate-500">{t("Chưa đứng tên hợp đồng nào.")}</p>
            ) : (
              <ul className="mt-2 divide-y divide-slate-100 rounded-xl border border-slate-200">
                {detail.contracts.map((c) => (
                  <li key={c.contractId} className="flex flex-wrap items-center justify-between gap-2 px-4 py-2.5">
                    <span className="font-medium text-slate-900">{c.contractNo} {t("· phòng")} {c.roomCode}</span>
                    <span className="text-slate-500">{formatDate(c.startDate)} – {formatDate(c.endDate)} · {CONTRACT_STATUS_LABEL[c.status] ?? c.status}</span>
                  </li>
                ))}
              </ul>
            )}
          </section>

          <section>
            <h3 className="flex items-center gap-2 font-semibold text-slate-900"><History className="h-4 w-4 text-slate-400" aria-hidden="true" /> {t("Lịch sử thay đổi")}</h3>
            {detail.events.length === 0 ? (
              <p className="mt-2 text-slate-500">{t("Chưa có thay đổi nào được ghi lại.")}</p>
            ) : (
              <ol className="mt-2 max-h-72 divide-y divide-slate-100 overflow-y-auto rounded-xl border border-slate-200">
                {detail.events.map((event, i) => (
                  <li key={`${event.at}-${i}`} className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1 px-4 py-2.5">
                    <span className="min-w-0 break-words font-medium text-slate-900">
                      {RESIDENT_EVENT_LABEL[event.action] ?? event.action}
                      {event.detail && <span className="block font-normal text-slate-600">{event.detail}</span>}
                    </span>
                    <span className="text-xs text-slate-500">{formatDateTime(event.at)}{event.actorName ? ` · ${event.actorName}` : ""}</span>
                  </li>
                ))}
              </ol>
            )}
          </section>
        </div>
      )}

      {reissuing && r && (
        <ReissueAccountDialog resident={r} onClose={() => setReissuing(false)} onIssued={(saved) => { setReissuing(false); onChanged(t("Đã cấp lại mật khẩu tạm cho {0}.", saved.fullName), saved); }} />
      )}
      {editing && r && (
        <ResidentFormDialog resident={r} onClose={() => setEditing(false)} onSaved={(saved) => { setEditing(false); onChanged(t("Đã cập nhật thông tin {0}.", saved.fullName), saved); }} />
      )}
      {confirmRemove && r && (
        <Dialog title={t("Ngưng hoạt động {0}?", r.fullName)} icon={<UserMinus className="h-5 w-5 text-rose-600" />} onClose={() => setConfirmRemove(false)}>
          <p className="text-sm text-slate-600">
            {t("Phòng đang chờ của cư dân sẽ được trả lại. Cư dân đã vào ở thì cần làm thủ tục trả phòng. Lịch sử lưu trú, hoá đơn và sửa chữa vẫn được giữ lại.")}
          </p>
          <ErrorToast message={removeError} />
          <div className="mt-6 flex justify-end gap-2 text-sm">
            <button type="button" onClick={() => setConfirmRemove(false)} disabled={busy} className="rounded-lg border border-slate-300 px-4 py-2 font-semibold text-slate-700 hover:bg-slate-50">{t("Huỷ")}</button>
            <button type="button" onClick={remove} disabled={busy} className="rounded-lg bg-rose-600 px-4 py-2 font-semibold text-white hover:bg-rose-700 disabled:opacity-50">
              {busy ? t("Đang xử lý…") : t("Ngưng hoạt động")}
            </button>
          </div>
        </Dialog>
      )}
    </Dialog>
  );
}

/** UC-23: a new temporary password, and the corrected sign-in email when the first one was mistyped. */
function ReissueAccountDialog({ resident, onClose, onIssued }: { resident: ResidentItem; onClose: () => void; onIssued: (saved: ResidentItem) => void }) {
  const { getAccessToken } = useAuth();
  const [email, setEmail] = useState(resident.accountEmail ?? "");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string>();

  async function submit(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (token) onIssued(await residentApi.reissueAccount(token, resident.id, email));
    } catch (err) {
      setError((err as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <Dialog title={t("Cấp lại mật khẩu tạm")} icon={<KeyRound className="h-5 w-5 text-blue-600" />} onClose={onClose}>
      <form onSubmit={submit} className="space-y-4 text-sm" noValidate>
        <p className="text-slate-600">{t("Mật khẩu tạm cũ sẽ hết hiệu lực ngay. Sửa email nếu lần trước nhập sai.")}</p>
        <label className="block font-medium text-slate-700">
          {t("Email đăng nhập")}
          <input type="email" value={email} onChange={(e) => setEmail(e.target.value)} aria-invalid={!!error} className={`${field} ${fieldTone(!!error)}`} />
          {error && <span className="mt-1 block text-xs font-normal text-rose-600">{error}</span>}
        </label>
        <div className="flex justify-end gap-2">
          <button type="button" onClick={onClose} disabled={busy} className="rounded-lg border border-slate-300 px-4 py-2 font-semibold text-slate-700 hover:bg-slate-50">{t("Huỷ")}</button>
          <button type="submit" disabled={busy} className="rounded-lg bg-blue-600 px-4 py-2 font-semibold text-white hover:bg-blue-700 disabled:opacity-50">{busy ? t("Đang xử lý…") : t("Cấp mật khẩu mới")}</button>
        </div>
      </form>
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
