import { createPortal } from "react-dom";
import { useEffect, useState, type ReactNode } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { ArrowUpRight, Building2, CalendarDays, ChevronDown, CircleCheck, ClipboardList, Clock, DoorOpen, Droplets, Gauge, HardHat, House, KeyRound, PlugZap, Receipt, Users, Wallet, Wind, Wrench, type LucideIcon } from "lucide-react";
import { STATUS_LABEL } from "../features/maintenance";
import { formatAmount } from "../features/minihouse";
import { METHOD_LABELS } from "../features/payment";
import { periodLabel, useDashboardData, type MonthRevenue, type Source } from "./dashboardData";
import { t } from "../shared/i18n/language";

const formatVnd = (amount: number) => formatAmount(amount) + t(" đ");
const categoryIcons: Record<string, LucideIcon> = { Plumbing: Droplets, Electrical: PlugZap, AirConditioner: Wind };

const SERIES = { collected: "#328d88", outstanding: "#87b6e8" } as const;
const TABS = [
  { id: "rooms", label: t("Phòng và lưu trú"), icon: DoorOpen },
  { id: "maintenance", label: t("Bảo trì"), icon: Wrench },
  { id: "utilities", label: t("Điện nước"), icon: Gauge },
] as const;
const MOVE_LABELS = { ASSIGNED: t("Đã phân phòng"), ACTIVE: t("Đang ở"), COMPLETED: t("Đã trả phòng"), TRANSFERRED: t("Đã chuyển phòng") };
const BILL_LABELS = { PAID: t("Đã thu"), UNPAID: t("Chờ thu"), OVERDUE: t("Quá hạn"), DRAFT: t("Nháp") };

type Metric = { label: string; value: string; detail: string; icon: LucideIcon; tone: string; to: string; source: Source };
function MetricCard({ metric: m, art, loading, failed }: { metric: Metric; art?: string; loading: boolean; failed: Source[] }) {
  const Icon = m.icon;
  const unavailable = failed.includes(m.source);
  return <Link to={m.to} className={`ow-metric ${art ? "ow-feature" : ""} tone-${m.tone}`}>
    {art ? <img className="ow-art" src={`/loi-ve/dashboard-art/${art}.svg`} alt="" /> : <span className="ow-icon"><Icon size={18}/></span>}
    <span className="ow-label">{art && <Icon size={18} aria-hidden="true"/>}{m.label}</span>
    <strong className="ow-value" aria-busy={loading}>{loading || unavailable ? "—" : m.value}</strong>
    <small>{loading ? t("Đang tải…") : unavailable ? t("Không tải được dữ liệu") : m.detail}</small>
  </Link>;
}
function Box({ title, href, action, children }: { title: string; href?: string; action?: string; children: ReactNode }) {
  return <section className="ow-box"><header><h2>{title}</h2>{href && <Link to={href}>{action ?? t("Xem tất cả")} <ArrowUpRight size={15}/></Link>}</header>{children}</section>;
}
function Tag({ children, tone }: { children: ReactNode; tone: string }) {
  return <span className={`ow-tag tone-${tone}`}>{children}</span>;
}
type LedgerRow = { id: string; cells: ReactNode[] };
function Ledger({ titles, rows, kind }: { titles: string[]; rows: LedgerRow[]; kind: "rooms" | "maintenance" | "utilities" }) {
  return <>
    <div className="ow-ledger"><table><thead><tr>{titles.map(title => <th scope="col" key={title}>{title}</th>)}</tr></thead>
      <tbody>{rows.map(row => <tr key={row.id}>{row.cells.map((cell, i) => <td key={titles[i]}>{cell}</td>)}</tr>)}</tbody>
    </table></div>
    <div className="ow-mobile-ledger">{rows.map(({ id, cells }) =>
      <details key={id}><summary>
        <span><strong>{cells[0]} · {cells[1]}</strong><small>{kind === "utilities" ? cells[4] : <>{cells[2]} · {cells[3]}</>}</small></span>
        <span className="ow-ledger-value">{kind === "utilities" ? cells[3] : cells[4]}<ChevronDown size={13} aria-hidden="true"/></span>
      </summary><dl>{titles.map((title, i) => <div key={title}><dt>{title}</dt><dd>{cells[i]}</dd></div>)}</dl></details>)}
    </div>
  </>;
}
function Row({ title, note, value, leading }: { title: string; note?: string; value?: ReactNode; leading?: ReactNode }) {
  return <li className="ow-row">{leading}<div className="ow-row-copy"><strong>{title}</strong>{note && <small>{note}</small>}</div>{value}</li>;
}
function RowIcon({ icon: Icon }: { icon: LucideIcon }) {
  return <span className="ow-row-icon"><Icon size={17} aria-hidden="true"/></span>;
}
function initials(name: string) {
  const words = name.trim().split(/\s+/);
  return (words[0][0] + (words.length > 1 ? words[words.length - 1][0] : "")).toLocaleUpperCase("vi");
}
const decimal = new Intl.NumberFormat("vi-VN", { maximumFractionDigits: 1 });
const monthOf = (date?: string | null) => date?.slice(0,7) ?? "";
const numericPart = (roomCode: string) => roomCode.split(" · ")[0];

