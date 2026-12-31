import { useEffect, useMemo, useState, type FormEvent } from "react";
import { PublicFormLayout } from "../../../../shared/ui/PublicFormLayout";
import { Link, useSearchParams } from "react-router-dom";
import { createInvitationApi } from "../../data/datasources/technicianApi";
import {
  SPECIALTY_SUGGESTIONS,
  TechnicianApiError,
  describeTechnicianError,
  type InvitationPreview,
} from "../../domain/entities/technician";
import { formatDateTime } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";
import { nameProblem, phoneProblem } from "../../../../shared/lib/personInfo";

const inputClass =
  "mt-1 w-full rounded-xl border border-slate-300 bg-white p-3 text-sm text-slate-900 focus:border-brand-600 focus:outline-none";

const formatDate = (value: string) => formatDateTime(value);

/** Same rules as the server: name and phone as on My profile (UC-08), specialty, and a password with letters and numbers. */
function formProblem(fullName: string, phone: string, specialty: string, password: string, confirm: string): string | null {
  if (!fullName.trim()) return t("Vui lòng nhập {0}.", t("họ tên"));
  const badName = nameProblem(fullName, t("Họ tên"));
  if (badName) return badName;
  if (!phone.trim()) return t("Vui lòng nhập {0}.", t("số điện thoại"));
  const badPhone = phoneProblem(phone);
  if (badPhone) return badPhone;
  if (!specialty.trim()) return t("Vui lòng nhập {0}.", t("chuyên môn"));
  if (password.length < 8 || password.length > 128 || !/\p{L}/u.test(password) || !/\d/.test(password)) {
    return t("Mật khẩu tối thiểu 8 ký tự, gồm cả chữ và số.");
  }
  return password === confirm ? null : t("Mật khẩu xác nhận không khớp.");
}

