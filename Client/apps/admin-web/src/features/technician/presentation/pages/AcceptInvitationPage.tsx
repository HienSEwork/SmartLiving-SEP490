import { useEffect, useMemo, useState, type FormEvent } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { createInvitationApi } from "../../data/datasources/technicianApi";
import { describeTechnicianError, type InvitationPreview } from "../../domain/entities/technician";
import { formatDateTime } from "../../../../shared/lib/format";

const inputClass =
  "mt-1 w-full rounded-xl border border-slate-300 bg-white p-3 text-sm text-slate-900 focus:border-brand-500 focus:outline-none";

const formatDate = (value: string) => formatDateTime(value);

/** Same rule as the server and every other account: 8–128 characters with letters and numbers. */
function passwordProblem(password: string, confirm: string): string | null {
  if (password.length < 8 || password.length > 128 || !/\p{L}/u.test(password) || !/\d/.test(password)) {
    return "Mật khẩu tối thiểu 8 ký tự, gồm cả chữ và số.";
  }
  return password === confirm ? null : "Mật khẩu xác nhận không khớp.";
}

/** FE-14 public page: the invited technician checks the invitation and sets their own password. */
export function AcceptInvitationPage() {
  const [params] = useSearchParams();
  const token = params.get("token") ?? "";
  const api = useMemo(() => createInvitationApi(), []);
  const [preview, setPreview] = useState<InvitationPreview | null>(null);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);
  const [createdEmail, setCreatedEmail] = useState<string | null>(null);

  useEffect(() => {
    if (!token) {
      setLoadError("Liên kết mời không hợp lệ. Hãy mở đúng liên kết trong email hoặc nhờ chủ nhà gửi lại.");
      return;
    }
    let cancelled = false;
    api.preview(token)
      .then((result) => !cancelled && setPreview(result))
      .catch((e) => !cancelled && setLoadError(describeTechnicianError(e)));
    return () => {
      cancelled = true;
    };
  }, [api, token]);

  const submit = async (event: FormEvent) => {
    event.preventDefault();
    const problem = passwordProblem(password, confirm);
    if (problem) {
      setError(problem);
      return;
    }
    setBusy(true);
    setError(null);
    try {
      setCreatedEmail((await api.accept(token, password, confirm)).email);
    } catch (e) {
      setError(describeTechnicianError(e));
    } finally {
      setBusy(false);
    }
  };

  return (
    <main className="flex min-h-screen items-center justify-center bg-slate-50 p-4">
      <div className="w-full max-w-md rounded-3xl border border-slate-200 bg-white p-8 shadow-sm">
        <div className="page-eyebrow">SmartLiving</div>
        <h1 className="page-title mt-1">Tạo tài khoản kỹ thuật viên</h1>

        {createdEmail ? (
          <div className="mt-6 space-y-4">
            <p className="rounded-xl border border-emerald-200 bg-emerald-50 p-3 text-sm text-emerald-800">
              Đã tạo tài khoản cho <b>{createdEmail}</b>. Bạn có thể đăng nhập để xem và nhận việc sửa chữa.
            </p>
            <Link to="/login" className="block w-full rounded-xl bg-brand-600 px-4 py-3 text-center text-sm font-bold text-white hover:bg-brand-700">
              Đăng nhập
            </Link>
          </div>
        ) : loadError ? (
          <div className="mt-6 space-y-4">
            <p className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-sm text-rose-700" role="alert">{loadError}</p>
            <Link to="/login" className="block text-center text-sm font-semibold text-brand-700 hover:underline">Về trang đăng nhập</Link>
          </div>
        ) : !preview ? (
          <p className="mt-6 text-sm text-slate-500">Đang kiểm tra lời mời...</p>
        ) : (
          <form className="mt-6 space-y-4" onSubmit={submit} noValidate>
            <div className="rounded-xl bg-slate-50 p-3 text-sm text-slate-500">
              <b className="text-slate-900">{preview.ownerName}</b> mời bạn tham gia làm kỹ thuật viên với tên{" "}
              <b className="text-slate-900">{preview.technicianName}</b>.
              <div className="mt-1 text-xs">Email đăng nhập: <b className="text-slate-900">{preview.email}</b> • Hết hạn {formatDate(preview.expiresAt)}</div>
            </div>
            {error && <p className="rounded-xl border border-rose-200 bg-rose-50 p-3 text-sm text-rose-700" role="alert">{error}</p>}
            <label className="block text-sm font-semibold text-slate-900">
              Mật khẩu
              <input type="password" autoComplete="new-password" className={inputClass} value={password} onChange={(e) => setPassword(e.target.value)} />
              <span className="mt-1 block text-xs font-normal text-slate-400">Tối thiểu 8 ký tự, gồm cả chữ và số. Chỉ bạn biết mật khẩu này.</span>
            </label>
            <label className="block text-sm font-semibold text-slate-900">
              Xác nhận mật khẩu
              <input type="password" autoComplete="new-password" className={inputClass} value={confirm} onChange={(e) => setConfirm(e.target.value)} />
            </label>
            <button type="submit" disabled={busy} className="w-full rounded-xl bg-brand-600 px-4 py-3 text-sm font-bold text-white hover:bg-brand-700 disabled:opacity-60">
              {busy ? "Đang tạo tài khoản..." : "Tạo tài khoản"}
            </button>
          </form>
        )}
      </div>
    </main>
  );
}