export function DashboardPage() {
  const [query, setQuery] = useSearchParams();
  const [houseSlot, setHouseSlot] = useState<HTMLElement | null>(null);
  useEffect(() => setHouseSlot(document.getElementById("owner-house-slot")), []);
  const house = query.get("house") || "";
  const chosenPeriod = query.get("period") || "";
  const { loading, failed, sources, summary, houses, periods } = useDashboardData(house, chosenPeriod);
  const tab = TABS.find(row2 => row2.id === query.get("tab"))?.id ?? "rooms";
  function setFilter(key: string, value: string) {
    setQuery(current => {
      const next = new URLSearchParams(current);
      if (value) next.set(key,value); else next.delete(key);
      return next;
    });
  }
  const roomNames = new Map(houses.map(h => [h.id,h.name]));
  const rooms = sources.rooms;
  const occupied = rooms.filter(r => r.status === "Occupied").length;
  const vacant = rooms.filter(r => r.status === "Vacant");
  const occupiedRate = rooms.length ? occupied * 100 / rooms.length : 0;
  const houseRows = sources.houses.map(h => {
    const owned = rooms.filter(r => r.miniHouseId === h.id)
      .sort((a, b) => Number(b.status === "Occupied") - Number(a.status === "Occupied") || a.roomCode.localeCompare(b.roomCode, "vi", { numeric: true }));
    return { id:h.id, name:h.name, rooms:owned, total:owned.length, occupied:owned.filter(r => r.status === "Occupied").length };
  }).sort((a,b)=>b.total-a.total);
  const moves = sources.occupancies.filter(r => r.status !== "ASSIGNED" && monthOf(r.checkInDate) === summary.period)
    .sort((a,b)=>b.checkInDate.localeCompare(a.checkInDate));
  const open = summary.openRequests;
  const inProgress = open.filter(request => request.status === "InProgress");
  const complete = sources.requests.filter(r=>(r.status === "Closed" || r.status === "Completed") && monthOf(r.completedAt) === summary.period)
    .sort((a,b)=>(b.completedAt ?? "").localeCompare(a.completedAt ?? ""));
  const assigned = new Map<string, { name: string; count: number; firstRequest: string }>();
  for (const req of open) {
    if (!req.technicianId || req.status === "Pending") continue;
    const item = assigned.get(req.technicianId) ?? { name: req.technicianName?.trim() || t("Kỹ thuật viên"), count: 0, firstRequest: req.roomCode + " · " + req.title };
    item.count++; assigned.set(req.technicianId,item);
  }
  const bills = sources.invoices.filter(r=>r.status !== "DRAFT" && r.periodMonth === summary.period);
  const due = summary.unpaid.filter(r=>r.periodMonth === summary.period);
  const nextBills = [...due].sort((a,b)=>a.dueDate.localeCompare(b.dueDate));
  const nextDue = nextBills[0]?.dueDate.slice(0, 10);
  const dueTogether = nextBills.filter(b => b.dueDate.slice(0, 10) === nextDue);
  const outstanding = due.reduce((n,i)=>n+i.totalAmount,0);
  const rate = summary.billedThisPeriod ? summary.collectedThisPeriod*100/summary.billedThisPeriod : 0;
  const metrics: Record<typeof tab, Metric[]> = {
    rooms: [
      { label:t("Phòng đang thuê"), value:`${occupied} / ${rooms.length}`, detail:house ? roomNames.get(house) ?? t("Nhà đang chọn") : t("Trong {0} nhà trọ", houseRows.length), icon:House,tone:"sky",to:"/rooms",source:"rooms" },
      { label:t("Phòng còn trống"), value:String(vacant.length), detail:t("Có thể nhận cư dân mới"),icon:DoorOpen,tone:"amber",to:"/rooms",source:"rooms" },
      { label:t("Tỷ lệ lấp đầy"),value:decimal.format(occupiedRate)+"%",detail:occupied + t(" trong tổng số ") + rooms.length + t(" phòng"),icon:KeyRound,tone:"mint",to:"/minihouses",source:"rooms" }
    ],
    maintenance: [
      {label:t("Chờ phân công"),value:summary.unassignedRequests + t(" yêu cầu"),detail:t("Cư dân đang chờ xử lý"),icon:Wrench,tone:"amber",to:"/maintenance",source:"maintenance"},
      {label:t("Đang sửa"),value:String(inProgress.length),detail:t("Đã giao kỹ thuật viên"),icon:HardHat,tone:"lilac",to:"/maintenance",source:"maintenance"},
      {label:t("Đã hoàn tất"),value:String(complete.length),detail:periodLabel(summary.period,true),icon:CircleCheck,tone:"mint",to:"/maintenance/history",source:"maintenance"}
    ],
    utilities: [
      {label:t("Điện nước đã thu"),value:formatVnd(summary.collectedThisPeriod),detail:t("{0} hóa đơn đã thanh toán", bills.filter(i=>i.status==="PAID").length),icon:Wallet,tone:"mint",to:"/payments",source:"invoices"},
      {label:t("Điện nước cần thu"),value:formatVnd(outstanding),detail:t("{0} hóa đơn trong kỳ", due.length),icon:Clock,tone:"amber",to:"/billing",source:"invoices"},
      {label:t("Tổng lập hóa đơn"),value:formatVnd(summary.billedThisPeriod),detail:periodLabel(summary.period,true),icon:Receipt,tone:"sky",to:"/billing",source:"invoices"}
    ]
  };
  function state(source:Source, empty:boolean, emptyText:string, content:ReactNode) {
    return <SourceState loading={loading} failed={failed} source={source} empty={empty} emptyText={emptyText}>{content}</SourceState>;
  }
  const hasHouseFilter = houses.length > 0 || loading;
  const houseSelect = <label className="ow-select"><Building2 size={16}/><select aria-label={t("Lọc theo nhà trọ")} value={house} onChange={e=>setFilter("house",e.target.value)}><option value="">{t("Tất cả nhà trọ")}</option>{houses.map(h=><option key={h.id} value={h.id}>{h.name}</option>)}</select></label>;
  return <div className="sl-dashboard ow-dashboard">
    <header className="ow-title"><h1>{t("Tổng quan vận hành")}</h1><div className="ow-filters">
      {(!houseSlot || !hasHouseFilter) && houseSelect}
      {houseSlot && hasHouseFilter && <>{createPortal(houseSelect,houseSlot)}<span className="ow-mobile-house">{houseSelect}</span></>}
      <label><CalendarDays size={16}/><select aria-label={t("Kỳ theo dõi")} value={summary.period} onChange={e=>setFilter("period",e.target.value)}>{periods.map(p=><option value={p} key={p}>{periodLabel(p,true)}</option>)}</select></label>
    </div></header>
    <nav className="ow-tabs" aria-label={t("Nội dung tổng quan")}>{TABS.map(({id,label,icon:Icon})=><button type="button" key={id} aria-pressed={tab===id} onClick={()=>setFilter("tab",id)}><Icon size={17}/>{label}</button>)}</nav>
    <section className="ow-metrics" aria-label={t("Chỉ số chính")}>{metrics[tab].map((m,i)=><MetricCard key={m.label} metric={m} art={i===0 ? tab : undefined} loading={loading} failed={failed}/>)}</section>
    {tab === "rooms" && <>
      <div className="ow-columns"><Box title={t("Tình trạng theo nhà")} href="/minihouses" action={t("Quản lý nhà")}>
        {state("houses",!houseRows.length,t("Bạn chưa khai báo nhà trọ nào."),state("rooms",!rooms.length,t("Chưa có phòng được khai báo."),<div className="ow-house-chart"><p>{houseRows.some(row => row.total > 16) ? t("Số phòng đang thuê trên tổng số phòng của từng nhà.") : t("Mỗi ô tương ứng một phòng.")}</p><ul className="ow-occupancy">{houseRows.slice(0,5).map(h=><li key={h.id}>
          <strong>{h.name}</strong><div className="ow-cells" aria-label={t("{0} trên {1} phòng đang thuê", h.occupied, h.total)}>
          {h.total<=16 ? h.rooms.map(r=><span key={r.id} title={r.roomCode} aria-hidden="true" className={"ow-cell "+r.status}>{r.status==="Occupied"?"✓":""}</span>) : <div className="ow-track"><i style={{width:`${100*h.occupied/h.total}%`}}/></div>}</div>
          <span>{h.occupied} / {h.total}</span></li>)}</ul><div className="ow-chart-key"><span>{t("Đang thuê")}</span><span>{t("Còn trống")}</span>{rooms.some(r=>r.status==="Maintenance"||r.status==="Inactive")&&<span>{t("Tạm ngưng / bảo trì")}</span>}</div></div>))}
      </Box><Box title={t("Phòng còn trống")} href="/rooms" action={t("Xem phòng")}>
        {state("rooms",!vacant.length,t("Chưa có phòng trống."),<ul>{vacant.slice(0,5).map(r=><Row key={r.id} leading={<RowIcon icon={DoorOpen}/>} title={r.roomCode} value={<span className="ow-row-meta">{roomNames.get(r.miniHouseId)}</span>}/>)}</ul>)}
      </Box></div>
      <Box title={t("Nhận phòng trong tháng")} href="/occupancy" action={t("Xem lưu trú")}>
        {state("occupancies",!moves.length,t("Chưa ghi nhận lượt nhận phòng trong kỳ."),<Ledger kind="rooms" titles={[t("Phòng"),t("Cư dân"),t("Nhà trọ"),t("Ngày nhận"),t("Trạng thái")]} rows={moves.slice(0,6).map(m=>({id:m.id,cells:[m.roomCode,m.residentName,m.miniHouseName,formatDate(m.checkInDate),<Tag tone={m.status==="ACTIVE"?"mint":"sky"}>{MOVE_LABELS[m.status]}</Tag>]}))}/>)}
      </Box>
      <Box title={t("Hợp đồng sắp hết hạn")} href="/contracts" action={t("Xem hợp đồng")}>
        {state("contracts",!summary.expiringContracts.length,t("Không có hợp đồng nào sắp hết hạn trong 60 ngày tới."),<ul>{summary.expiringContracts.slice(0,5).map(c=><Row key={c.id} title={c.residentName} note={`${c.contractNo} · ${c.roomCode} · ${formatDate(c.endDate)}`} value={<Tag tone="amber">{t("Còn")} {c.daysLeft} {t("ngày")}</Tag>}/>)}</ul>)}
      </Box>
    </>}
    {tab === "maintenance" && <>
      <div className="ow-columns"><Box title={t("Yêu cầu đang mở")} href="/maintenance" action={t("Xem bảo trì")}>
        {state("maintenance",!open.length,t("Không có yêu cầu sửa chữa đang mở."),<ul>{open.slice(0,4).map(r=><Row key={r.id} leading={<RowIcon icon={categoryIcons[r.category] ?? Wrench}/>} title={r.title} note={`${r.roomCode} · ${r.miniHouseName} · ${r.priority === "Urgent" ? t("Khẩn cấp") : r.priority === "High" ? t("Ưu tiên cao") : r.requestNo}`} value={<Tag tone={r.status==="Pending"?"amber":"lilac"}>{STATUS_LABEL[r.status]}</Tag>}/>)}</ul>)}
      </Box><Box title={t("Kỹ thuật viên phụ trách")} href="/technicians" action={t("Xem đội ngũ")}>
        {state("maintenance",!assigned.size,t("Chưa có kỹ thuật viên được phân công."),<div className="ow-technicians"><p>{t("Phân công cho các yêu cầu đang xử lý")}</p><ul>{[...assigned.entries()].sort(([,a],[,b])=>b.count-a.count).slice(0,4).map(([id,row3], i)=>
          <Row key={id} leading={<span className={"ow-initials " + (i % 2 ? "tone-mint" : "tone-lilac")}>{initials(row3.name)}</span>} title={row3.name} note={row3.firstRequest}
            value={<span className="ow-job-count">{row3.count} {t("yêu cầu")}</span>}/>)}</ul></div>)}
      </Box></div>
      <Box title={t("Bảo trì vừa hoàn tất")} href="/maintenance/history" action={t("Xem lịch sử")}>
        {state("maintenance",!complete.length,t("Chưa có yêu cầu hoàn tất trong kỳ."),<Ledger kind="maintenance" titles={[t("Phòng"),t("Hạng mục"),t("Kỹ thuật viên"),t("Ngày hoàn tất"),t("Trạng thái")]} rows={complete.slice(0,6).map(r=>({id:r.id,cells:[r.roomCode,r.title,r.technicianName || "—",formatDate(r.completedAt!),<Tag tone="mint">{STATUS_LABEL[r.status]}</Tag>]}))}/>)}
      </Box>
    </>}
    {tab === "utilities" && <>
      <div className="ow-columns"><Box title={t("Tiến độ thu điện nước")}>
        {state("invoices",!bills.length,t("Chưa có hóa đơn cho kỳ đang chọn."),<div className="ow-collection"><p><strong>{decimal.format(rate)}%</strong> {t("giá trị hóa đơn đã thu")}</p><div className="ow-track track-1" role="meter" aria-label={t("Tỷ lệ đã thu")} aria-valuenow={Math.round(rate)} aria-valuemin={0} aria-valuemax={100}><i style={{width:`${Math.max(0,Math.min(100,rate))}%`}}/></div><div className="ow-scale" aria-hidden="true"><span>0%</span><span>100%</span></div><div className="ow-legend"><span>{t("Đã thu")} <b>{formatVnd(summary.collectedThisPeriod)}</b></span><span>{t("Cần thu")} <b>{formatVnd(outstanding)}</b></span></div></div>)}
      </Box><Box title={nextBills[0]?.status === "OVERDUE" ? t("Hóa đơn quá hạn") : t("Đến hạn tiếp theo")} href="/billing" action={t("Xem hóa đơn")}>
        {state("invoices",!nextBills.length,t("Không có hóa đơn cần thu trong kỳ."),<div className="ow-upcoming">
          {nextDue && <p className="ow-due-date"><CalendarDays size={17}/>{new Intl.DateTimeFormat("vi-VN", { day:"numeric", month:"long", year:"numeric" }).format(new Date(nextDue + "T12:00:00"))}</p>}
          <ul>{dueTogether.slice(0,3).map(b=><Row key={b.id} title={numericPart(b.roomCode)} note={b.residentName || "—"} value={<strong>{formatVnd(b.totalAmount)}</strong>}/>)}</ul>
        </div>)}
      </Box></div>
      <Box title={t("Hóa đơn điện nước")} href="/billing" action={t("Xem hóa đơn")}>{state("invoices",!bills.length,t("Chưa có hóa đơn trong kỳ."),<Ledger kind="utilities" titles={[t("Phòng"),t("Cư dân"),t("Mã hóa đơn"),t("Số tiền"),t("Trạng thái")]} rows={bills.slice(0,8).map(b=>({id:b.id,cells:[numericPart(b.roomCode),b.residentName || "—",b.invoiceNo,formatVnd(b.totalAmount),<Tag tone={b.status==="PAID"?"mint":b.status==="OVERDUE"?"rose":"amber"}>{BILL_LABELS[b.status]}</Tag>]}))}/>)}</Box>
      <div className="ow-columns"><Box title={t("Doanh thu 6 kỳ gần nhất")} href="/billing">{state("invoices",!summary.revenue.some(m=>m.collected||m.outstanding),t("Chưa có hóa đơn trong 6 kỳ gần nhất."),<RevenueChart data={summary.revenue}/>)}</Box>
      <Box title={t("Chờ xác nhận thanh toán")} href="/payments" action={t("Xác nhận")}>{state("payments",!summary.pendingPayments.length,t("Không có giao dịch chờ xác nhận."),<ul>{summary.pendingPayments.slice(0,5).map(p=><li key={p.id}><Link to={`/payments?due=${p.monthlyDueId}`} className="ow-row"><div><strong>{p.residentName}</strong><small>{p.roomCode} · {p.referenceCode ?? METHOD_LABELS[p.method]}</small></div>{formatVnd(p.amount)}</Link></li>)}</ul>)}</Box></div>
      <Box title={t("Công nợ tất cả các kỳ")} href="/billing">{state("invoices",!summary.unpaid.length,t("Tất cả hóa đơn đã được thanh toán."),<ul>{summary.unpaid.slice(0,5).map(b=><Row key={b.id} title={b.invoiceNo} note={`${b.roomCode} · ${formatDate(b.dueDate)}`} value={<Tag tone={b.status==="OVERDUE"?"rose":"amber"}>{formatVnd(b.totalAmount)}</Tag>}/>)}</ul>)}</Box>
    </>}
    <nav className="ow-quick" aria-label={t("Tác vụ chủ trọ")}><Link to="/residents"><Users size={16}/>{t("Thêm cư dân")}</Link><Link to="/utility"><Gauge size={16}/>{t("Ghi chỉ số")}</Link><Link to="/billing"><Receipt size={16}/>{t("Lập hóa đơn")}</Link></nav>
  </div>;
}


