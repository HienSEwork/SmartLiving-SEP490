import { useEffect, useMemo, useRef, useState } from "react";
import { CheckCircle2, Search, UserPlus } from "lucide-react";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { useAuth } from "../../../auth";
import { listOccupancies } from "../../../occupancy/data/datasources/occupancyApi";
import { fetchResidents, residentApi } from "../../data/datasources/residentApi";
import { CONTRACT_STATUS_LABEL, OCCUPANCY_STATUS_LABEL, RESIDENT_STATUS_LABEL, type ResidentDetail, type ResidentItem, type ResidentStatus } from "../../domain/entities/resident";
import { formatDate, IssuedAccountDialog, ResidentDetailDialog, ResidentFormDialog, ResidentStatusBadge } from "../components/ResidentDialogs";
import { t } from "../../../../shared/i18n/language";

const stayLabel = (row: ResidentItem) => row.occupancyStatus
  ? (OCCUPANCY_STATUS_LABEL[row.occupancyStatus] ?? row.occupancyStatus)
  : t("Chưa có phòng");

export function ResidentManagementPage() {
  const { getAccessToken, authFetch } = useAuth();
  const [residents, setResidents] = useState<ResidentItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState<ResidentStatus | "">("Active");
  const [selectedId, setSelectedId] = useState("");
  const [moveIns, setMoveIns] = useState<Map<string, string> | null>(null);
  const [stayError, setStayError] = useState(false);
  const [openId, setOpenId] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [issued, setIssued] = useState<ResidentItem | null>(null);
  const [toast, setToast] = useState("");
  const [revision, setRevision] = useState(0);
  const page = usePagination(residents, 20);
  const selected = page.items.find(row => row.id === selectedId) ?? page.items[0];
  const panel = useRef<HTMLElement>(null);

  useEffect(() => {
    let current = true;
    const timer = window.setTimeout(async () => {
      setLoading(true);
      setError("");
      try {
        const token = await getAccessToken();
        if (!token) throw new Error(t("Phiên đăng nhập đã hết hạn."));
        const rows = await fetchResidents(token, { search, status });
        if (current) setResidents(rows);
      } catch (e) {
        if (current) { setResidents([]); setError((e as Error).message); }
      } finally {
        if (current) setLoading(false);
      }
    }, 250);
    return () => { current = false; window.clearTimeout(timer); };
  }, [getAccessToken, search, status, revision]);

  useEffect(() => {
    let current = true;
    setStayError(false);
    listOccupancies(authFetch).then(rows => {
      const dates = new Map<string, string>();
      for (const stay of rows) {
        if (stay.status !== "ACTIVE" || stay.checkOutDate || !stay.checkInDate) continue;
        const key = stay.residentId + "/" + stay.roomId;
        if ((dates.get(key) ?? "") < stay.checkInDate) dates.set(key, stay.checkInDate);
      }
      if (current) setMoveIns(dates);
    }).catch(() => { if (current) setStayError(true); });
    return () => { current = false; };
  }, [authFetch, revision]);

  useEffect(() => {
    if (!toast) return;
    const timer = window.setTimeout(() => setToast(""), 3500);
    return () => window.clearTimeout(timer);
  }, [toast]);

  const stats = useMemo(() => ({
    living: residents.filter(r => r.occupancyStatus === "Active").length,
    waiting: residents.filter(r => r.occupancyStatus === "Assigned").length,
    linked: residents.filter(r => r.userId).length,
  }), [residents]);
  function changed(message: string, saved?: ResidentItem) {
    setOpenId(null); setToast(message); setRevision(value => value + 1);
    if (saved?.issuedAccount) setIssued(saved);
  }
  function added(resident: ResidentItem) {
    setAdding(false); setSelectedId(resident.id);
    changed(resident.accountLinkStatus === "Pending"
      ? t("Đã thêm cư dân {0}. Email đã có tài khoản, cư dân cần đăng nhập và đồng ý liên kết.", resident.fullName)
      : t("Đã thêm cư dân {0}.", resident.fullName), resident);
  }
  function choose(id: string) {
    setSelectedId(id);
    if (window.matchMedia("(max-width:850px)").matches) {
      requestAnimationFrame(() => panel.current?.focus());
    }
  }

  return <div className="record-desk">
    <header className="record-title"><div><h1>{t("Cư dân")}</h1><p>{t("Quản lý hồ sơ, phòng ở và thông tin liên hệ của cư dân.")}</p></div>
      <button type="button" className="record-action record-primary" onClick={() => setAdding(true)}><UserPlus size={16}/>{t("Thêm cư dân")}</button>
    </header>
    <div className="record-filter">
      <select aria-label={t("Lọc theo trạng thái")} value={status} onChange={e => {setStatus(e.target.value as ResidentStatus | "");page.setPage(1);}}>
        <option value="">{t("Tất cả trạng thái")}</option>{(Object.keys(RESIDENT_STATUS_LABEL) as ResidentStatus[]).map(s => <option key={s} value={s}>{RESIDENT_STATUS_LABEL[s]}</option>)}
      </select>
      <label className="record-search"><Search size={16} aria-hidden="true"/><input aria-label={t("Tìm cư dân")} placeholder={t("Tên, số điện thoại hoặc số CCCD")} value={search} onChange={e => {setSearch(e.target.value);page.setPage(1);}}/></label>
    </div>
    {error && <div role="alert" className="rounded-lg bg-rose-50 p-3 text-sm text-rose-800">{error} <button className="underline" onClick={() => setRevision(v => v+1)}>{t("Thử lại")}</button></div>}
    <div className="record-split">
      <section className="record-card" aria-label={t("Danh sách cư dân")} aria-busy={loading}><div className="record-card-heading"><h2>{t("Danh sách cư dân")}</h2><span>{residents.length} {t("cư dân")}</span></div>
        {residents.length > 0 ? <table className="record-table"><thead><tr><th>{t("Cư dân / phòng")}</th><th className="record-desktop">{t("Ngày vào ở")}</th><th className="record-desktop">{t("Điện thoại")}</th><th>{t("Trạng thái lưu trú")}</th></tr></thead>
          <tbody>{page.items.map(row => <tr key={row.id} data-selected={row.id === selected?.id} onClick={() => choose(row.id)}>
            <td><button type="button" aria-pressed={row.id === selected?.id} onClick={e => {e.stopPropagation();choose(row.id);}}>{row.fullName}</button>
              <small>{[row.currentRoomCode, row.currentMiniHouseName].filter(Boolean).join(" · ") || t("Chưa có phòng")}</small></td>
            <td className="record-desktop">{stayError ? t("Chưa tải được") : moveIns ? formatDate(moveIns.get(row.id + "/" + row.currentRoomId) ?? null) : t("Đang tải…")}</td><td className="record-desktop">{row.phone || "—"}</td>
            <td><span className="record-tag" data-state={row.occupancyStatus}>{stayLabel(row)}</span></td>
          </tr>)}</tbody></table> : <p className="record-empty">{loading ? t("Đang tải cư dân…") : error ? t("Không tải được danh sách cư dân.") : t("Chưa có cư dân phù hợp với bộ lọc.")}</p>}
        <div className="record-pages"><Pagination state={page} unit={t("cư dân")}/></div>
      </section>
      <aside ref={panel} tabIndex={-1} className="record-card record-panel" aria-label={t("Hồ sơ đã chọn")}><h2>{t("Hồ sơ cư dân")}</h2>
        {selected ? <ResidentPreview key={selected.id + "-" + revision} resident={selected} onOpen={() => setOpenId(selected.id)}/> : <p className="record-muted">{t("Chọn một cư dân để xem hồ sơ.")}</p>}
      </aside>
    </div>
    {residents.length > 0 && <div className="record-summary"><span>{t("Đang ở")} <b>{stats.living}</b></span><span>{t("Chờ nhận phòng")} <b>{stats.waiting}</b></span><span>{t("Đã có tài khoản")} <b>{stats.linked}</b></span></div>}
    {adding && <ResidentFormDialog onClose={() => setAdding(false)} onSaved={added}/>}
    {openId && <ResidentDetailDialog residentId={openId} onClose={() => setOpenId(null)} onChanged={changed}/>}
    {issued?.issuedAccount && <IssuedAccountDialog name={issued.fullName} account={issued.issuedAccount} onClose={() => setIssued(null)}/>}
    {toast && <div role="status" className="fixed bottom-5 right-4 z-50 flex items-center gap-2 rounded-lg bg-slate-900 px-4 py-3 text-sm text-white"><CheckCircle2 size={16}/>{toast}</div>}
  </div>;
}

