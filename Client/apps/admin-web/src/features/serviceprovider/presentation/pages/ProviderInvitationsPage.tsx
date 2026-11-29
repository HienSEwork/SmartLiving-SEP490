import { DetailList, WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { useEffect, useMemo, useState, type FormEvent } from "react";
import { useAuth } from "../../../auth";
import { createBusinessProfileApi } from "../../data/businessProfileApi";
import type { ProviderInvitation } from "../../domain/businessProfile";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { formatDateTime } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

const card = "rounded-2xl border border-slate-200 bg-white p-5 sm:p-6";
const primary = "rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50";
const secondary = "rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50";
const inputClass = "mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:bg-slate-100";
const STATUS: Record<ProviderInvitation["status"], [string, string]> = {
  Pending: [t("Chưa dùng"), "bg-emerald-50 text-emerald-700"],
  Accepted: [t("Đã dùng"), "bg-blue-50 text-blue-700"],
  Expired: [t("Hết hạn"), "bg-slate-100 text-slate-600"],
  Revoked: [t("Đã hủy"), "bg-slate-100 text-slate-600"],
};
const date = (value: string) => formatDateTime(value);

/**
 * FE-17: an owner with a verified Mini-House (or an administrator) issues one-time codes that local businesses need to
 * create their service station profile, so every station is vouched for by someone accountable.
 */
export function ProviderInvitationsPage() {
  const { user, authFetch } = useAuth();
  const api = useMemo(() => createBusinessProfileApi(authFetch), [authFetch]);
  const isAdmin = user?.role === "ADMIN";
  const [items, setItems] = useState<ProviderInvitation[]>([]);
  const [loading, setLoading] = useState(true);
  const [reload, setReload] = useState(0);
  const [creating, setCreating] = useState(false);
  const [selectedId, setSelectedId] = useState<string>();
  const [note, setNote] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [created, setCreated] = useState<ProviderInvitation | null>(null);
  const [copied, setCopied] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    api.invitations(controller.signal).then(value => { if (!controller.signal.aborted) setItems(value); })
      .catch(e => { if (!controller.signal.aborted) setError(e instanceof Error ? e.message : t("Không tải được danh sách mã mời.")); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, reload]);

  async function create(event: FormEvent) {
    event.preventDefault();
    if (busy) return;
    setBusy(true); setError(""); setCreated(null);
    try {
      const invitation = await api.createInvitation(note.trim() || null);
      setCreated(invitation); setSelectedId(invitation.id); setCreating(false); setNote(""); setReload(value => value + 1);
    } catch (e) { setError(e instanceof Error ? e.message : t("Không tạo được mã mời.")); }
    finally { setBusy(false); }
  }

  async function copy(code: string) {
    try { await navigator.clipboard.writeText(code); setCopied(code); setTimeout(() => setCopied(null), 2000); }
    catch { setCopied(null); }
  }

  const page = usePagination(items, 10);
  const selected = page.items.find(item => item.id === selectedId) ?? page.items[0];
  const recent = items.filter(i => Date.now() - new Date(i.createdAt).getTime() < 30 * 24 * 3600 * 1000).length;

  return <div className="space-y-6">
    <WorkspaceHeading title={t("Mã mời trạm dịch vụ")} description={t("Tạo và theo dõi mã mời cho các cơ sở cung cấp dịch vụ quanh nhà trọ.")} actions={
      <button type="button" className={primary} aria-expanded={creating} aria-controls="invitation-create" onClick={() => setCreating(value => !value)}>{creating ? t("Đóng biểu mẫu") : t("Tạo mã mời")}</button>
    } />
    {error && <p role="alert" className="rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">{error}</p>}
    {creating && <section className={card} id="invitation-create">
      <h2 className="text-base font-semibold text-slate-900">{t("Tạo mã mới")}</h2>
      <ul className="mt-2 list-disc space-y-1 pl-5 text-sm text-slate-600">
        <li>{t("Chỉ gửi mã cho cơ sở bạn biết rõ. Mỗi mã chỉ dùng một lần và hết hạn sau 14 ngày.")}</li>
        {!isAdmin && <li>{t("Mỗi chủ trọ được tạo tối đa 5 mã trong 30 ngày (bạn đã tạo")} {recent} {t("mã).")}</li>}
        {!isAdmin && <li>{t("Nếu một trạm bạn giới thiệu bị đình chỉ, bạn sẽ tạm thời không tạo được mã mới trong 90 ngày.")}</li>}
      </ul>
      <form onSubmit={create} className="mt-4 flex flex-col gap-3 sm:flex-row sm:items-end">
        <label className="flex-1 text-sm font-medium text-slate-700" htmlFor="invitation-note">{t("Ghi chú (không bắt buộc)")}
          <input id="invitation-note" maxLength={150} value={note} disabled={busy} onChange={event => setNote(event.target.value)}
            autoFocus placeholder={t("Ví dụ: Tiệm giặt Hồng Phát, đầu hẻm 51")} className={inputClass} />
        </label>
        <button type="submit" disabled={busy} className={primary}>{busy ? t("Đang tạo…") : t("Tạo mã")}</button>
      </form>
    </section>}
      {created && <div role="status" className="mt-4 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3">
        <div><p className="text-sm text-emerald-800">{t("Mã mời mới, hết hạn")} {date(created.expiresAt)}:</p>
          <p className="mt-1 font-mono text-2xl font-bold tracking-[0.3em] text-emerald-900">{created.code}</p></div>
        <button type="button" onClick={() => void copy(created.code)} className={secondary}>{copied === created.code ? t("Đã sao chép") : t("Sao chép mã")}</button>
      </div>}
    <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1.75fr)_minmax(0,1fr)]">
    <section className={`${card} min-w-0`}>
      <div className="flex items-center justify-between gap-3"><h2 className="text-base font-semibold text-slate-900">{t("Mã đã cấp")}</h2>
        <button type="button" disabled={loading} onClick={() => setReload(value => value + 1)} className="text-sm font-semibold text-blue-700 hover:underline disabled:opacity-50">{t("Làm mới")}</button></div>
      {loading ? <div className="mt-4 space-y-2">{[1, 2, 3].map(i => <div key={i} className="h-12 animate-pulse rounded-xl bg-slate-100" />)}</div>
        : items.length === 0 ? <p className="mt-4 text-sm text-slate-500">{t("Bạn chưa tạo mã mời nào.")}</p>
        : <><div className="mt-4 divide-y divide-slate-200 border-y border-slate-200">
          {page.items.map(item => <button type="button" key={item.id} aria-controls="invitation-detail" onClick={() => {
            setSelectedId(item.id);
            if (window.matchMedia("(max-width: 1279px)").matches) document.getElementById("invitation-detail")?.focus();
          }} aria-pressed={item.id === selected?.id}
            className={`grid w-full gap-1.5 px-3 py-3 text-left sm:grid-cols-[1fr_1fr_auto] sm:items-center ${selected?.id === item.id ? "bg-blue-50" : "hover:bg-slate-50"}`}>
            <span><strong className="block font-mono text-sm tracking-wider">{item.code}</strong><span className="text-xs text-slate-500">{item.note || item.usedByBusinessName || t("Không có ghi chú")}</span></span>
            <span className="text-xs text-slate-600">{t("Hết hạn")} {date(item.expiresAt)}</span>
            <span className={`w-fit rounded-full px-2.5 py-1 text-xs font-semibold ${STATUS[item.status][1]}`}>{STATUS[item.status][0]}</span>
          </button>)}
        </div><Pagination state={page} unit={t("mã mời")} /></>}
    </section>
    {selected && <section id="invitation-detail" tabIndex={-1} className={`${card} min-w-0`} aria-label={t("Chi tiết mã mời")}>
      <p className="text-xs font-semibold uppercase tracking-wider text-blue-700">{t("Mã mời trạm dịch vụ")}</p>
      <h2 className="mt-2 break-all font-mono text-2xl font-bold tracking-wider">{selected.code}</h2>
      <DetailList rows={[[t("Tình trạng"), STATUS[selected.status][0]], [t("Ghi chú"), selected.note || t("Chưa ghi chú")], [t("Ngày cấp"), date(selected.createdAt)], [t("Hiệu lực đến"), date(selected.expiresAt)], [t("Trạm đã dùng"), selected.usedByBusinessName || t("Chưa có")], ...(selected.usedAt ? [[t("Ngày sử dụng"), date(selected.usedAt)] as const] : [])]} />
      {selected.status === "Pending" && <button type="button" onClick={() => void copy(selected.code)} className={primary}>{copied === selected.code ? t("Đã sao chép") : t("Sao chép mã")}</button>}
    </section>}
    </div>
  </div>;
}