const SOURCE_LABEL: Record<Source, string> = {
  houses: t("nhà trọ"), rooms: t("phòng"), occupancies: t("lưu trú"),
  invoices: t("hoá đơn"),
  contracts: t("hợp đồng"),
  payments: t("thanh toán"),
  maintenance: t("bảo trì"),
};

/** Loading / error / empty states of one panel, so a failing API never blanks the whole dashboard. */
function SourceState({ loading, failed, source, empty, emptyText, emptyAction, children }: {
  loading: boolean;
  failed: Source[];
  source: Source;
  empty: boolean;
  emptyText: string;
  emptyAction?: ReactNode;
  children: ReactNode;
}) {
  if (loading) {
    return (
      <div className="space-y-3 p-1" aria-busy="true">
        {[0, 1, 2].map((i) => <div key={i} className="h-9 animate-pulse rounded-lg bg-slate-100" />)}
      </div>
    );
  }
  if (failed.includes(source)) {
    return (
      <p className="m-4 rounded-lg border border-rose-200 bg-rose-50 px-3 py-2 text-sm text-rose-700" role="alert">
        {t("Không tải được dữ liệu")} {SOURCE_LABEL[source]}{t(". Vui lòng thử lại sau.")}
      </p>
    );
  }
  if (empty) {
    return (
      <div className="sl-panel-empty">
        <ClipboardList size={20} aria-hidden="true" />
        <p className="text-sm text-slate-500">{emptyText}</p>
        {emptyAction}
      </div>
    );
  }
  return <>{children}</>;
}