function ResidentPreview({ resident, onOpen }: { resident: ResidentItem; onOpen: () => void }) {
  const { getAccessToken } = useAuth();
  const [detail, setDetail] = useState<ResidentDetail | null>(null);
  const [error, setError] = useState(false);
  useEffect(() => {
    let current = true;
    getAccessToken().then(token => {
      if (!token) throw new Error(t("Phiên đăng nhập đã hết hạn."));
      return residentApi.get(token, resident.id);
    }).then(data => { if (current) setDetail(data); }).catch(() => { if (current) setError(true); });
    return () => { current = false; };
  }, [getAccessToken, resident.id]);
  const row = detail?.resident ?? resident;
  const stay = detail?.stays.find(item => !item.checkOutDate && item.roomCode === row.currentRoomCode && item.miniHouseName === row.currentMiniHouseName && item.status.toLowerCase() === "active");
  const initials = row.fullName.trim().split(/\s+/).slice(-2).map(word => word[0]).join("").toLocaleUpperCase("vi");
  return <>
    <div className="record-identity"><span className="record-avatar" aria-hidden="true">{initials}</span><div><strong>{row.fullName}</strong><p>{row.currentRoomCode ?? t("Chưa có phòng")}{row.currentMiniHouseName && " · " + row.currentMiniHouseName}</p></div></div>
    <dl><div><dt>{t("Điện thoại")}</dt><dd>{row.phone || t("Chưa cập nhật")}</dd></div>
      <div><dt>Email</dt><dd>{row.email || row.accountEmail || t("Chưa cập nhật")}</dd></div>
      <div><dt>{t("Ngày vào ở")}</dt><dd>{stay ? formatDate(stay.checkInDate) : error ? t("Không tải được lịch sử") : detail ? t("Chưa ghi nhận") : t("Đang tải…")}</dd></div>
      <div><dt>{t("Hợp đồng")}</dt><dd>{row.contractNo || t("Chưa có hợp đồng")}{row.contractStatus && <small>{CONTRACT_STATUS_LABEL[row.contractStatus] || row.contractStatus}</small>}</dd></div>
      <div><dt>{t("Trạng thái hồ sơ")}</dt><dd><ResidentStatusBadge status={row.status}/></dd></div></dl>
    <footer><button type="button" className="record-action" onClick={onOpen}>{t("Mở hồ sơ chi tiết")}</button></footer>
  </>;
}
