import { useCallback, useEffect, useMemo, useState } from "react";
import { CheckCircle2, Search, UserPlus } from "lucide-react";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { useAuth } from "../../../auth";
import { fetchResidents } from "../../data/datasources/residentApi";
import { CONTRACT_STATUS_LABEL, OCCUPANCY_STATUS_LABEL, RESIDENT_STATUS_LABEL, type ResidentItem, type ResidentStatus } from "../../domain/entities/resident";
import { field, ResidentDetailDialog, ResidentFormDialog, ResidentStatusBadge } from "../components/ResidentDialogs";

/** FE-05 residents of the signed-in owner (UC-21 … UC-24). */
export function ResidentManagementPage() {
  const { getAccessToken } = useAuth();
  const [residents, setResidents] = useState<ResidentItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>();
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState<ResidentStatus | "">("Active");
  const [openId, setOpenId] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [toast, setToast] = useState<string | null>(null);
  const page = usePagination(residents, 20);

  const load = useCallback(async () => {
    setLoading(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      setResidents(await fetchResidents(token, { search, status }));
    } catch (e) {
      setError((e as Error).message);
    } finally {
      setLoading(false);
    }
  }, [getAccessToken, search, status]);

  useEffect(() => {
    const timer = window.setTimeout(load, 300);
    return () => window.clearTimeout(timer);
  }, [load]);

  useEffect(() => {
    if (!toast) return;
    const timer = window.setTimeout(() => setToast(null), 3500);
    return () => window.clearTimeout(timer);
  }, [toast]);

  const stats = useMemo(() => ({
    living: residents.filter((r) => r.occupancyStatus === "Active").length,
    waiting: residents.filter((r) => r.occupancyStatus === "Assigned").length,
    linked: residents.filter((r) => r.userId).length,
  }), [residents]);

  function changed(message: string) {
    setOpenId(null);
    setToast(message);
    load();
  }

  return (
    <div className="space-y-6">
      <header className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 sm:text-3xl">Cư dân</h1>
          <p className="mt-1 text-sm text-slate-500">Hồ sơ cư dân của các nhà trọ, phòng đang ở và hợp đồng.</p>
        </div>
        <button type="button" onClick={() => setAdding(true)} className="inline-flex items-center justify-center gap-2 rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700">
          <UserPlus className="h-4 w-4" aria-hidden="true" /> Thêm cư dân
        </button>
      </header>

      <div className="grid grid-cols-3 gap-3">
        <Stat label="Đang ở" value={stats.living} />
        <Stat label="Chờ nhận phòng" value={stats.waiting} />
        <Stat label="Đã liên kết app" value={stats.linked} />
      </div>

      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:flex-row sm:items-center">
        <label className="relative flex-1">
          <span className="sr-only">Tìm cư dân</span>
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" aria-hidden="true" />
          <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Tên, số điện thoại hoặc số CCCD"
            className={`${field} mt-0 border-slate-300 pl-9 focus:border-blue-500 focus:ring-blue-100`} />
        </label>
        <select value={status} onChange={(e) => setStatus(e.target.value as ResidentStatus | "")} aria-label="Lọc theo trạng thái"
          className={`${field} mt-0 border-slate-300 focus:border-blue-500 focus:ring-blue-100 sm:w-52`}>
          <option value="">Mọi trạng thái</option>
          {(Object.keys(RESIDENT_STATUS_LABEL) as ResidentStatus[]).map((s) => <option key={s} value={s}>{RESIDENT_STATUS_LABEL[s]}</option>)}
        </select>
      </div>

      {error && (
        <div role="alert" className="flex items-center justify-between rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
          <button type="button" onClick={load} className="font-semibold hover:underline">Thử lại</button>
        </div>
      )}

      <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
        {loading && residents.length === 0 ? (
          <div className="space-y-2 p-4">{[1, 2, 3, 4].map((i) => <div key={i} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}</div>
        ) : residents.length === 0 ? (
          <div className="px-6 py-14 text-center text-sm text-slate-500">
            {search || status !== "Active" ? "Không có cư dân phù hợp với điều kiện tìm kiếm." : "Chưa có cư dân nào. Thêm cư dân vào phòng để lập hợp đồng và ghi chỉ số điện nước."}
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[760px] text-left text-sm">
              <thead className="bg-slate-50 text-xs font-semibold text-slate-500">
                <tr>
                  <th className="px-4 py-3">Cư dân</th>
                  <th className="px-4 py-3">Số CCCD</th>
                  <th className="px-4 py-3">Phòng hiện tại</th>
                  <th className="px-4 py-3">Hợp đồng</th>
                  <th className="px-4 py-3">Trạng thái</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {page.items.map((r) => (
                  <tr key={r.id} onClick={() => setOpenId(r.id)} className="cursor-pointer hover:bg-slate-50">
                    <td className="px-4 py-3">
                      <button type="button" onClick={() => setOpenId(r.id)} className="font-semibold text-slate-900 hover:text-blue-700">{r.fullName}</button>
                      <p className="text-xs text-slate-500">{r.phone ?? "Chưa có số điện thoại"}</p>
                    </td>
                    <td className="px-4 py-3 tabular-nums text-slate-600">{r.identityNo}</td>
                    <td className="px-4 py-3">
                      {r.currentRoomCode ? (
                        <>
                          <p className="font-medium text-slate-900">{r.currentRoomCode}</p>
                          <p className="text-xs text-slate-500">{r.currentMiniHouseName} · {OCCUPANCY_STATUS_LABEL[r.occupancyStatus ?? ""] ?? r.occupancyStatus}</p>
                        </>
                      ) : (
                        <span className="text-slate-400">Chưa có phòng</span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-slate-600">
                      {r.contractNo ? `${r.contractNo} · ${CONTRACT_STATUS_LABEL[r.contractStatus ?? ""] ?? r.contractStatus}` : <span className="text-slate-400">—</span>}
                    </td>
                    <td className="px-4 py-3"><ResidentStatusBadge status={r.status} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
      <Pagination state={page} unit="cư dân" />

      {adding && (
        <ResidentFormDialog
          onClose={() => setAdding(false)}
          onSaved={(r) => {
            setAdding(false);
            setToast(`Đã thêm cư dân ${r.fullName}.`);
            load();
          }}
        />
      )}
      {openId && <ResidentDetailDialog residentId={openId} onClose={() => setOpenId(null)} onChanged={changed} />}

      {toast && (
        <div role="status" className="fixed bottom-6 right-6 z-50 flex items-center gap-2.5 rounded-xl bg-slate-900 px-4 py-3 text-sm font-medium text-white shadow-xl">
          <CheckCircle2 className="h-4 w-4 text-emerald-400" aria-hidden="true" /> {toast}
        </div>
      )}
    </div>
  );
}

function Stat({ label, value }: { label: string; value: number }) {
  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-4">
      <p className="text-xs font-medium text-slate-500">{label}</p>
      <p className="mt-1.5 text-xl font-bold text-slate-900">{value} cư dân</p>
    </div>
  );
}
