import { WorkspaceHeading, DetailList } from "../../../../shared/ui/WorkspaceUi";
import { useCallback, useEffect, useMemo, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { CheckCircle2, FilePlus2, Search } from "lucide-react";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { useAuth } from "../../../auth";
import { formatVnd } from "../../../minihouse";
import { fetchContracts } from "../../data/datasources/contractApi";
import { CONTRACT_STATUS_LABEL, daysLeft, EXPIRY_WINDOW_DAYS, type ContractStatus, type RentalContractItem } from "../../domain/entities/contract";
import { ContractDetail, ContractStatusBadge, CreateContractDialog, formatDate } from "../components/ContractDialogs";
import { useToastMessage } from "../../../../shared/ui/Toaster";
import { t } from "../../../../shared/i18n/language";

const STATUS_FILTERS: ContractStatus[] = ["DRAFT", "ACTIVE", "RENEWED", "TERMINATED", "EXPIRED"];
const API_STATUS: Record<ContractStatus, string> = { DRAFT: "Draft", ACTIVE: "Active", RENEWED: "Renewed", TERMINATED: "Terminated", EXPIRED: "Expired" };

/** FE-22 Rental contracts of the owner's Mini-Houses (UC-102 … UC-106). */
export function ContractManagementPage() {
  const { getAccessToken } = useAuth();
  const [contracts, setContracts] = useState<RentalContractItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string>();
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState<ContractStatus | "">("");
  const [view, setView] = useState<"contracts" | "deposits">("contracts");
  const [selectedId, setSelectedId] = useState<string | null>(null);
  // `?contract=<id>` (e.g. from the occupancy screen) opens that contract.
  const [searchParams, setSearchParams] = useSearchParams();
  const linkedId = searchParams.get("contract");
  const [openId, setOpenId] = useState<string | null>(linkedId);
  const closeDetail = () => {
    setOpenId(null);
    if (linkedId) setSearchParams({}, { replace: true });
  };
  const [creating, setCreating] = useState(false);
  const [toast, setToast] = useState<string | null>(null);
  const rows = useMemo(() => view === "deposits" ? contracts.filter((contract) => contract.depositAmount > 0) : contracts, [contracts, view]);
  const page = usePagination(rows, 20);
  const selected = page.items.find((contract) => contract.id === selectedId) ?? page.items[0];

  function selectContract(id: string) {
    setSelectedId(id);
    if (window.matchMedia("(max-width:850px)").matches) {
      requestAnimationFrame(() => document.getElementById("contract-preview-heading")?.focus());
    }
  }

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

  useToastMessage(toast, () => setToast(null));

  const stats = useMemo(() => {
    const active = contracts.filter((c) => c.status === "ACTIVE" && daysLeft(c) >= 0);
    return {
      active: active.length,
      expiring: active.filter((c) => daysLeft(c) <= EXPIRY_WINDOW_DAYS).length,
      drafts: contracts.filter((c) => c.status === "DRAFT").length,
      deposits: active.reduce((sum, c) => sum + c.depositAmount, 0),
      holderLeft: contracts.filter((c) => c.holderLeft).length,
    };
  }, [contracts]);

  function changed(contract: RentalContractItem, message: string) {
    setSelectedId(contract.id);
    closeDetail();
    setToast(message);
    load();
  }

  return (
    <div className="record-desk">
      <WorkspaceHeading title={t("Hợp đồng thuê")} description={t("Quản lý hợp đồng thuê, tiền cọc và thời hạn của từng phòng.")}
        actions={<button type="button" onClick={() => setCreating(true)} className="record-action record-primary">
          <FilePlus2 size={16} aria-hidden="true" /> {t("Lập hợp đồng")}
        </button>} />

      <div className="record-filter" aria-label={t("Nội dung hợp đồng")}>
        <button type="button" className="record-tab" aria-pressed={view === "contracts"} onClick={() => setView("contracts")}>{t("Danh sách hợp đồng")}</button>
        <button type="button" className="record-tab" aria-pressed={view === "deposits"} onClick={() => setView("deposits")}>{t("Tiền cọc")}</button>
      </div>
      <div className="record-filter">
        <label className="record-search">
          <span className="sr-only">{t("Tìm hợp đồng")}</span><Search size={16} aria-hidden="true" />
          <input value={search} onChange={(e) => setSearch(e.target.value)} placeholder={t("Số hợp đồng, phòng hoặc cư dân")} />
        </label>
        <select value={status} onChange={(e) => setStatus(e.target.value as ContractStatus | "")} aria-label={t("Lọc theo trạng thái")}>
          <option value="">{t("Mọi trạng thái")}</option>
          {STATUS_FILTERS.map((s) => <option key={s} value={s}>{CONTRACT_STATUS_LABEL[s]}</option>)}
        </select>
      </div>

      {error && (
        <div role="alert" className="flex items-center justify-between rounded-xl border border-rose-200 bg-rose-50 px-4 py-3 text-sm text-rose-700">
          {error}
          <button type="button" onClick={load} className="font-semibold hover:underline">{t("Thử lại")}</button>
        </div>
      )}

      <div className="record-split">
        <section className="record-card" aria-busy={loading}>
          <header className="record-card-heading"><h2>{view === "deposits" ? t("Tiền cọc theo hợp đồng") : t("Hợp đồng thuê")}</h2>
            <span>{rows.length} {t("mục")}</span></header>
          {loading && contracts.length === 0 ? <p className="record-empty">{t("Đang tải hợp đồng…")}</p> : rows.length === 0 ? (
            <p className="record-empty">{view === "deposits" ? t("Không có hợp đồng có tiền cọc trong danh sách này.")
              : search || status ? t("Không có hợp đồng phù hợp với điều kiện tìm kiếm.") : t("Chưa có hợp đồng. Lập hợp đồng đầu tiên cho một phòng.")}</p>
          ) : (
            <table className="record-table">
              <thead><tr><th>{t("Hợp đồng / phòng")}</th><th className="record-desktop">{t("Hết hạn")}</th>
                <th>{view === "deposits" ? t("Tiền cọc") : t("Tiền thuê")}</th><th className="record-desktop">{t("Trạng thái")}</th></tr></thead>
              <tbody>{page.items.map((c) => (
                <tr key={c.id} data-selected={selected?.id === c.id} onClick={() => selectContract(c.id)}>
                  <td><button type="button" aria-pressed={selected?.id === c.id}>{c.contractNo}</button>
                    <small>{c.roomCode} · {c.residentName}</small></td>
                  <td className="record-desktop">{formatDate(c.endDate)}</td>
                  <td>{formatVnd(view === "deposits" ? c.depositAmount : c.monthlyRent)}</td>
                  <td className="record-desktop"><ContractStatusBadge contract={c} /></td>
                </tr>
              ))}</tbody>
            </table>
          )}
          <Pagination state={page} unit={t("hợp đồng")} className="record-pages" />
        </section>
        {selected && (
          <aside className="record-card record-panel">
            <h2 id="contract-preview-heading" tabIndex={-1}>{selected.contractNo}</h2>
            <p className="record-muted mt-1">{t("Hợp đồng thuê phòng")} {selected.roomCode} · {selected.miniHouseName}</p>
            <DetailList rows={[
              [t("Người đứng tên"), selected.residentName], [t("Số điện thoại"), selected.residentPhone ?? "—"],
              [t("Tiền cọc"), formatVnd(selected.depositAmount)], [t("Tiền thuê mỗi tháng"), formatVnd(selected.monthlyRent)],
              [t("Thời hạn"), formatDate(selected.startDate) + " – " + formatDate(selected.endDate)],
              [t("Trạng thái"), <ContractStatusBadge contract={selected} />],
            ]} />
            <footer><button type="button" className="record-action record-primary" onClick={() => setOpenId(selected.id)}>{t("Xem hợp đồng")}</button></footer>
          </aside>
        )}
      </div>
      {!loading && !error && <div className="record-summary">
        <span>{t("Đang hiệu lực")} <b>{stats.active}</b></span><span>{t("Hết hạn trong")} {EXPIRY_WINDOW_DAYS} {t("ngày")} <b>{stats.expiring}</b></span>
        {stats.holderLeft > 0 && <span>{t("Người đứng tên đã rời đi")} <b>{stats.holderLeft}</b></span>}
        <span>{t("Nháp chờ nhận cọc")} <b>{stats.drafts}</b></span><span>{t("Tiền cọc đang giữ")} <b>{formatVnd(stats.deposits)}</b></span>
      </div>}

      {creating && (
        <CreateContractDialog
          onClose={() => setCreating(false)}
          onCreated={(c) => {
            setCreating(false);
            setToast(t("Đã lập hợp đồng nháp {0}.", c.contractNo));
            load();
            setSelectedId(c.id);
            setOpenId(c.id);
          }}
        />
      )}
      {openId && <ContractDetail contractId={openId} onClose={closeDetail} onChanged={changed} />}

    </div>
  );
}
