import { useCallback, useEffect, useRef, useState } from "react";
import { AlertCircle, CheckCircle2, KeyRound, Pencil } from "lucide-react";
import { Link } from "react-router-dom";
import { useAuth } from "../../../auth";
import {
  AVATAR_RULE,
  identityStatusLabel,
  DOC_TYPE_LABELS,
  GENDER_LABELS,
  IDENTITY_DOC_RULE,
  isUnchanged,
  PROFILE_RULES,
  validateFile,
  validateProfile,
  type FieldErrors,
  type Gender,
  type IdentityDocType,
  type IdentityDocument,
  type UpdateProfileInput,
  type UserProfile,
} from "../../domain/entities/profile";
import { profileApi, ProfileApiError } from "../../data/datasources/profileApi";

type Toast = { kind: "success" | "error"; text: string };

const inputClass =
  "mt-1 w-full rounded-lg border p-2.5 text-xs text-slate-900 focus:outline-none";

function errorText(error: unknown): string {
  return error instanceof ProfileApiError ? error.message : "Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.";
}

function toInput(profile: UserProfile): UpdateProfileInput {
  return {
    displayName: profile.displayName,
    phone: profile.phone ?? "",
    dateOfBirth: profile.dateOfBirth ?? "",
    gender: profile.gender ?? "",
    address: profile.address ?? "",
  };
}

/** yyyy-MM-dd of today minus `years`, in local time (bounds of the date-of-birth picker). */
function isoDateYearsAgo(years: number): string {
  const d = new Date();
  d.setFullYear(d.getFullYear() - years);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
}