/** FE-14 public page: the invited technician enters their own profile and sets their password. */
export function AcceptInvitationPage() {
  const [params] = useSearchParams();
  const token = params.get("token") ?? "";
  const api = useMemo(() => createInvitationApi(), []);
  const [preview, setPreview] = useState<InvitationPreview | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [fullName, setFullName] = useState("");
  const [phone, setPhone] = useState("");
  const [specialty, setSpecialty] = useState("");
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [createdEmail, setCreatedEmail] = useState<string | null>(null);

  useEffect(() => {
    if (!token) {
      setLoadError(t("Liên kết mời không hợp lệ. Hãy mở đúng liên kết trong email hoặc nhờ chủ nhà gửi lại."));
      return;
    }
    let cancelled = false;
    api.preview(token)
      .then((result) => {
        if (cancelled) return;
        setPreview(result);
        // An old roster entry comes with what the owner had entered; the technician can change it.
        setFullName(result.technicianName ?? "");
        setPhone(result.phone ?? "");
        setSpecialty(result.specialty ?? "");
      })
      .catch((e) => !cancelled && setLoadError(describeTechnicianError(e)));
    return () => {
      cancelled = true;
    };
  }, [api, token]);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    const problem = formProblem(fullName, phone, specialty, password, confirm);
    if (problem) {
      setError(problem);
      return;
    }
    setBusy(true);
    setError(null);
    try {
      const profile = { fullName: fullName.trim(), phone: phone.trim(), specialty: specialty.trim() };
      setCreatedEmail((await api.accept(token, profile, password, confirm)).email);
    } catch (e) {
      // Here EMAIL_IN_USE means the technician already has an account: the invitation waits in the app.
      setError(e instanceof TechnicianApiError && e.code === "EMAIL_IN_USE"
        ? t("Email này đã có tài khoản SmartLiving. Vui lòng đăng nhập và chấp nhận lời mời tại trang Công việc của tôi.")
        : describeTechnicianError(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <PublicFormLayout eyebrow={t("Lời mời kỹ thuật viên")} title={t("Nhận lời mời kỹ thuật viên.")}
      subtitle={preview && !createdEmail ? t("Nhập thông tin của bạn và đặt mật khẩu để đăng nhập, nhận công việc đầu tiên.") : undefined}
      footer={!createdEmail && !loadError ? <Link to="/login">{t("Đã có tài khoản? Đăng nhập")}</Link> : undefined}>
        {createdEmail ? (
          <div className="mt-6 space-y-4">
            <p className="rounded-xl border border-emerald-200 bg-emerald-50 p-3 text-sm text-emerald-800">
              {t("Đã tạo tài khoản cho")} <b>{createdEmail}</b>{t(". Bạn có thể đăng nhập để xem và nhận việc sửa chữa.")}
            </p>
            <Link to="/login" className="block w-full rounded-xl bg-brand-600 px-4 py-3 text-center text-sm font-bold text-white hover:bg-brand-700">
              {t("Đăng nhập")}
            </Link>
          </div>
        ) : loadError ? (
          <div className="mt-6 space-y-4">
            <p className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-sm text-rose-700" role="alert">{loadError}</p>
            <Link to="/login" className="block text-center text-sm font-semibold text-brand-700 hover:underline">{t("Về trang đăng nhập")}</Link>
          </div>
        ) : !preview ? (
          <p className="mt-6 text-sm text-slate-500">{t("Đang kiểm tra lời mời...")}</p>
        ) : (
          <form className="space-y-4" onSubmit={submit} noValidate>
            <div className="rounded-xl bg-slate-50 p-3 text-sm text-slate-500">
              <b className="text-slate-900">{preview.ownerName}</b> {t("mời bạn tham gia đội kỹ thuật.")}
              <div className="mt-1 text-xs">{t("Email đăng nhập:")} <b className="text-slate-900">{preview.email}</b> {t("• Hết hạn")} {formatDate(preview.expiresAt)}</div>
            </div>
            {error && <p className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-sm text-rose-700" role="alert">{error}</p>}
            <label className="block text-sm font-semibold text-slate-900">
              {t("Họ tên")}
              <input autoComplete="name" maxLength={150} className={inputClass} value={fullName} onChange={(e) => setFullName(e.target.value)} />
            </label>
            <label className="block text-sm font-semibold text-slate-900">
              {t("Số điện thoại")}
              <input type="tel" autoComplete="tel" maxLength={20} className={inputClass} value={phone} onChange={(e) => setPhone(e.target.value)} />
            </label>
            <label className="block text-sm font-semibold text-slate-900">
              {t("Chuyên môn")}
              <input list="invite-specialties" maxLength={80} className={inputClass} value={specialty} onChange={(e) => setSpecialty(e.target.value)} />
              <datalist id="invite-specialties">
                {SPECIALTY_SUGGESTIONS.map((s) => <option key={s} value={s} />)}
              </datalist>
              <span className="mt-1 block text-xs font-normal text-slate-500">{t("Chủ nhà sẽ thấy thông tin này. Bạn có thể sửa sau trong trang Hồ sơ của tôi.")}</span>
            </label>
            <label className="block text-sm font-semibold text-slate-900">
              {t("Mật khẩu")}
              <input type="password" autoComplete="new-password" className={inputClass} value={password} onChange={(e) => setPassword(e.target.value)} />
              <span className="mt-1 block text-xs font-normal text-slate-500">{t("Tối thiểu 8 ký tự, gồm cả chữ và số. Chỉ bạn biết mật khẩu này.")}</span>
            </label>
            <label className="block text-sm font-semibold text-slate-900">
              {t("Xác nhận mật khẩu")}
              <input type="password" autoComplete="new-password" className={inputClass} value={confirm} onChange={(e) => setConfirm(e.target.value)} />
            </label>
            <button type="submit" disabled={busy} className="w-full rounded-xl bg-brand-600 px-4 py-3 text-sm font-bold text-white hover:bg-brand-700 disabled:opacity-60">
              {busy ? t("Đang kích hoạt…") : t("Kích hoạt tài khoản")}
            </button>
          </form>
        )}
    </PublicFormLayout>
  );
}