function RevenueChart({ data }: { data: MonthRevenue[] }) {
  const [hover, setHover] = useState<number | null>(null);
  const [asTable, setAsTable] = useState(false);
  const max = niceMax(Math.max(...data.map((m) => m.collected + m.outstanding), 1));
  const ticks = [0, 0.25, 0.5, 0.75, 1].map((f) => f * max);
  // The y-axis shows full amounts, so its gutter grows with the longest label.
  const gutter = Math.max(...ticks.map((row4) => formatAmount(row4).length)) * 7 + 12;

  return (
    <div>
      <div className="mb-4 flex flex-wrap items-center justify-between gap-3">
        <ul className="flex items-center gap-4 text-xs text-slate-600">
          <LegendItem color={SERIES.collected} label={t("Đã thu")} />
          <LegendItem color={SERIES.outstanding} label={t("Chưa thu")} />
        </ul>
        <button type="button" onClick={() => setAsTable((v) => !v)} className="text-xs font-semibold text-slate-500 hover:text-blue-700">
          {asTable ? t("Xem biểu đồ") : t("Xem dạng bảng")}
        </button>
      </div>

      {asTable ? (
        <div className="overflow-x-auto"><table className="w-full min-w-[28rem] text-sm">
          <thead>
            <tr className="border-b border-slate-200 text-left text-xs text-slate-500">
              <th className="py-2 font-semibold">{t("Kỳ")}</th>
              <th className="py-2 text-right font-semibold">{t("Đã thu")}</th>
              <th className="py-2 text-right font-semibold">{t("Chưa thu")}</th>
              <th className="py-2 text-right font-semibold">{t("Tổng")}</th>
            </tr>
          </thead>
          <tbody className="divide-y divide-slate-100 tabular-nums">
            {data.map((m) => (
              <tr key={m.period}>
                <td className="py-2 text-slate-700">{periodLabel(m.period, true)}</td>
                <td className="py-2 text-right text-slate-900">{formatVnd(m.collected)}</td>
                <td className="py-2 text-right text-slate-900">{formatVnd(m.outstanding)}</td>
                <td className="py-2 text-right font-semibold text-slate-900">{formatVnd(m.collected + m.outstanding)}</td>
              </tr>
            ))}
          </tbody>
        </table></div>
      ) : (
        <div className="relative h-64" style={{ paddingLeft: gutter }}>
          {/* Recessive grid and y-axis labels */}
          {ticks.map((row5) => (
            <div key={row5} className="absolute right-0 border-t border-slate-100" style={{ left: gutter, bottom: `${32 + (row5 / max) * 224}px` }}>
              <span className="absolute -translate-y-1/2 pr-2 text-right text-[11px] tabular-nums text-slate-600" style={{ left: -gutter, width: gutter }}>{formatAmount(row5)}</span>
            </div>
          ))}
          <div className="absolute inset-y-0 right-0 flex items-stretch gap-3 sm:gap-6" style={{ left: gutter }}>
            {data.map((m, i) => {
              const total = m.collected + m.outstanding;
              return (
                <div
                  key={m.period}
                  className="relative flex flex-1 flex-col justify-end"
                  onMouseEnter={() => setHover(i)}
                  onMouseLeave={() => setHover(null)}
                  onFocus={() => setHover(i)}
                  onBlur={() => setHover(null)}
                  tabIndex={0}
                  aria-label={t("{0}: đã thu {1}, chưa thu {2}", periodLabel(m.period, true), formatVnd(m.collected), formatVnd(m.outstanding))}
                >
                  <div className="mx-auto flex h-[224px] w-full max-w-[44px] flex-col justify-end gap-[2px]">
                    {m.outstanding > 0 && (
                      <div className="rounded-t-[4px] transition-opacity" style={{ height: `${(m.outstanding / max) * 100}%`, background: SERIES.outstanding, opacity: hover === null || hover === i ? 1 : 0.45 }} />
                    )}
                    {m.collected > 0 && (
                      <div className={`transition-opacity ${m.outstanding > 0 ? "" : "rounded-t-[4px]"}`} style={{ height: `${(m.collected / max) * 100}%`, background: SERIES.collected, opacity: hover === null || hover === i ? 1 : 0.45 }} />
                    )}
                  </div>
                  <span className="flex h-8 items-center justify-center text-[11px] font-medium text-slate-500">{periodLabel(m.period)}</span>

                  {hover === i && (
                    <div className="pointer-events-none absolute left-1/2 z-10 w-48 -translate-x-1/2 rounded-lg border border-slate-200 bg-white p-3 text-xs shadow-lg" style={{ bottom: `${32 + (total / max) * 224 + 8}px` }}>
                      <p className="font-bold text-slate-900">{periodLabel(m.period, true)}</p>
                      <TooltipRow color={SERIES.collected} label={t("Đã thu")} value={formatVnd(m.collected)} />
                      <TooltipRow color={SERIES.outstanding} label={t("Chưa thu")} value={formatVnd(m.outstanding)} />
                      <p className="mt-1.5 flex justify-between border-t border-slate-100 pt-1.5 font-semibold text-slate-900">
                        <span>{t("Tổng")}</span><span className="tabular-nums">{formatVnd(total)}</span>
                      </p>
                    </div>
                  )}
                </div>
              );
            })}
          </div>
        </div>
      )}
    </div>
  );
}

function LegendItem({ color, label }: { color: string; label: string }) {
  return (
    <li className="flex items-center gap-1.5">
      <span className="h-2.5 w-2.5 rounded-sm" style={{ background: color }} aria-hidden="true" />
      {label}
    </li>
  );
}

function TooltipRow({ color, label, value }: { color: string; label: string; value: string }) {
  return (
    <p className="mt-1 flex items-center justify-between gap-3 text-slate-600">
      <span className="flex items-center gap-1.5">
        <span className="h-2 w-2 rounded-sm" style={{ background: color }} aria-hidden="true" />
        {label}
      </span>
      <span className="tabular-nums text-slate-900">{value}</span>
    </p>
  );
}

function niceMax(value: number) {
  const exp = 10 ** Math.floor(Math.log10(value));
  const step = [1, 2, 2.5, 5, 10].find((s) => s * exp >= value) ?? 10;
  return step * exp;
}

function formatDate(value: string) {
  const date = new Date(value);
  return Number.isNaN(date.getTime()) ? value : date.toLocaleDateString("vi-VN", { day: "2-digit", month: "2-digit", year: "numeric" });
}
