import { DetailList } from "../../../../shared/ui/WorkspaceUi";
import { useCallback, useEffect, useState } from "react";
import { Lock, LockOpen, Search, UserCog } from "lucide-react";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { useAuth } from "../../../auth";
import { userAdminApi } from "../../data/userAdminApi";
import { ROLE_LABEL, ROLES, STATUS_LABEL, type UserAdminItem, type UserRole, type UserStatus } from "../../domain/user-admin";
import { ConfirmDialog, EmptyState, ErrorBanner, fieldClass, formatDateTime, RoleBadge, StatusBadge } from "./AdminUi";

const MAX_REASON = 300;

type Action = { kind: "lock" | "unlock" | "role"; user: UserAdminItem };

/** UC-92 list and search, UC-93 lock / unlock, UC-94 change role. */
export function UsersTab({ onDone }: { onDone: (message: string) => void }) {
  const { getAccessToken, user: me } = useAuth();
  const [search, setSearch] = useState("");
  const [role, setRole] = useState<UserRole | "">("");
  const [status, setStatus] = useState<UserStatus | "">("");
  const [users, setUsers] = useState<UserAdminItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>();
  const page = usePagination(users, 20);
  const [selectedId, setSelectedId] = useState<string>();
  const selected = page.items.find(user => user.id === selectedId) ?? page.items[0];

  const [action, setAction] = useState<Action | null>(null);
  const [reason, setReason] = useState("");
  const [nextRole, setNextRole] = useState<UserRole>("RESIDENT");
  const [busy, setBusy] = useState(false);
  const [actionError, setActionError] = useState<string>();

  const load = useCallback(async () => {
    setLoading(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      setUsers(await userAdminApi.listUsers(token, { search, role, status }));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, [getAccessToken, search, role, status]);

  // Search waits for a short pause in typing; role and status reload at once through the same effect.
  useEffect(() => {
    const timer = window.setTimeout(load, 300);
    return () => window.clearTimeout(timer);
  }, [load]);

  function open(kind: Action["kind"], user: UserAdminItem) {
    setAction({ kind, user });
    setReason("");
    setNextRole(user.role === "RESIDENT" ? "OWNER" : "RESIDENT");
    setActionError(undefined);
  }

  async function confirm() {
    if (!action) return;
    setBusy(true);
    setActionError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      const { user } = action;
      const updated =
        action.kind === "lock"
          ? await userAdminApi.lockUser(token, user.id, reason.trim())
          : action.kind === "unlock"
            ? await userAdminApi.unlockUser(token, user.id)
            : await userAdminApi.changeRole(token, user.id, nextRole);
      setUsers((prev) => prev.map((u) => (u.id === updated.id ? updated : u)));
      setAction(null);
      onDone(
        action.kind === "lock"
          ? `Đã khoá tài khoản ${user.email}.`
          : action.kind === "unlock"
            ? `Đã mở khoá tài khoản ${user.email}.`
            : `Đã đổi vai trò của ${user.email} thành ${ROLE_LABEL[nextRole]}.`,
      );
    } catch (e) {
      setActionError((e as Error).message);
    } finally {
      setBusy(false);
    }
  }

  return (
    <div className="space-y-4">
      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:flex-row sm:items-center">
        <label className="relative flex-1">
          <span className="sr-only">Tìm kiếm người dùng</span>
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" aria-hidden="true" />
          <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Tìm theo email hoặc họ tên" className={`${fieldClass} pl-9`} />
        </label>
        <select value={role} onChange={(e) => setRole(e.target.value as UserRole | "")} aria-label="Lọc theo vai trò" className={`${fieldClass} sm:w-48`}>
          <option value="">Mọi vai trò</option>
          {ROLES.map((r) => <option key={r} value={r}>{ROLE_LABEL[r]}</option>)}
        </select>
        <select value={status} onChange={(e) => setStatus(e.target.value as UserStatus | "")} aria-label="Lọc theo trạng thái" className={`${fieldClass} sm:w-48`}>
          <option value="">Mọi trạng thái</option>
          {(Object.keys(STATUS_LABEL) as UserStatus[]).map((s) => <option key={s} value={s}>{STATUS_LABEL[s]}</option>)}
        </select>
      </div>

      {error && <ErrorBanner message={error} onRetry={load} />}

      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1.75fr)_minmax(0,1fr)]">
      <section className="min-w-0 overflow-hidden rounded-2xl border border-slate-200 bg-white">
        <h2 className="px-4 py-4 text-lg font-bold text-slate-900">Danh sách người dùng</h2>
        {loading && users.length === 0 ? (
          <div className="space-y-2 p-4">{[1, 2, 3, 4].map((i) => <div key={i} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}</div>
        ) : users.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[480px] text-left text-sm">
              <thead className="bg-slate-50 text-xs font-semibold text-slate-500">
                <tr>
                  <th className="px-4 py-3">Người dùng</th>
                  <th className="px-4 py-3">Vai trò</th>
                  <th className="px-4 py-3">Trạng thái</th>

                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {page.items.map((u) => (
                  <tr key={u.id} className={selected?.id === u.id ? "bg-blue-50" : "hover:bg-slate-50"}>
                    <td className="px-4 py-3">
                      <button type="button" className="min-h-9 font-semibold text-blue-700 hover:underline" aria-pressed={selected?.id === u.id}
                        onClick={() => { setSelectedId(u.id); document.getElementById("admin-user-detail")?.focus(); }}>
                        {u.displayName}
                        {u.id === me?.id && <span className="ml-2 text-xs font-medium text-slate-400">(bạn)</span>}
                      </button>
                      <p className="text-xs text-slate-500">{u.email}</p>
                    </td>
                    <td className="px-4 py-3"><RoleBadge role={u.role} /></td>
                    <td className="px-4 py-3">
                      <StatusBadge status={u.status} />
                      {u.status === "LOCKED" && u.lockReason && (
                        <p className="mt-1 max-w-[16rem] truncate text-xs text-slate-500" title={u.lockReason}>Lý do: {u.lockReason}</p>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <Pagination state={page} unit="người dùng" />
      </section>
      {selected && <section id="admin-user-detail" tabIndex={-1} className="min-w-0 rounded-2xl border border-slate-200 bg-white p-4 sm:p-5">
        <p className="text-xs font-bold uppercase tracking-wider text-blue-700">Hồ sơ tài khoản</p>
        <h2 className="mt-2 break-words text-xl font-bold text-slate-900">{selected.displayName}</h2>
        <DetailList rows={[["Vai trò",ROLE_LABEL[selected.role]],["Trạng thái",STATUS_LABEL[selected.status]],["Email",selected.email],["Điện thoại", selected.phone || "Chưa bổ sung"],
          ["Ngày tạo",formatDateTime(selected.createdAt)],["Đăng nhập gần nhất",formatDateTime(selected.lastLoginAt)],...(selected.lockReason ? [["Lý do khoá",selected.lockReason] as const] : [])]} />
                      <div className="flex flex-wrap gap-2">
                        <button type="button" onClick={() => open("role", selected)} className="inline-flex items-center gap-1.5 rounded-lg border border-slate-200 px-2.5 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50">
                          <UserCog className="h-3.5 w-3.5" aria-hidden="true" /> Đổi vai trò
                        </button>
                        {selected.status === "LOCKED" ? (
                          <button type="button" onClick={() => open("unlock", selected)} className="inline-flex items-center gap-1.5 rounded-lg border border-emerald-200 px-2.5 py-1.5 text-xs font-semibold text-emerald-700 hover:bg-emerald-50">
                            <LockOpen className="h-3.5 w-3.5" aria-hidden="true" /> Mở khoá
                          </button>
                        ) : (
                          <button type="button" onClick={() => open("lock", selected)} className="inline-flex items-center gap-1.5 rounded-lg border border-rose-200 px-2.5 py-1.5 text-xs font-semibold text-rose-700 hover:bg-rose-50">
                            <Lock className="h-3.5 w-3.5" aria-hidden="true" /> Khoá
                          </button>
                        )}
                      </div>
      </section>}
      </div>

      {action?.kind === "lock" && (
        <ConfirmDialog
          title={`Khoá tài khoản ${action.user.email}?`}
          confirmLabel="Khoá tài khoản"
          tone="danger"
          busy={busy}
          error={actionError}
          confirmDisabled={!reason.trim()}
          onConfirm={confirm}
          onClose={() => setAction(null)}
        >
          <p>Tài khoản sẽ bị đăng xuất khỏi mọi thiết bị và không thể đăng nhập cho tới khi được mở khoá.</p>
          <label className="block">
            <span className="font-medium text-slate-700">Lý do khoá</span>
            <textarea value={reason} onChange={(e) => setReason(e.target.value.slice(0, MAX_REASON))} rows={3} autoFocus className={`${fieldClass} mt-1`} />
            <span className="mt-1 block text-right text-xs text-slate-400">{reason.length}/{MAX_REASON}</span>
          </label>
        </ConfirmDialog>
      )}
      {action?.kind === "unlock" && (
        <ConfirmDialog title={`Mở khoá tài khoản ${action.user.email}?`} confirmLabel="Mở khoá" busy={busy} error={actionError} onConfirm={confirm} onClose={() => setAction(null)}>
          <p>Người dùng có thể đăng nhập lại ngay sau khi mở khoá.</p>
          {action.user.lockReason && <p className="rounded-lg bg-slate-50 px-3 py-2">Lý do đã khoá: {action.user.lockReason}</p>}
        </ConfirmDialog>
      )}
      {action?.kind === "role" && (
        <ConfirmDialog title={`Đổi vai trò của ${action.user.email}`} confirmLabel="Lưu vai trò" busy={busy} error={actionError} confirmDisabled={nextRole === action.user.role} onConfirm={confirm} onClose={() => setAction(null)}>
          <p>Vai trò hiện tại: <strong>{ROLE_LABEL[action.user.role]}</strong>. Người dùng sẽ phải đăng nhập lại để dùng quyền mới.</p>
          <label className="block">
            <span className="font-medium text-slate-700">Vai trò mới</span>
            <select value={nextRole} onChange={(e) => setNextRole(e.target.value as UserRole)} className={`${fieldClass} mt-1`}>
              {ROLES.map((r) => <option key={r} value={r}>{ROLE_LABEL[r]}</option>)}
            </select>
          </label>
        </ConfirmDialog>
      )}
    </div>
  );
}