function formatDate(value: string | null): string {
  if (!value) return "—";
  const date = new Date(value.length === 10 ? `${value}T00:00:00` : value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString("vi-VN");
}

/** FE-02 Profile Management: UC-07 view, UC-08 update, UC-09 avatar, UC-10 identity documents (residents). */
export function UserProfilePage() {
  const { authFetch } = useAuth();
  const [profile, setProfile] = useState<UserProfile | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [avatarSrc, setAvatarSrc] = useState<string | null>(null);
  const [toast, setToast] = useState<Toast | null>(null);

  const [editOpen, setEditOpen] = useState(false);
  const [form, setForm] = useState<UpdateProfileInput | null>(null);
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [saving, setSaving] = useState(false);
  const [uploadingAvatar, setUploadingAvatar] = useState(false);
  const avatarInput = useRef<HTMLInputElement>(null);

  const showToast = useCallback((next: Toast) => {
    setToast(next);
    window.setTimeout(() => setToast(null), 3500);
  }, []);

  const load = useCallback(async () => {
    setLoadError(null);
    try {
      setProfile((await profileApi.get(authFetch)).data);
    } catch (error) {
      setLoadError(errorText(error));
    }
  }, [authFetch]);

  useEffect(() => {
    void load();
  }, [load]);

  // Stored avatars need the bearer token, so they are fetched as a blob and shown through an object URL.
  useEffect(() => {
    const url = profile?.avatarUrl;
    if (!url) {
      setAvatarSrc(null);
      return;
    }
    let objectUrl: string | null = null;
    let cancelled = false;
    profileApi
      .avatarObjectUrl(authFetch, url)
      .then((src) => {
        if (src.startsWith("blob:")) objectUrl = src;
        if (!cancelled) setAvatarSrc(src);
      })
      .catch(() => !cancelled && setAvatarSrc(null));
    return () => {
      cancelled = true;
      if (objectUrl) URL.revokeObjectURL(objectUrl);
    };
  }, [authFetch, profile?.avatarUrl]);

  const openEdit = () => {
    if (!profile) return;
    setForm(toInput(profile));
    setFieldErrors({});
    setEditOpen(true);
  };

  /** Updates one field and clears its error, so the message disappears as soon as the user fixes it. */
  const edit = <K extends keyof UpdateProfileInput>(key: K, value: UpdateProfileInput[K]) => {
    setForm((current) => (current ? { ...current, [key]: value } : current));
    setFieldErrors((current) => ({ ...current, [key]: undefined }));
  };

  const closeEdit = () => {
    setEditOpen(false); // AC-03: cancelling leaves the profile unchanged
    setForm(null);
  };

  const saveProfile = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!form) return;
    const errors = validateProfile(form);
    setFieldErrors(errors);
    if (Object.keys(errors).length > 0) return;
    if (profile && isUnchanged(profile, form)) {
      closeEdit();
      showToast({ kind: "success", text: "Không có thay đổi nào cần lưu." });
      return;
    }

    setSaving(true);
    try {
      const { data, message } = await profileApi.update(authFetch, form);
      setProfile(data);
      closeEdit();
      showToast({ kind: "success", text: message ?? "Cập nhật hồ sơ thành công." });
    } catch (error) {
      if (error instanceof ProfileApiError && error.field && error.field in form) {
        setFieldErrors({ [error.field]: error.message });
      } else {
        showToast({ kind: "error", text: errorText(error) });
      }
    } finally {
      setSaving(false);
    }
  };

  const changeAvatar = async (event: React.ChangeEvent<HTMLInputElement>) => {
    const file = event.target.files?.[0] ?? null;
    event.target.value = ""; // choosing the same file again still triggers onChange
    if (!file) return; // AC-03: the picker was cancelled
    const invalid = validateFile(file, AVATAR_RULE);
    if (invalid) {
      showToast({ kind: "error", text: invalid });
      return;
    }
    setUploadingAvatar(true);
    try {
      const { data, message } = await profileApi.updateAvatar(authFetch, file);
      setProfile(data);
      showToast({ kind: "success", text: message ?? "Cập nhật ảnh đại diện thành công." });
    } catch (error) {
      showToast({ kind: "error", text: errorText(error) });
    } finally {
      setUploadingAvatar(false);
    }
  };

  if (loadError) {
    return (
      <section className="mx-auto my-12 max-w-xl rounded-2xl border border-slate-200 bg-white p-8 text-center shadow-sm">
        <h2 className="text-lg font-bold text-slate-900">Không tải được hồ sơ</h2>
        <p className="mt-2 text-sm text-slate-500">{loadError}</p>
        <button
          type="button"
          onClick={() => void load()}
          className="mt-5 rounded-lg bg-blue-600 px-5 py-2.5 text-xs font-semibold text-white hover:bg-blue-700"
        >
          Thử lại
        </button>
      </section>
    );
  }

  if (!profile) {
    return <div className="p-8 text-center text-sm text-slate-500">Đang tải hồ sơ...</div>;
  }

  const initials = profile.displayName
    .split(/\s+/)
    .filter(Boolean)
    .slice(-2)
    .map((part) => part[0]?.toUpperCase())
    .join("");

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

      <header className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 sm:text-3xl">Hồ sơ cá nhân</h1>
          <p className="mt-1 text-sm text-slate-500">Thông tin tài khoản, ảnh đại diện và thông tin liên hệ của bạn.</p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            to="/account/password"
            className="inline-flex items-center gap-2 rounded-lg border border-slate-300 bg-white px-4 py-2.5 text-sm font-semibold text-slate-700 hover:bg-slate-50"
          >
            <KeyRound className="h-4 w-4" aria-hidden="true" /> Đổi mật khẩu
          </Link>
          <button
            type="button"
            onClick={openEdit}
            className="inline-flex items-center gap-2 rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700"
          >
            <Pencil className="h-4 w-4" aria-hidden="true" /> Chỉnh sửa hồ sơ
          </button>
        </div>
      </header>

      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        {/* Avatar card (UC-09) */}
        <div className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 text-center shadow-sm lg:col-span-4">
          <div className="relative mx-auto h-28 w-28">
            {avatarSrc ? (
              <img
                src={avatarSrc}
                alt={profile.displayName}
                className="h-28 w-28 rounded-2xl border-4 border-blue-50 object-cover shadow-md"
              />
            ) : (
              <div className="flex h-28 w-28 items-center justify-center rounded-2xl border-4 border-blue-50 bg-blue-50 text-3xl font-bold text-blue-700 shadow-md">
                {initials || "?"}
              </div>
            )}
          </div>

          <input ref={avatarInput} type="file" accept={AVATAR_RULE.types.join(",")} className="hidden" onChange={changeAvatar} />
          <button
            type="button"
            disabled={uploadingAvatar}
            onClick={() => avatarInput.current?.click()}
            className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50 disabled:opacity-60"
          >
            {uploadingAvatar ? "Đang tải lên..." : "Đổi ảnh đại diện"}
          </button>
          <p className="text-[11px] text-slate-400">{AVATAR_RULE.label}</p>

          <div>
            <h2 className="text-xl font-bold text-slate-900">{profile.displayName}</h2>
            <p className="mt-0.5 text-xs text-slate-500">{profile.email}</p>
            <span className="mt-2 inline-block rounded-full bg-blue-50 px-3 py-1 text-xs font-bold text-blue-700">
              Vai trò: {profile.role}
            </span>
          </div>
        </div>

        {/* Personal information (UC-07) */}
        <div className="space-y-4 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm lg:col-span-8">
          <h3 className="border-b border-slate-200 pb-4 text-base font-bold text-slate-900">Thông tin cá nhân</h3>
          <dl className="grid grid-cols-1 gap-4 sm:grid-cols-2">
            <Info label="Tên hiển thị" value={profile.displayName} />
            <Info label="Email" value={profile.email} />
            <Info label="Số điện thoại" value={profile.phone ?? "—"} />
            <Info label="Ngày sinh" value={formatDate(profile.dateOfBirth)} />
            <Info label="Giới tính" value={profile.gender ? GENDER_LABELS[profile.gender] : "—"} />
            <Info label="Địa chỉ thường trú (theo CCCD)" value={profile.address ?? "—"} />
          </dl>
        </div>
      </div>

      {profile.role === "RESIDENT" && <IdentityDocumentsCard showToast={showToast} />}

      {/* Edit Profile Modal (UC-08) */}
      {editOpen && form && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-2xl border border-slate-200 bg-white p-6 shadow-2xl">
            <h3 className="text-lg font-bold text-slate-900">Chỉnh sửa thông tin cá nhân</h3>

            <form onSubmit={saveProfile} noValidate className="mt-4 space-y-3">
              <Field label="Tên hiển thị *" error={fieldErrors.displayName}>
                <input
                  type="text"
                  maxLength={PROFILE_RULES.name.max}
                  value={form.displayName}
                  onChange={(e) => edit("displayName", e.target.value)}
                  className={`${inputClass} ${fieldErrors.displayName ? "border-red-400" : "border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"}`}
                />
              </Field>
              <Field label="Số điện thoại" error={fieldErrors.phone}>
                <input
                  type="tel"
                  maxLength={20}
                  placeholder="0901234567"
                  value={form.phone}
                  onChange={(e) => edit("phone", e.target.value)}
                  className={`${inputClass} ${fieldErrors.phone ? "border-red-400" : "border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"}`}
                />
              </Field>
              <div className="grid grid-cols-2 gap-3">
                <Field label="Ngày sinh" error={fieldErrors.dateOfBirth}>
                  <input
                    type="date"
                    value={form.dateOfBirth}
                    min={isoDateYearsAgo(PROFILE_RULES.age.max)}
                    max={isoDateYearsAgo(PROFILE_RULES.age.min)}
                    onChange={(e) => edit("dateOfBirth", e.target.value)}
                    className={`${inputClass} ${fieldErrors.dateOfBirth ? "border-red-400" : "border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"}`}
                  />
                </Field>
                <Field label="Giới tính" error={fieldErrors.gender}>
                  <select
                    value={form.gender}
                    onChange={(e) => edit("gender", e.target.value as Gender | "")}
                    className={`${inputClass} border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100`}
                  >
                    <option value="">—</option>
                    {(Object.keys(GENDER_LABELS) as Gender[]).map((g) => (
                      <option key={g} value={g}>
                        {GENDER_LABELS[g]}
                      </option>
                    ))}
                  </select>
                </Field>
              </div>
              <Field label="Địa chỉ thường trú (theo CCCD)" error={fieldErrors.address}>
                <input
                  type="text"
                  maxLength={PROFILE_RULES.address.max}
                  value={form.address}
                  placeholder="Ví dụ: Số 12, đường Nguyễn Văn Cừ, phường An Hòa, quận Ninh Kiều, TP. Cần Thơ"
                  onChange={(e) => edit("address", e.target.value)}
                  className={`${inputClass} ${fieldErrors.address ? "border-red-400" : "border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"}`}
                />
              </Field>
              <p className="-mt-2 text-[11px] text-slate-400">Ghi đúng như mục “Nơi thường trú” trên căn cước công dân.</p>

              <div className="flex justify-end gap-3 border-t border-slate-200 pt-3">
                <button
                  type="button"
                  onClick={closeEdit}
                  className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  disabled={saving}
                  className="rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-60"
                >
                  {saving ? "Đang lưu..." : "Lưu thay đổi"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

function Info({ label, value }: { label: string; value: string }) {
  return (
    <div className="rounded-2xl border border-slate-200 bg-slate-50 p-4">
      <dt className="text-[11px] font-bold uppercase text-slate-500">{label}</dt>
      <dd className="mt-1 break-words text-sm font-medium text-slate-900">{value}</dd>
    </div>
  );
}

function Field({ label, error, children }: { label: string; error?: string; children: React.ReactNode }) {
  return (
    <label className="block">
      <span className="text-xs font-bold text-slate-900">{label}</span>
      {children}
      {error && <span className="mt-1 block text-[11px] font-semibold text-red-600">{error}</span>}
    </label>
  );
}

/** UC-10 Upload Identity Documents (residents only; files are private and only shown to their owner). */
function IdentityDocumentsCard({ showToast }: { showToast: (toast: Toast) => void }) {
  const { authFetch } = useAuth();
  const [documents, setDocuments] = useState<IdentityDocument[] | null>(null);
  const [docType, setDocType] = useState<IdentityDocType>("IdCard");
  const [file, setFile] = useState<File | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [uploading, setUploading] = useState(false);
  const fileInput = useRef<HTMLInputElement>(null);

  useEffect(() => {
    profileApi
      .listIdentityDocuments(authFetch)
      .then(({ data }) => setDocuments(data))
      .catch((e) => {
        setDocuments([]);
        setError(errorText(e));
      });
  }, [authFetch]);

  const atLimit = (documents?.length ?? 0) >= PROFILE_RULES.maxIdentityDocuments;
  const hasIdCard = (documents ?? []).some((d) => d.docType === "IdCard");
  const pendingIdCard = (documents ?? []).some((d) => d.docType === "IdCard" && d.requiresReview && d.status === "Uploaded");
  const blockedByReview = docType === "IdCard" && pendingIdCard;

  const submit = async (event: React.FormEvent) => {
    event.preventDefault();
    const invalid = atLimit
      ? `Bạn chỉ được lưu tối đa ${PROFILE_RULES.maxIdentityDocuments} giấy tờ.`
      : blockedByReview
        ? "Bạn đang có một CCCD chờ chủ trọ xác minh. Vui lòng chờ kết quả trước khi tải CCCD khác."
        : validateFile(file, IDENTITY_DOC_RULE);
    setError(invalid);
    if (invalid || !file) return;
    setUploading(true);
    try {
      const { data, message } = await profileApi.uploadIdentityDocument(authFetch, docType, file);
      setDocuments((current) => [data, ...(current ?? [])]);
      setFile(null);
      if (fileInput.current) fileInput.current.value = "";
      showToast({ kind: "success", text: message ?? "Tải giấy tờ thành công." });
    } catch (e) {
      setError(errorText(e));
    } finally {
      setUploading(false);
    }
  };

  return (
    <div className="space-y-5 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
      <div className="border-b border-slate-200 pb-4">
        <h3 className="text-base font-bold text-slate-900">Giấy tờ định danh</h3>
        <p className="text-xs text-slate-500">
          Dùng để xác minh hợp đồng thuê. Tệp được lưu riêng tư, chỉ bạn và chủ trọ đang quản lý bạn xem được. Đã tải{" "}
          {documents?.length ?? 0}/{PROFILE_RULES.maxIdentityDocuments} giấy tờ.
        </p>
      </div>

      {docType === "IdCard" && hasIdCard && (
        <p className={`rounded-lg px-3 py-2 text-[11px] ${pendingIdCard ? "bg-amber-50 text-amber-800" : "bg-slate-50 text-slate-500"}`}>
          {pendingIdCard
            ? "CCCD mới của bạn đang chờ chủ trọ xác minh. Bạn sẽ nhận thông báo khi có kết quả."
            : "Bạn đã có CCCD. CCCD tải lên từ lần thứ 2 sẽ được gửi cho chủ trọ xác minh trước khi sử dụng."}
        </p>
      )}

      <form onSubmit={submit} className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <label className="block">
          <span className="text-xs font-bold text-slate-900">Loại giấy tờ</span>
          <select
            value={docType}
            onChange={(e) => setDocType(e.target.value as IdentityDocType)}
            className={`${inputClass} border-slate-300`}
          >
            {(Object.keys(DOC_TYPE_LABELS) as IdentityDocType[]).map((t) => (
              <option key={t} value={t}>
                {DOC_TYPE_LABELS[t]}
              </option>
            ))}
          </select>
        </label>
        <label className="block flex-1">
          <span className="text-xs font-bold text-slate-900">Tệp ({IDENTITY_DOC_RULE.label})</span>
          <input
            ref={fileInput}
            type="file"
            accept={IDENTITY_DOC_RULE.types.join(",")}
            onChange={(e) => setFile(e.target.files?.[0] ?? null)}
            className="mt-1 block w-full text-xs text-slate-500"
          />
        </label>
        <button
          type="submit"
          disabled={uploading || atLimit || blockedByReview}
          className="rounded-lg bg-blue-600 px-5 py-2.5 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-60"
        >
          {uploading ? "Đang tải lên..." : atLimit ? "Đã đủ số lượng" : blockedByReview ? "Đang chờ xác minh" : "Tải lên"}
        </button>
      </form>
      {error && <p className="text-xs font-semibold text-red-600">{error}</p>}

      {documents === null ? (
        <p className="text-sm text-slate-500">Đang tải danh sách...</p>
      ) : documents.length === 0 ? (
        <p className="text-sm text-slate-500">Bạn chưa tải lên giấy tờ nào.</p>
      ) : (
        <ul className="divide-y divide-slate-100">
          {documents.map((d) => (
            <li key={d.id} className="flex items-center justify-between py-3 text-sm">
              <div>
                <p className="font-bold text-slate-900">{DOC_TYPE_LABELS[d.docType] ?? d.docType}</p>
                <p className="text-[11px] text-slate-400">
                  <span
                    className={
                      d.requiresReview && d.status === "Uploaded"
                        ? "font-bold text-amber-700"
                        : d.status === "Rejected"
                          ? "font-bold text-red-700"
                          : d.requiresReview
                            ? "font-bold text-emerald-700"
                            : ""
                    }
                  >
                    {identityStatusLabel(d)}
                  </span>{" "}
                  · {formatDate(d.uploadedAt)}
                </p>
                {d.rejectReason && <p className="text-[11px] text-red-700">Lý do: {d.rejectReason}</p>}
              </div>
              <button
                type="button"
                onClick={() => profileApi.openIdentityDocument(authFetch, d.id).catch((e) => setError(errorText(e)))}
                className="rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-bold text-slate-900 hover:bg-slate-50"
              >
                Xem tệp
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
