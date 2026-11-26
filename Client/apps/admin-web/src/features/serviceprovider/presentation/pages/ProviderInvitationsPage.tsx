import { useEffect, useMemo, useState, type FormEvent } from "react";
import { useAuth } from "../../../auth";
import { createBusinessProfileApi } from "../../data/businessProfileApi";
import type { ProviderInvitation } from "../../domain/businessProfile";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

const card = "rounded-2xl border border-slate-200 bg-white p-5 sm:p-6";
const primary = "rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700 disabled:opacity-50";
const secondary = "rounded-lg border border-slate-300 bg-white px-3 py-1.5 text-xs font-semibold text-slate-700 hover:bg-slate-50 disabled:opacity-50";
const inputClass = "mt-1 block w-full rounded-lg border border-slate-300 px-3 py-2 text-sm focus:border-blue-500 focus:outline-none focus:ring-2 focus:ring-blue-100 disabled:bg-slate-100";
const STATUS: Record<ProviderInvitation["status"], [string, string]> = {
  Pending: ["Chưa dùng", "bg-emerald-50 text-emerald-700"],
  Accepted: ["Đã dùng", "bg-blue-50 text-blue-700"],
  Expired: ["Hết hạn", "bg-slate-100 text-slate-600"],
  Revoked: ["Đã hủy", "bg-slate-100 text-slate-600"],
};
const date = (value: string) => new Date(value).toLocaleString("vi-VN", { dateStyle: "short", timeStyle: "short" });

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
  const [note, setNote] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState("");
  const [created, setCreated] = useState<ProviderInvitation | null>(null);
  const [copied, setCopied] = useState<string | null>(null);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true);
    api.invitations(controller.signal).then(value => { if (!controller.signal.aborted) setItems(value); })
      .catch(e => { if (!controller.signal.aborted) setError(e instanceof Error ? e.message : "Không tải được danh sách mã mời."); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, reload]);

  async function create(event: FormEvent) {
    event.preventDefault();
    if (busy) return;
    setBusy(true); setError(""); setCreated(null);
    try {
      const invitation = await api.createInvitation(note.trim() || null);
      setCreated(invitation); setNote(""); setReload(value => value + 1);
    } catch (e) { setError(e instanceof Error ? e.message : "Không tạo được mã mời."); }
    finally { setBusy(false); }
  }

  async function copy(code: string) {
    try { await navigator.clipboard.writeText(code); setCopied(code); setTimeout(() => setCopied(null), 2000); }
    catch { setCopied(null); }
  }

  const page = usePagination(items, 10);
  const recent = items.filter(i => Date.now() - new Date(i.createdAt).getTime() < 30 * 24 * 3600 * 1000).length;

  return <div className="space-y-6">
    <header>
      <h1 className="text-2xl font-bold text-slate-900 sm:text-3xl">Mã mời trạm dịch vụ</h1>
      <p className="mt-1 text-sm text-slate-500">Trạm dịch vụ mới (giặt ủi, sửa chữa, tạp hoá…) cần một mã mời để tạo hồ sơ. Chỉ gửi mã cho cơ sở bạn biết rõ: bạn là người giới thiệu và chịu trách nhiệm cho trạm đó.</p>
    </header>
    <section className={card}>
      <h2 className="text-base font-semibold text-slate-900">Tạo mã mới</h2>
      <ul className="mt-2 list-disc space-y-1 pl-5 text-sm text-slate-600">
        <li>Mỗi mã chỉ dùng được một lần và hết hạn sau 14 ngày.</li>
        {!isAdmin && <li>Mỗi chủ trọ được tạo tối đa 5 mã trong 30 ngày (bạn đã tạo {recent} mã).</li>}
        {!isAdmin && <li>Nếu một trạm bạn giới thiệu bị đình chỉ, bạn sẽ tạm thời không tạo được mã mới trong 90 ngày.</li>}
      </ul>
      <form onSubmit={create} className="mt-4 flex flex-col gap-3 sm:flex-row sm:items-end">
        <label className="flex-1 text-sm font-medium text-slate-700" htmlFor="invitation-note">Ghi chú (không bắt buộc)
          <input id="invitation-note" maxLength={150} value={note} disabled={busy} onChange={event => setNote(event.target.value)}
            placeholder="Ví dụ: Tiệm giặt Hồng Phát, đầu hẻm 51" className={inputClass} />
        </label>
        <button type="submit" disabled={busy} className={primary}>{busy ? "Đang tạo…" : "Tạo mã mời"}</button>
      </form>
      {error && <p role="alert" className="mt-3 rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">{error}</p>}
      {created && <div role="status" className="mt-4 flex flex-wrap items-center justify-between gap-3 rounded-xl border border-emerald-200 bg-emerald-50 px-4 py-3">
        <div><p className="text-sm text-emerald-800">Mã mời mới, hết hạn {date(created.expiresAt)}:</p>
          <p className="mt-1 font-mono text-2xl font-bold tracking-[0.3em] text-emerald-900">{created.code}</p></div>
        <button type="button" onClick={() => void copy(created.code)} className={secondary}>{copied === created.code ? "Đã sao chép" : "Sao chép mã"}</button>
      </div>}
    </section>
    <section className={card}>
      <div className="flex items-center justify-between gap-3"><h2 className="text-base font-semibold text-slate-900">Mã đã tạo</h2>
        <button type="button" disabled={loading} onClick={() => setReload(value => value + 1)} className="text-sm font-semibold text-blue-700 hover:underline disabled:opacity-50">Làm mới</button></div>
      {loading ? <div className="mt-4 space-y-2">{[1, 2, 3].map(i => <div key={i} className="h-12 animate-pulse rounded-xl bg-slate-100" />)}</div>
        : items.length === 0 ? <p className="mt-4 text-sm text-slate-500">Bạn chưa tạo mã mời nào.</p>
        : <div className="mt-4 overflow-x-auto"><table className="w-full text-left text-sm">
          <thead className="text-xs uppercase text-slate-500"><tr><th className="py-2 pr-3">Mã</th><th className="py-2 pr-3">Ghi chú</th><th className="py-2 pr-3">Trạng thái</th><th className="py-2 pr-3">Hết hạn</th><th className="py-2">Trạm đã dùng</th></tr></thead>
          <tbody className="divide-y divide-slate-100">{page.items.map(item => <tr key={item.id}>
            <td className="py-3 pr-3"><span className="font-mono font-semibold tracking-widest text-slate-900">{item.code}</span>
              {item.status === "Pending" && <button type="button" onClick={() => void copy(item.code)} className={`${secondary} ml-2`}>{copied === item.code ? "Đã chép" : "Chép"}</button>}</td>
            <td className="py-3 pr-3 text-slate-600">{item.note ?? "—"}</td>
            <td className="py-3 pr-3"><span className={`inline-flex rounded-full px-2.5 py-0.5 text-xs font-semibold ${STATUS[item.status][1]}`}>{STATUS[item.status][0]}</span></td>
            <td className="py-3 pr-3 text-slate-600">{date(item.expiresAt)}</td>
            <td className="py-3 text-slate-900">{item.usedByBusinessName ? `${item.usedByBusinessName}${item.usedAt ? ` (${date(item.usedAt)})` : ""}` : "—"}</td>
          </tr>)}</tbody>
        </table><Pagination state={page} unit="mã mời" /></div>}
    </section>
  </div>;
}
