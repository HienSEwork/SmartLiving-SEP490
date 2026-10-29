import { useCallback, useEffect, useMemo, useState } from "react";
import { CheckCircle2, FilePlus2, Search } from "lucide-react";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { useAuth } from "../../../auth";
import { formatVnd } from "../../../minihouse";
import { fetchContracts } from "../../data/datasources/contractApi";
import { CONTRACT_STATUS_LABEL, daysLeft, EXPIRY_WINDOW_DAYS, type ContractStatus, type RentalContractItem } from "../../domain/entities/contract";
import { ContractDetail, ContractStatusBadge, CreateContractDialog, field, formatDate } from "../components/ContractDialogs";

const STATUS_FILTERS: ContractStatus[] = ["DRAFT", "ACTIVE", "RENEWED", "TERMINATED"];
const API_STATUS: Record<ContractStatus, string> = { DRAFT: "Draft", ACTIVE: "Active", RENEWED: "Renewed", TERMINATED: "Terminated", EXPIRED: "Expired" };

/** FE-22 Rental contracts of the owner's Mini-Houses (UC-102 … UC-106). */
export function ContractManagementPage() {
  const { getAccessToken } = useAuth();
  const [contracts, setContracts] = useState<RentalContractItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>();
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState<ContractStatus | "">("");
  const [openId, setOpenId] = useState<string | null>(null);
  const [creating, setCreating] = useState(false);
  const [toast, setToast] = useState<string | null>(null);
  const page = usePagination(contracts, 20);

  const load = useCallback(async () => {
    setLoading(true);
    setError(undefined);
    try {
      const token = await getAccessToken();
      if (!token) return;
      setContracts(await fetchContracts(token, { search, status: status ? API_STATUS[status] : undefined }));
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

  const stats = useMemo(() => {
    const active = contracts.filter((c) => c.status === "ACTIVE" && daysLeft(c) >= 0);
    return {
      active: active.length,
      expiring: active.filter((c) => daysLeft(c) <= EXPIRY_WINDOW_DAYS).length,
      drafts: contracts.filter((c) => c.status === "DRAFT").length,
      deposits: active.reduce((sum, c) => sum + c.depositAmount, 0),
    };
  }, [contracts]);

  function changed(_: RentalContractItem, message: string) {
    setOpenId(null);
    setToast(message);
    load();
  }

  return (
    <div className="space-y-6">
      <header className="flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <h1 className="text-2xl font-bold text-slate-900 sm:text-3xl">Hợp đồng thuê</h1>
          <p className="mt-1 text-sm text-slate-500">Lập hợp đồng, nhận cọc, gia hạn và chấm dứt hợp đồng của các phòng.</p>
        </div>
        <button type="button" onClick={() => setCreating(true)} className="inline-flex items-center justify-center gap-2 rounded-lg bg-blue-600 px-4 py-2.5 text-sm font-semibold text-white hover:bg-blue-700">
          <FilePlus2 className="h-4 w-4" aria-hidden="true" /> Lập hợp đồng
        </button>
      </header>

      <div className="grid grid-cols-2 gap-3 lg:grid-cols-4">
        <Stat label="Đang hiệu lực" value={`${stats.active} hợp đồng`} />
        <Stat label={`Hết hạn trong ${EXPIRY_WINDOW_DAYS} ngày`} value={`${stats.expiring} hợp đồng`} tone={stats.expiring ? "amber" : undefined} />
        <Stat label="Nháp chờ nhận cọc" value={`${stats.drafts} hợp đồng`} />
        <Stat label="Tiền cọc đang giữ" value={formatVnd(stats.deposits)} />
      </div>

      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 sm:flex-row sm:items-center">
        <label className="relative flex-1">
          <span className="sr-only">Tìm hợp đồng</span>
          <Search className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400" aria-hidden="true" />
          <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Số hợp đồng, mã phòng hoặc tên cư dân" className={`${field} mt-0 pl-9`} />
        </label>
        <select value={status} onChange={(e) => setStatus(e.target.value as ContractStatus | "")} aria-label="Lọc theo trạng thái" className={`${field} mt-0 sm:w-52`}>
          <option value="">Mọi trạng thái</option>
          {STATUS_FILTERS.map((s) => <option key={s} value={s}>{CONTRACT_STATUS_LABEL[s]}</option>)}
        </select>
      </div>

      {error && (
        <div role="alert" className="flex items-center justify-between rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
          <button type="button" onClick={load} className="font-semibold hover:underline">Thử lại</button>
        </div>
      )}

      <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
        {loading && contracts.length === 0 ? (
          <div className="space-y-2 p-4">{[1, 2, 3, 4].map((i) => <div key={i} className="h-12 animate-pulse rounded-lg bg-slate-100" />)}</div>
        ) : contracts.length === 0 ? (
          <div className="px-6 py-14 text-center text-sm text-slate-500">
            {search || status ? "Không có hợp đồng phù hợp với điều kiện tìm kiếm." : "Chưa có hợp đồng nào. Lập hợp đồng đầu tiên cho một phòng."}
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full min-w-[820px] text-left text-sm">
              <thead className="bg-slate-50 text-xs font-semibold text-slate-500">
                <tr>
                  <th className="px-4 py-3">Số hợp đồng</th>
                  <th className="px-4 py-3">Phòng</th>
                  <th className="px-4 py-3">Người đứng tên</th>
                  <th className="px-4 py-3">Thời hạn</th>
                  <th className="px-4 py-3 text-right">Tiền thuê</th>
                  <th className="px-4 py-3">Trạng thái</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-100">
                {page.items.map((c) => (
                  <tr key={c.id} onClick={() => setOpenId(c.id)} className="cursor-pointer hover:bg-slate-50">
                    <td className="px-4 py-3">
                      <button type="button" onClick={() => setOpenId(c.id)} className="font-semibold text-blue-700 hover:underline">{c.contractNo}</button>
                    </td>
                    <td className="px-4 py-3">
                      <p className="font-medium text-slate-900">{c.roomCode}</p>
                      <p className="text-xs text-slate-500">{c.miniHouseName}</p>
                    </td>
                    <td className="px-4 py-3">
                      <p className="text-slate-900">{c.residentName}</p>
                      {c.residentPhone && <p className="text-xs text-slate-500">{c.residentPhone}</p>}
                    </td>
                    <td className="whitespace-nowrap px-4 py-3 text-slate-600">{formatDate(c.startDate)} – {formatDate(c.endDate)}</td>
                    <td className="whitespace-nowrap px-4 py-3 text-right font-medium text-slate-900">{formatVnd(c.monthlyRent)}</td>
                    <td className="px-4 py-3"><ContractStatusBadge contract={c} /></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
      <Pagination state={page} unit="hợp đồng" />

      {creating && (
        <CreateContractDialog
          onClose={() => setCreating(false)}
          onCreated={(c) => {
            setCreating(false);
            setToast(`Đã lập hợp đồng nháp ${c.contractNo}.`);
            load();
            setOpenId(c.id);
          }}
        />
      )}
      {openId && <ContractDetail contractId={openId} onClose={() => setOpenId(null)} onChanged={changed} />}

      {toast && (
        <div role="status" className="fixed bottom-6 right-6 z-50 flex items-center gap-2.5 rounded-xl bg-slate-900 px-4 py-3 text-sm font-medium text-white shadow-xl">
          <CheckCircle2 className="h-4 w-4 text-emerald-400" aria-hidden="true" /> {toast}
        </div>
      )}
    </div>
  );
}

function Stat({ label, value, tone }: { label: string; value: string; tone?: "amber" }) {
  return (
    <div className="rounded-2xl border border-slate-200 bg-white p-4">
      <p className="text-xs font-medium text-slate-500">{label}</p>
      <p className={`mt-1.5 text-xl font-bold ${tone === "amber" ? "text-amber-700" : "text-slate-900"}`}>{value}</p>
    </div>
  );
}
