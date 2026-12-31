import { AccountSummary } from "../../../../shared/ui/AccountSummary";
import { Modal } from "../../../auth/presentation/components";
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
import { codeLabel, formatDate } from "../../../../shared/lib/format";
import { notify, ErrorToast } from "../../../../shared/ui/Toaster";
import { t } from "../../../../shared/i18n/language";
import { hasAllowedContent } from "../../../../shared/lib/fileType";

type Toast = { kind: "success" | "error"; text: string };

const inputClass =
  "mt-1 w-full rounded-lg border p-2.5 text-xs text-slate-900 focus:outline-none";

function errorText(error: unknown): string {
  return error instanceof ProfileApiError ? error.message : t("Đã xảy ra lỗi không mong muốn. Vui lòng thử lại sau.");
}

function toInput(profile: UserProfile): UpdateProfileInput {
  return {
    displayName: profile.displayName,
    phone: profile.phone ?? "",
    dateOfBirth: profile.dateOfBirth ?? "",
    gender: profile.gender ?? "",
    address: profile.address ?? "",
    specialty: profile.specialty ?? "",
  };
}

/** yyyy-MM-dd of today minus `years`, in local time (bounds of the date-of-birth picker). */
function isoDateYearsAgo(years: number): string {
  const d = new Date();
  d.setFullYear(d.getFullYear() - years);
  return `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, "0")}-${String(d.getDate()).padStart(2, "0")}`;
}

