import { useCallback, useEffect, useMemo, useState } from "react";
import { Search, X } from "lucide-react";
import { Pagination, type PageState } from "../../../../shared/ui/Pagination";
import { useAuth } from "../../../auth";
import { userAdminApi } from "../../data/userAdminApi";
import { AUDIT_ACTION_LABEL, ENTITY_LABEL, ROLE_LABEL, type AuditActionOption, type AuditLogDetail, type AuditLogPage } from "../../domain/user-admin";
import { EmptyState, ErrorBanner, fieldClass, formatDateTime } from "./AdminUi";
import { t } from "../../../../shared/i18n/language";
import { DateInput } from "../../../../shared/ui/DateInput";

const PAGE_SIZE = 20;
const actionLabel = (code: string) => AUDIT_ACTION_LABEL[code] ?? code;
const entityLabel = (name: string) => ENTITY_LABEL[name] ?? name;
/** A GUID is shortened to its first block ("3f2a9c1e…"); the full value stays in the tooltip and the search. */
const shortId = (id: string | null | undefined) => (!id ? "—" : /^[0-9a-f]{8}-[0-9a-f-]{27}$/i.test(id) ? `${id.slice(0, 8)}…` : id);

/** UC-96 View Audit Logs: read-only, newest first, filtered and paged on the server; a row opens its detail. */
export function AuditTab() {
  const { getAccessToken } = useAuth();
  const [action, setAction] = useState("");
  const [entityName, setEntityName] = useState("");
  const [search, setSearch] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");
  // Session renewals are logged every few minutes per signed-in user; hidden by default so real actions stand out.
  const [hideRefresh, setHideRefresh] = useState(true);
  const [page, setPage] = useState(1);
  const [result, setResult] = useState<AuditLogPage | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>();
  const [actions, setActions] = useState<AuditActionOption[]>([]);
  const [detail, setDetail] = useState<AuditLogDetail | "loading" | { error: string } | null>(null);

  // Filter options: every action code present in the log, grouped by the kind of record it targets.
  useEffect(() => {
    (async () => {
      try {
        const token = await getAccessToken();
        if (token) setActions(await userAdminApi.listAuditActions(token));
      } catch {
        // the list still works without the options
      }
    })();
  }, [getAccessToken]);

  const entities = useMemo(() => [...new Set(actions.map((a) => a.entityName))].sort((a, b) => entityLabel(a).localeCompare(entityLabel(b), "vi")), [actions]);
  const actionGroups = useMemo(() => {
    const shown = entityName ? actions.filter((a) => a.entityName === entityName) : actions;
    const groups = new Map<string, AuditActionOption[]>();
    shown.forEach((a) => groups.set(a.entityName, [...(groups.get(a.entityName) ?? []), a]));
    return [...groups.entries()].sort(([a], [b]) => entityLabel(a).localeCompare(entityLabel(b), "vi"));
  }, [actions, entityName]);

  const load = useCallback(async () => {
    setLoading(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      setResult(await userAdminApi.listAuditLogs(token, { action, entityName, search, from, to, hideSessionRefresh: hideRefresh || undefined, page, pageSize: PAGE_SIZE }));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, [getAccessToken, action, entityName, search, from, to, hideRefresh, page]);

  useEffect(() => {
    const timer = window.setTimeout(load, 300);
    return () => window.clearTimeout(timer);
  }, [load]);

  // Any filter change starts again from the first page.
  useEffect(() => setPage(1), [action, entityName, search, from, to, hideRefresh]);

  async function openDetail(id: string) {
    setDetail("loading");
    try {
      const token = await getAccessToken();
      if (!token) return;
      setDetail(await userAdminApi.getAuditLog(token, id));
    } catch (e) {
      setDetail({ error: (e as Error).message });
    }
  }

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
      <div className="grid gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:grid-cols-2 xl:grid-cols-[minmax(0,1.3fr)_minmax(0,1fr)_minmax(0,1fr)_auto_auto]">
        <label className="relative">
          <span className="sr-only">{t("Tìm theo mã đối tượng hoặc chi tiết")}</span>
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" aria-hidden="true" />
          <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={t("Mã đối tượng hoặc nội dung chi tiết")} className={`${fieldClass} pl-9`} />
        </label>
        <select value={entityName} onChange={(e) => { setEntityName(e.target.value); setAction(""); }} aria-label={t("Lọc theo loại đối tượng")} className={fieldClass}>
          <option value="">{t("Mọi loại đối tượng")}</option>
          {entities.map((name) => <option key={name} value={name}>{entityLabel(name)}</option>)}
        </select>
        <select value={action} onChange={(e) => setAction(e.target.value)} aria-label={t("Lọc theo hành động")} className={fieldClass}>
          <option value="">{t("Mọi hành động")}</option>
          {actionGroups.map(([group, options]) => (
            <optgroup key={group} label={entityLabel(group)}>
              {options.map((o) => <option key={o.action} value={o.action}>{actionLabel(o.action)} ({o.count})</option>)}
            </optgroup>
          ))}
        </select>
        <label className="flex items-center gap-2 text-sm text-slate-500">
          {t("Từ")}
          <DateInput value={from} max={to || undefined} onChange={setFrom} className={fieldClass} />
        </label>
        <label className="flex items-center gap-2 text-sm text-slate-500">
          {t("đến")}
          <DateInput value={to} min={from || undefined} onChange={setTo} className={fieldClass} />
        </label>
      </div>

      <label className="flex w-fit cursor-pointer items-center gap-2 text-sm text-slate-600">
        <input type="checkbox" checked={hideRefresh} onChange={(e) => setHideRefresh(e.target.checked)} className="h-4 w-4 rounded border-slate-300 text-blue-600" />
        {t("Ẩn các lần gia hạn phiên đăng nhập")}
      </label>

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
                  <th className="px-4 py-3">{t("Thời gian")}</th>
                  <th className="px-4 py-3">{t("Người thực hiện")}</th>
                  <th className="px-4 py-3">{t("Hành động")}</th>
                  <th className="px-4 py-3">{t("Đối tượng")}</th>
                  <th className="px-4 py-3">{t("Chi tiết")}</th>
                  <th className="px-4 py-3">IP</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {items.map((log) => (
                  <tr key={log.id} onClick={() => openDetail(log.id)} className="cursor-pointer align-top hover:bg-blue-50/40" title={t("Xem chi tiết")}>
                    <td className="whitespace-nowrap px-4 py-3 text-slate-600">{formatDateTime(log.createdAt)}</td>
                    <td className="px-4 py-3">
                      {log.actorEmail ? (
                        <>
                          <p className="font-medium text-slate-900">{log.actorName}</p>
                          <p className="text-xs text-slate-500">{log.actorEmail}</p>
                        </>
                      ) : (
                        <span className="text-slate-400">{t("Hệ thống / khách")}</span>
                      )}
                    </td>
                    <td className="px-4 py-3 font-medium text-slate-800">{actionLabel(log.action)}</td>
                    <td className="px-4 py-3">
                      <p className="text-slate-700">{entityLabel(log.entityName)}</p>
                      <p className="max-w-[12rem] truncate font-mono text-[11px] text-slate-400" title={log.entityId}>{shortId(log.entityId)}</p>
                    </td>
                    <td className="max-w-xs truncate px-4 py-3 text-slate-600">{log.detail ?? "—"}</td>
                    <td className="whitespace-nowrap px-4 py-3 text-xs text-slate-500">{log.ipAddress ?? "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
      <Pagination state={pageState} unit={t("bản ghi")} />

      {detail && <AuditDetailDialog detail={detail} onClose={() => setDetail(null)} onShowHistory={(name, id) => { setDetail(null); setAction(""); setEntityName(name); setSearch(id); }} />}
    </div>
  );
}

function AuditDetailDialog({
  detail,
  onClose,
  onShowHistory,
}: {
  detail: AuditLogDetail | "loading" | { error: string };
  onClose: () => void;
  onShowHistory: (entityName: string, entityId: string) => void;
}) {
  useEffect(() => {
    const onKey = (e: KeyboardEvent) => e.key === "Escape" && onClose();
    window.addEventListener("keydown", onKey);
    return () => window.removeEventListener("keydown", onKey);
  }, [onClose]);

  const rows: [string, string, string?][] =
    detail !== "loading" && !("error" in detail)
      ? [
          [t("Thời gian"), formatDateTime(detail.createdAt)],
          [t("Người thực hiện"), detail.actorEmail ? `${detail.actorName} (${detail.actorEmail})` : t("Hệ thống / khách")],
          [t("Vai trò"), detail.actorRole ? ROLE_LABEL[detail.actorRole] ?? detail.actorRole : "—"],
          [t("Hành động"), actionLabel(detail.action)],
          [t("Loại đối tượng"), entityLabel(detail.entityName)],
          [t("Mã đối tượng"), shortId(detail.entityId), detail.entityId],
          [t("Chi tiết"), detail.detail ?? "—"],
          [t("Địa chỉ IP"), detail.ipAddress ?? "—"],
        ]
      : [];

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/40 p-4 backdrop-blur-sm" onMouseDown={onClose}>
      <div role="dialog" aria-modal="true" aria-label={t("Chi tiết nhật ký")} className="w-full max-w-lg rounded-2xl bg-white p-6 shadow-2xl" onMouseDown={(e) => e.stopPropagation()}>
        <div className="flex items-start justify-between gap-4">
          <h2 className="text-lg font-bold text-slate-900">{t("Chi tiết nhật ký")}</h2>
          <button type="button" onClick={onClose} aria-label={t("Đóng")} className="rounded-lg p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600">
            <X className="h-4 w-4" />
          </button>
        </div>
        {detail === "loading" && <div className="mt-4 h-40 animate-pulse rounded-xl bg-slate-100" />}
        {detail !== "loading" && "error" in detail && <div className="mt-4"><ErrorBanner message={detail.error} /></div>}
        {rows.length > 0 && (
          <dl className="mt-4 divide-y divide-slate-100 text-sm">
            {rows.map(([label, value, full]) => (
              <div key={label} className="grid grid-cols-[9rem_minmax(0,1fr)] gap-3 py-2">
                <dt className="text-slate-500">{label}</dt>
                <dd className="break-words font-medium text-slate-800" title={full}>{value}</dd>
              </div>
            ))}
          </dl>
        )}
        {detail !== "loading" && !("error" in detail) && detail.correlationId && (
          <p className="mt-3 truncate font-mono text-[11px] text-slate-400" title={detail.correlationId}>
            {t("Mã truy vết kỹ thuật")}: {detail.correlationId}
          </p>
        )}
        <p className="mt-1 text-xs text-slate-400">{t("Nhật ký chỉ được xem, không thể sửa hoặc xoá.")}</p>
        <div className="mt-5 flex justify-end gap-2">
          {detail !== "loading" && !("error" in detail) && detail.entityId && (
            <button type="button" onClick={() => onShowHistory(detail.entityName, detail.entityId)} className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-semibold text-slate-700 hover:bg-slate-50">
              {t("Xem mọi thao tác trên đối tượng này")}
            </button>
          )}
          <button type="button" onClick={onClose} className="rounded-lg bg-blue-600 px-4 py-2 text-sm font-semibold text-white hover:bg-blue-700">
            {t("Đóng")}
          </button>
        </div>
      </div>
    </div>
  );
}
