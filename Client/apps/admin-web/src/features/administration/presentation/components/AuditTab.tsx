import { useCallback, useEffect, useState } from "react";
import { Search } from "lucide-react";
import { Pagination, type PageState } from "../../../../shared/ui/Pagination";
import { useAuth } from "../../../auth";
import { userAdminApi } from "../../data/userAdminApi";
import { AUDIT_ACTION_LABEL, type AuditLogPage } from "../../domain/user-admin";
import { EmptyState, ErrorBanner, fieldClass, formatDateTime } from "./AdminUi";

const PAGE_SIZE = 20;

/** UC-96 View Audit Logs: read-only, newest first, filtered and paged on the server. */
export function AuditTab() {
  const { getAccessToken } = useAuth();
  const [action, setAction] = useState("");
  const [search, setSearch] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  const [page, setPage] = useState(1);
  const [result, setResult] = useState<AuditLogPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>();

  const load = useCallback(async () => {
    setLoading(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      setResult(await userAdminApi.listAuditLogs(token, { action, search, from, to, page, pageSize: PAGE_SIZE }));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, [getAccessToken, action, search, from, to, page]);

  useEffect(() => {
    const timer = window.setTimeout(load, 300);
    return () => window.clearTimeout(timer);
  }, [load]);

  // Any filter change starts again from the first page.
  useEffect(() => setPage(1), [action, search, from, to]);

  const items = result?.items ?? [];
  const pageState: PageState<unknown> = {
    items,
    page,
    pageSize: PAGE_SIZE,
    total: result?.total ?? 0,
    pageCount: Math.max(1, Math.ceil((result?.total ?? 0) / PAGE_SIZE)),
    setPage,
  };

  return (
    <div className="space-y-4">
      <div className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:grid-cols-2 lg:grid-cols-[minmax(0,1.4fr)_minmax(0,1fr)_auto_auto]">
        <label className="relative">
          <span className="sr-only">Tìm theo mã đối tượng hoặc chi tiết</span>
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" aria-hidden="true" />
          <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Mã đối tượng hoặc nội dung chi tiết" className={`${fieldClass} pl-9`} />
        </label>
        <select value={action} onChange={(e) => setAction(e.target.value)} aria-label="Lọc theo hành động" className={fieldClass}>
          <option value="">Mọi hành động</option>
          {Object.entries(AUDIT_ACTION_LABEL).map(([code, label]) => <option key={code} value={code}>{label}</option>)}
        </select>
        <label className="flex items-center gap-2 text-sm text-slate-500">
          Từ
          <input type="date" value={from} max={to || undefined} onChange={(e) => setFrom(e.target.value)} className={fieldClass} />
        </label>
        <label className="flex items-center gap-2 text-sm text-slate-500">
          đến
          <input type="date" value={to} min={from || undefined} onChange={(e) => setTo(e.target.value)} className={fieldClass} />
        </label>
      </div>

      {error && <ErrorBanner message={error} onRetry={load} />}

      <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
        {loading && !result ? (
          <div className="space-y-2 p-4">{[1, 2, 3, 4].map((i) => <div key={i} className="h-10 animate-pulse rounded-lg bg-slate-100" />)}</div>
        ) : items.length === 0 ? (
          <EmptyState />
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[820px] text-left text-sm">
              <thead className="bg-slate-50 text-xs font-semibold text-slate-500">
                <tr>
                  <th className="px-4 py-3">Thời gian</th>
                  <th className="px-4 py-3">Người thực hiện</th>
                  <th className="px-4 py-3">Hành động</th>
                  <th className="px-4 py-3">Đối tượng</th>
                  <th className="px-4 py-3">Chi tiết</th>
                  <th className="px-4 py-3">IP</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {items.map((log) => (
                  <tr key={log.id} className="align-top">
                    <td className="whitespace-nowrap px-4 py-3 text-slate-600">{formatDateTime(log.createdAt)}</td>
                    <td className="px-4 py-3">
                      {log.actorEmail ? (
                        <>
                          <p className="font-medium text-slate-900">{log.actorName}</p>
                          <p className="text-xs text-slate-500">{log.actorEmail}</p>
                        </>
                      ) : (
                        <span className="text-slate-400">Hệ thống / khách</span>
                      )}
                    </td>
                    <td className="px-4 py-3 font-medium text-slate-800">{AUDIT_ACTION_LABEL[log.action] ?? log.action}</td>
                    <td className="px-4 py-3">
                      <p className="text-slate-700">{log.entityName}</p>
                      <p className="max-w-[12rem] truncate font-mono text-[11px] text-slate-400" title={log.entityId}>{log.entityId || "—"}</p>
                    </td>
                    <td className="max-w-xs px-4 py-3 text-slate-600">{log.detail ?? "—"}</td>
                    <td className="whitespace-nowrap px-4 py-3 text-xs text-slate-500">{log.ipAddress ?? "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
      <Pagination state={pageState} unit="bản ghi" />
    </div>
  );
}