/** FE-02 Profile Management: UC-07 view, UC-08 update, UC-09 avatar, UC-10 identity documents (residents). */
export function UserProfilePage() {
  const { authFetch, user } = useAuth();
  const [view, setView] = useState<"profile" | "identity">("profile");
  const [profile, setProfile] = useState<UserProfile | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [avatarSrc, setAvatarSrc] = useState<string | null>(null);

  const [editOpen, setEditOpen] = useState(false);
  const [form, setForm] = useState<UpdateProfileInput | null>(null);
  const [fieldErrors, setFieldErrors] = useState<FieldErrors>({});
  const [saving, setSaving] = useState(false);
  const [uploadingAvatar, setUploadingAvatar] = useState(false);
  const avatarInput = useRef<HTMLInputElement>(null);

  const showToast = useCallback((next: Toast) => {
    notify(next.kind, next.text);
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
      showToast({ kind: "success", text: t("Không có thay đổi nào cần lưu.") });
      return;
    }

    setSaving(true);
    try {
      const { data, message } = await profileApi.update(authFetch, form);
      setProfile(data);
      closeEdit();
      showToast({ kind: "success", text: message ?? t("Cập nhật hồ sơ thành công.") });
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
    const invalid = validateFile(file, AVATAR_RULE)
      ?? ((await hasAllowedContent(file, AVATAR_RULE.types)) ? null : t("Tệp không đúng định dạng (có thể đã bị đổi đuôi). Tệp phải là {0}.", AVATAR_RULE.label));
    if (invalid) {
      showToast({ kind: "error", text: invalid });
      return;
    }
    setUploadingAvatar(true);
    try {
      const { data, message } = await profileApi.updateAvatar(authFetch, file);
      setProfile(data);
      showToast({ kind: "success", text: message ?? t("Cập nhật ảnh đại diện thành công.") });
    } catch (error) {
      showToast({ kind: "error", text: errorText(error) });
    } finally {
      setUploadingAvatar(false);
    }
  };

  if (loadError) {
    return (
      <section className="mx-auto my-12 max-w-xl rounded-2xl border border-slate-200 bg-white p-8 text-center shadow-sm">
        <h2 className="text-lg font-bold text-slate-900">{t("Không tải được hồ sơ")}</h2>
        <p className="mt-2 text-sm text-slate-500">{loadError}</p>
        <button
          type="button"
          onClick={() => void load()}
          className="mt-5 rounded-lg bg-blue-600 px-5 py-2.5 text-xs font-semibold text-white hover:bg-blue-700"
        >
          {t("Thử lại")}
        </button>
      </section>
    );
  }

  if (!profile) {
    return <div className="p-8 text-center text-sm text-slate-500">{t("Đang tải hồ sơ...")}</div>;
  }

  const initials = profile.displayName
    .split(/\s+/)
    .filter(Boolean)
    .slice(-2)
    .map((part) => part[0]?.toUpperCase())
    .join("");

  return (
    <div className="sl-account-page">

      <header className="sl-account-heading">
        <h1>{t("Hồ sơ của tôi")}</h1>
        <p>{t("Cập nhật thông tin cá nhân và kiểm tra hồ sơ tài khoản.")}</p>
      </header>
      {profile.role === "RESIDENT" && (
        <div className="sl-account-tabs" aria-label={t("Nội dung hồ sơ")}>
          <button type="button" aria-pressed={view === "profile"} onClick={() => setView("profile")}>{t("Thông tin cá nhân")}</button>
          <button type="button" aria-pressed={view === "identity"} onClick={() => setView("identity")}>{t("Giấy tờ tùy thân")}</button>
        </div>
      )}
      {profile.role === "RESIDENT" && view === "identity" ? <IdentityDocumentsCard showToast={showToast} /> : (
        <div className="sl-account-columns">
          <section className="sl-account-card">
            <div className="sl-account-avatar-line">
              <div className="sl-account-avatar">
                {avatarSrc ? <img src={avatarSrc} alt={profile.displayName} /> : <span>{initials || "?"}</span>}
              </div>
              <div>
                <h2>{profile.displayName}</h2>
                <input ref={avatarInput} type="file" accept={AVATAR_RULE.types.join(",")} className="hidden" onChange={changeAvatar} />
                <button type="button" className="sl-account-link" onClick={() => avatarInput.current?.click()} disabled={uploadingAvatar}>
                  {uploadingAvatar ? t("Đang tải ảnh…") : t("Đổi ảnh đại diện")}
                </button>
                <small>{AVATAR_RULE.label}</small>
              </div>
            </div>
            <dl className="sl-account-details">
              <Info label={t("Họ và tên")} value={profile.displayName} />
              <Info label={t("Địa chỉ email")} value={profile.email} />
              <Info label={t("Số điện thoại")} value={profile.phone ?? "—"} />
              {profile.specialty != null && <Info label={t("Chuyên môn")} value={codeLabel(profile.specialty)} />}
              <Info label={t("Ngày sinh")} value={formatDate(profile.dateOfBirth)} />
              <Info label={t("Giới tính")} value={profile.gender ? GENDER_LABELS[profile.gender] : "—"} />
              <Info label={t("Địa chỉ thường trú")} value={profile.address ?? "—"} />
            </dl>
            <div className="sl-account-actions">
              <button type="button" className="sl-account-action" onClick={openEdit}><Pencil size={16} aria-hidden="true" /> {t("Chỉnh sửa hồ sơ")}</button>
              <Link className="sl-account-link" to="/account/password"><KeyRound size={16} aria-hidden="true" /> {t("Đổi mật khẩu")}</Link>
            </div>
          </section>
          {user && <AccountSummary title={t("Thông tin truy cập")} name="SmartLiving" role={user.role} email={profile.email}
            status={user.status} note={t("Thông tin cá nhân được dùng để liên hệ và xác nhận các hoạt động trong nhà trọ.")} />}
        </div>
      )}

      {/* Edit Profile Modal (UC-08) */}
      {editOpen && form && (
        <Modal title={t("Chỉnh sửa thông tin cá nhân")} onClose={closeEdit}>

            <form onSubmit={saveProfile} noValidate className="mt-4 space-y-3">
              <Field label={t("Tên hiển thị *")} error={fieldErrors.displayName}>
                <input
                  type="text"
                  maxLength={PROFILE_RULES.name.max}
                  value={form.displayName}
                  onChange={(e) => edit("displayName", e.target.value)}
                  className={`${inputClass} ${fieldErrors.displayName ? "border-red-400" : "border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"}`}
                />
              </Field>
              <Field label={profile?.specialty != null ? t("Số điện thoại *") : t("Số điện thoại")} error={fieldErrors.phone}>
                <input
                  type="tel"
                  maxLength={20}
                  placeholder="0901234567"
                  value={form.phone}
                  onChange={(e) => edit("phone", e.target.value)}
                  className={`${inputClass} ${fieldErrors.phone ? "border-red-400" : "border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"}`}
                />
              </Field>
              {profile?.specialty != null && (
                <Field label={t("Chuyên môn")} error={fieldErrors.specialty}>
                  <input
                    type="text"
                    list="profile-specialties"
                    maxLength={80}
                    value={form.specialty}
                    onChange={(e) => edit("specialty", e.target.value)}
                    className={`${inputClass} ${fieldErrors.specialty ? "border-red-400" : "border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"}`}
                  />
                  <datalist id="profile-specialties">
                    {["Electrical", "Plumbing", "AirConditioner", "Appliance", "Furniture", "Internet", "General"].map((s) => <option key={s} value={s} />)}
                  </datalist>
                </Field>
              )}
              {profile?.specialty != null && (
                <p className="-mt-2 text-[11px] text-slate-400">{t("Họ tên, số điện thoại và chuyên môn hiển thị cho mọi chủ nhà bạn làm việc cùng.")}</p>
              )}
              <div className="grid grid-cols-2 gap-3">
                <Field label={t("Ngày sinh")} error={fieldErrors.dateOfBirth}>
                  <input
                    type="date"
                    value={form.dateOfBirth}
                    min={isoDateYearsAgo(PROFILE_RULES.age.max)}
                    max={isoDateYearsAgo(PROFILE_RULES.age.min)}
                    onChange={(e) => edit("dateOfBirth", e.target.value)}
                    className={`${inputClass} ${fieldErrors.dateOfBirth ? "border-red-400" : "border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"}`}
                  />
                </Field>
                <Field label={t("Giới tính")} error={fieldErrors.gender}>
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
              <Field label={t("Địa chỉ thường trú (theo CCCD)")} error={fieldErrors.address}>
                <input
                  type="text"
                  maxLength={PROFILE_RULES.address.max}
                  value={form.address}
                  placeholder={t("Ví dụ: Số 12, đường Nguyễn Văn Cừ, phường An Hòa, quận Ninh Kiều, TP. Cần Thơ")}
                  onChange={(e) => edit("address", e.target.value)}
                  className={`${inputClass} ${fieldErrors.address ? "border-red-400" : "border-slate-300 focus:border-blue-500 focus:ring-2 focus:ring-blue-100"}`}
                />
              </Field>
              <p className="-mt-2 text-[11px] text-slate-400">{t("Ghi đúng như mục “Nơi thường trú” trên căn cước công dân.")}</p>

              <div className="flex justify-end gap-3 border-t border-slate-200 pt-3">
                <button
                  type="button"
                  onClick={closeEdit}
                  className="rounded-lg border border-slate-300 px-4 py-2 text-xs font-bold text-slate-900 hover:bg-slate-50"
                >
                  {t("Hủy")}
                </button>
                <button
                  type="submit"
                  disabled={saving}
                  className="rounded-lg bg-blue-600 px-5 py-2 text-xs font-semibold text-white hover:bg-blue-700 disabled:opacity-60"
                >
                  {saving ? t("Đang lưu...") : t("Lưu thay đổi")}
                </button>
              </div>
            </form>
        </Modal>
      )}
    </div>
  );
}

function Info({ label, value }: { label: string; value: string }) {
  return (
    <div className="sl-account-readout">
      <dt>{label}</dt>
      <dd>{value}</dd>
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
      ? t("Bạn chỉ được lưu tối đa {0} giấy tờ.", PROFILE_RULES.maxIdentityDocuments)
      : blockedByReview
        ? t("Bạn đang có một CCCD chờ chủ trọ xác minh. Vui lòng chờ kết quả trước khi tải CCCD khác.")
        : validateFile(file, IDENTITY_DOC_RULE)
          ?? (file && !(await hasAllowedContent(file, IDENTITY_DOC_RULE.types))
            ? t("Tệp không đúng định dạng (có thể đã bị đổi đuôi). Tệp phải là {0}.", IDENTITY_DOC_RULE.label)
            : null);
    setError(invalid);
    if (invalid || !file) return;
    setUploading(true);
    try {
      const { data, message } = await profileApi.uploadIdentityDocument(authFetch, docType, file);
      setDocuments((current) => [data, ...(current ?? [])]);
      setFile(null);
      if (fileInput.current) fileInput.current.value = "";
      showToast({ kind: "success", text: message ?? t("Tải giấy tờ thành công.") });
    } catch (e) {
      setError(errorText(e));
    } finally {
      setUploading(false);
    }
  };

  return (
    <div className="space-y-5 rounded-2xl border border-slate-200 bg-white p-6 shadow-sm">
      <div className="border-b border-slate-200 pb-4">
        <h3 className="text-base font-bold text-slate-900">{t("Giấy tờ định danh")}</h3>
        <p className="text-xs text-slate-500">
          {t("Dùng để xác minh hợp đồng thuê. Tệp được lưu riêng tư, chỉ bạn và chủ trọ đang quản lý bạn xem được. Đã tải")}{" "}
          {documents?.length ?? 0}/{PROFILE_RULES.maxIdentityDocuments} {t("giấy tờ.")}
        </p>
      </div>

      {docType === "IdCard" && hasIdCard && (
        <p className={`rounded-lg px-3 py-2 text-[11px] ${pendingIdCard ? "bg-amber-50 text-amber-800" : "bg-slate-50 text-slate-500"}`}>
          {pendingIdCard
            ? t("CCCD mới của bạn đang chờ chủ trọ xác minh. Bạn sẽ nhận thông báo khi có kết quả.")
            : t("Bạn đã có CCCD. CCCD tải lên từ lần thứ 2 sẽ được gửi cho chủ trọ xác minh trước khi sử dụng.")}
        </p>
      )}

      <form onSubmit={submit} className="flex flex-col gap-3 sm:flex-row sm:items-end">
        <label className="block">
          <span className="text-xs font-bold text-slate-900">{t("Loại giấy tờ")}</span>
          <select
            value={docType}
            onChange={(e) => setDocType(e.target.value as IdentityDocType)}
            className={`${inputClass} border-slate-300`}
          >
            {(Object.keys(DOC_TYPE_LABELS) as IdentityDocType[]).map((row2) => (
              <option key={row2} value={row2}>
                {DOC_TYPE_LABELS[row2]}
              </option>
            ))}
          </select>
        </label>
        <label className="block flex-1">
          <span className="text-xs font-bold text-slate-900">{t("Tệp (")}{IDENTITY_DOC_RULE.label})</span>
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
          {uploading ? t("Đang tải lên...") : atLimit ? t("Đã đủ số lượng") : blockedByReview ? t("Đang chờ xác minh") : t("Tải lên")}
        </button>
      </form>
      <ErrorToast message={error} />

      {documents === null ? (
        <p className="text-sm text-slate-500">{t("Đang tải danh sách...")}</p>
      ) : documents.length === 0 ? (
        <p className="text-sm text-slate-500">{t("Bạn chưa tải lên giấy tờ nào.")}</p>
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
                {d.rejectReason && <p className="text-[11px] text-red-700">{t("Lý do:")} {d.rejectReason}</p>}
              </div>
              <button
                type="button"
                onClick={() => profileApi.openIdentityDocument(authFetch, d.id).catch((e) => setError(errorText(e)))}
                className="rounded-lg border border-slate-300 px-3 py-1.5 text-xs font-bold text-slate-900 hover:bg-slate-50"
              >
                {t("Xem tệp")}
              </button>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
