import { useEffect, useMemo, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../../../auth";
import { CHARGE_STATUS_LABELS, utilityBillApi, type RoomCharge } from "../../../billing";
import { createUtilityApi } from "../../data/datasources/utilityApi";
import { UTILITY_TEXT, validateElectricity, type MeterReadingItem, type ReadingHouse, type ReadingRoom, type TransferStay, type UtilityKind } from "../../domain/entities/utility";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { formatMoney, formatPeriod } from "../../../../shared/lib/format";

const todayPeriod = () => new Date().toLocaleDateString("sv-SE").slice(0, 7);
const kindLabels = { Periodic: "Chốt định kỳ", Starting: "Nhận phòng", Closing: "Bàn giao phòng cũ" };
const control = "w-full rounded-xl border border-slate-300 bg-white p-2.5 text-sm";
const button = "rounded-xl bg-brand-600 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-700 disabled:opacity-50";
export function UtilityMeterPage() {
  const { authFetch } = useAuth();
  const api = useMemo(() => createUtilityApi(authFetch), [authFetch]);
  const [readings, setReadings] = useState<MeterReadingItem[]>([]);
  const [rooms, setRooms] = useState<ReadingRoom[]>([]);
  const [houses, setHouses] = useState<ReadingHouse[]>([]);
  const [stays, setStays] = useState<TransferStay[]>([]);
  const [charges, setCharges] = useState<RoomCharge[]>([]);
  const [type, setType] = useState<UtilityKind>("Electricity");
  const text = UTILITY_TEXT[type];
  const [period, setPeriod] = useState(todayPeriod);
  const [house, setHouse] = useState("");
  const [roomFilter, setRoomFilter] = useState("");
  const [history, setHistory] = useState(false);
  const [busy, setBusy] = useState(false);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [mode, setMode] = useState<"record" | "transfer" | null>(null);
  const [editing, setEditing] = useState<MeterReadingItem | null>(null);
  const [roomId, setRoomId] = useState("");
  const [previous, setPrevious] = useState("");
  const [current, setCurrent] = useState("");
  const [starting, setStarting] = useState("");
  const [stayId, setStayId] = useState("");
  const [note, setNote] = useState("");
  const [photo, setPhoto] = useState("");
  const generation = useRef(0);
  async function reload() {
    const ticket = ++generation.current;
    setLoading(true); setError("");
    try {
      const [rows, managed, buildings, occupancies, preview] = await Promise.all([
        api.readings(), api.rooms(), api.houses(), api.transfers(), utilityBillApi.charges(authFetch, period),
      ]);
      if (ticket !== generation.current) return;
      setReadings(rows); setRooms(managed); setHouses(buildings); setStays(occupancies); setCharges(preview);
    } catch (e) { if (ticket === generation.current) setError(e instanceof Error ? e.message : "Không tải được dữ liệu."); }
    finally { if (ticket === generation.current) setLoading(false); }
  }
  useEffect(() => { void reload(); return () => { generation.current++; }; }, [api, period]);
  const visibleRooms = rooms.filter(r => !house || r.miniHouseId === house);
  const visible = readings.filter(r => r.utilityType === type && (history || r.periodMonth === period)
    && (!roomFilter || r.roomId === roomFilter) && visibleRooms.some(room => room.id === r.roomId));
  const page = usePagination(visible, 15);
  const roomName = (id: string) => {
    const room = rooms.find(r => r.id === id);
    return room ? `${houses.find(h => h.id === room.miniHouseId)?.name ?? ""} · ${room.roomCode}` : "Phòng không còn hoạt động";
  };
  const transferStays = stays.filter(s => s.transferredFromId && s.status !== "Assigned"
    && s.checkInDate.slice(0, 7) === period && visibleRooms.some(r => r.id === s.roomId));
  function baseline(id: string) {
    return readings.filter(r => r.roomId === id && r.utilityType === type
      && (r.periodMonth < period || (r.periodMonth === period && r.readingKind === "Starting")))
      .sort((a, b) => b.periodMonth.localeCompare(a.periodMonth) || b.recordedAt.localeCompare(a.recordedAt))[0]?.currentIndex;
  }
  function selectRoom(id: string) { setRoomId(id); setPrevious(baseline(id)?.toString() ?? ""); }
  function open(kind: "record" | "transfer", row?: MeterReadingItem) {
    setError(""); setNotice(""); setMode(kind); setEditing(row ?? null); setStayId(""); setStarting(""); setNote(row?.note ?? ""); setPhoto(row?.photoUrl ?? "");
    setRoomId(row?.roomId ?? ""); setPrevious(row?.previousIndex.toString() ?? ""); setCurrent(row?.currentIndex.toString() ?? "");
  }
  async function save(event: React.FormEvent) {
    event.preventDefault(); setError(""); setBusy(true);
    try {
      if (mode === "transfer") {
        if (!stayId || !previous.trim() || !current.trim() || !starting.trim()) throw new Error("Chọn lượt chuyển phòng và nhập đủ các chỉ số.");
        const source = stays.find(s => s.id === stays.find(t => t.id === stayId)?.transferredFromId);
        const problem = validateElectricity({ roomId: source?.roomId ?? "", periodMonth: period, previousIndex: Number(previous), currentIndex: Number(current) });
        if (problem) throw new Error(problem);
        await api.transfer({ destinationOccupancyId: stayId, sourcePreviousIndex: Number(previous), sourceClosingIndex: Number(current), destinationStartingIndex: Number(starting), note }, type);
      } else {
        if (!previous.trim() || !current.trim()) throw new Error("Nhập đủ chỉ số đầu và cuối.");
        const input = { roomId, periodMonth: editing?.periodMonth ?? period, previousIndex: Number(previous), currentIndex: Number(current), note, photoUrl: photo };
        const problem = validateElectricity(input);
        if (problem) throw new Error(problem);
        if (editing) await api.update(editing.id, input, type); else await api.record(input, type);
      }
      setMode(null); setNotice(mode === "transfer" ? `Đã lưu chỉ số ${text.name} bàn giao.` : editing ? `Đã cập nhật chỉ số ${text.name}.` : `Đã ghi chỉ số ${text.name}.`); await reload();
    } catch (e) { setError(e instanceof Error ? e.message : "Không lưu được chỉ số."); }
    finally { setBusy(false); }
  }
  return <div className="space-y-5">
    <header className="flex flex-wrap items-center justify-between gap-3"><div><h1 className="page-title">Chỉ số điện nước</h1><p className="text-sm text-slate-500">Ghi chỉ số, theo dõi tiêu thụ và bàn giao công tơ điện, đồng hồ nước theo phòng.</p></div>
      <div className="flex flex-wrap gap-2"><Link className="rounded-xl border p-2 text-sm" to="/billing">Đơn giá & hóa đơn</Link><button className={button} disabled={loading || !!error} onClick={() => open("transfer")}>Ghi bàn giao</button><button className={button} disabled={loading || !!error} onClick={() => open("record")}>Ghi chỉ số mới</button></div></header>
    <div role="tablist" aria-label="Loại chỉ số" className="flex gap-1 rounded-2xl border bg-white p-1.5">
      {(["Electricity", "Water"] as const).map(t => <button key={t} type="button" role="tab" aria-selected={type === t} onClick={() => { setType(t); setNotice(""); }}
        className={`rounded-xl px-4 py-2 text-sm font-semibold ${type === t ? "bg-brand-600 text-white" : "text-slate-600 hover:bg-slate-50"}`}>Chỉ số {UTILITY_TEXT[t].name}</button>)}
    </div>
    {error && <div role="alert" className="rounded-xl bg-red-50 p-3 text-red-700">{error} <button className="underline" onClick={() => void reload()}>Tải lại</button></div>}
    {notice && <p role="status" className="rounded-xl bg-emerald-50 p-3 text-emerald-800">{notice}</p>}
    <section className="flex flex-wrap items-end gap-3 rounded-2xl border bg-white p-4">
      <label>Kỳ ghi chỉ số<input aria-label="Kỳ ghi chỉ số" className={control} type="month" max={todayPeriod()} value={period} onChange={e => setPeriod(e.target.value)} /></label>
      <label>Nhà trọ<select className={control} value={house} onChange={e => { setHouse(e.target.value); setRoomFilter(""); }}><option value="">Tất cả nhà trọ</option>{houses.map(h => <option key={h.id} value={h.id}>{h.name}</option>)}</select></label>
      <label>Phòng<select className={control} value={roomFilter} onChange={e => setRoomFilter(e.target.value)}><option value="">Tất cả phòng</option>{visibleRooms.map(r => <option key={r.id} value={r.id}>{roomName(r.id)}</option>)}</select></label>
      <label className="p-2"><input type="checkbox" checked={history} onChange={e => setHistory(e.target.checked)} /> Xem lịch sử tất cả kỳ</label>
    </section>
    {loading ? <p role="status">Đang tải dữ liệu...</p> : <>
      <div className="rounded-2xl bg-brand-50 p-4 text-brand-900">Tổng {text.name} tiêu thụ {history ? "các kỳ đang xem" : formatPeriod(period)}: <strong>{visible.reduce((sum, r) => sum + r.consumption, 0).toLocaleString("vi-VN")} {text.unit}</strong></div>
      <section className="overflow-x-auto rounded-2xl border bg-white"><table className="w-full text-left text-sm"><thead className="bg-slate-50"><tr>{["Phòng", "Kỳ", "Loại", "Số cũ → mới", "Tiêu thụ", "Trạng thái", "Thao tác"].map(x => <th className="p-3" key={x}>{x}</th>)}</tr></thead>
        <tbody>{page.items.map(r => <tr key={r.id} className="border-t"><td className="p-3">{roomName(r.roomId)}</td><td className="p-3">{formatPeriod(r.periodMonth)}</td><td className="p-3">{kindLabels[r.readingKind]}</td><td className="p-3">{r.previousIndex} → {r.currentIndex}</td><td className="p-3">{r.consumption.toLocaleString("vi-VN")} {text.unit}</td><td className="p-3">{r.isBilled ? "Đã lập hóa đơn · Khóa sửa" : "Chưa lập hóa đơn"}</td><td className="p-3"><button className="text-brand-700 underline disabled:text-slate-400" disabled={r.isBilled} onClick={() => open("record", r)}>Sửa</button></td></tr>)}</tbody></table>
        {!visible.length && <p className="p-6 text-center text-slate-500">Chưa có chỉ số {text.name} theo bộ lọc này.</p>}<Pagination state={page} unit="chỉ số" />
      </section>
      <section className="rounded-2xl border bg-white p-4"><h2 className="font-bold">Tiền điện nước kỳ {formatPeriod(period)}</h2><p className="mb-3 text-sm text-slate-500">Theo chỉ số tiêu thụ và đơn giá áp dụng trong kỳ.</p>
        {charges.filter(c => (!house || c.miniHouseId === house) && (!roomFilter || c.roomId === roomFilter)).map(c => <div key={c.roomId} className="border-t py-2 text-sm">
          <span>{roomName(c.roomId)} · {CHARGE_STATUS_LABELS[c.status]}</span>
          {c.status === "Ready" && <span> · {formatMoney(c.totalAmount)}</span>}
          {c.status === "Billed" && <Link className="ml-2 text-brand-700 underline" to="/billing">Xem hóa đơn</Link>}
          {c.reason && <p className="text-slate-500">{c.reason}</p>}
        </div>)}
        <Link className="text-brand-700 underline" to="/billing">Quản lý hóa đơn →</Link>
      </section>
    </>}
    {mode && <div className="fixed inset-0 z-50 flex items-center justify-center overflow-y-auto bg-black/40 p-4"><section role="dialog" aria-modal="true" aria-labelledby="reading-title" className="my-auto w-full max-w-xl rounded-2xl bg-white p-6 shadow-xl"><h2 id="reading-title" className="text-xl font-bold">{mode === "transfer" ? `Ghi chỉ số ${text.name} bàn giao chuyển phòng` : editing ? `Sửa chỉ số ${text.name}` : `Ghi chỉ số ${text.name} mới`}</h2>
      <p className="my-2 text-sm text-slate-500">Kỳ {formatPeriod(editing?.periodMonth ?? period)}. Chỉ số đã lập hóa đơn không được sửa.</p>
      {error && <p role="alert" className="text-red-700">{error}</p>}
      <form onSubmit={save} className="space-y-3">
        {mode === "transfer" ? <><label className="block">Lượt chuyển phòng đã ghi nhận ở mục lưu trú<select required className={control} value={stayId} onChange={e => { const target = stays.find(s => s.id === e.target.value); const source = stays.find(s => s.id === target?.transferredFromId); setStayId(e.target.value); setPrevious(source ? baseline(source.roomId)?.toString() ?? "" : ""); }}><option value="">Chọn lượt chuyển phòng</option>{transferStays.map(s => <option key={s.id} value={s.id}>{s.residentName}: {stays.find(o => o.id === s.transferredFromId)?.roomCode ?? "Phòng cũ"} → {s.roomCode} · {s.checkInDate}</option>)}</select></label>
          {!transferStays.length && <p className="text-sm text-amber-700">Chưa có lượt chuyển phòng trong kỳ này. Thực hiện chuyển phòng ở mục lưu trú trước.</p>}
          <p className="text-sm text-slate-500">Nhập chỉ số {text.meter} tại thời điểm bàn giao cho từng phòng.</p></> :
          <label className="block">Phòng<select required disabled={!!editing} className={control} value={roomId} onChange={e => selectRoom(e.target.value)}><option value="">Chọn phòng</option>{visibleRooms.map(r => <option key={r.id} value={r.id}>{roomName(r.id)}</option>)}</select></label>}
        <label className="block">{mode === "transfer" ? "Chỉ số đầu kỳ phòng cũ" : "Chỉ số đầu kỳ"}<input required className={control} type="number" min="0" max="9999999999.99" step="0.01" value={previous} onChange={e => setPrevious(e.target.value)} /></label>
        <label className="block">{mode === "transfer" ? "Chỉ số chốt phòng cũ" : "Chỉ số cuối kỳ"}<input required className={control} type="number" min="0" max="9999999999.99" step="0.01" value={current} onChange={e => setCurrent(e.target.value)} /></label>
        {mode === "transfer" && <label className="block">Chỉ số bắt đầu phòng mới<input required className={control} type="number" min="0" max="9999999999.99" step="0.01" value={starting} onChange={e => setStarting(e.target.value)} /></label>}
        {mode === "record" && <label className="block">Liên kết ảnh {text.meter} (không bắt buộc)<input className={control} type="url" maxLength={500} value={photo} onChange={e => setPhoto(e.target.value)} /></label>}
        <label className="block">Ghi chú<textarea className={control} maxLength={300} value={note} onChange={e => setNote(e.target.value)} /></label>
        <div className="flex justify-end gap-2"><button type="button" disabled={busy} className="rounded-xl border px-4 py-2" onClick={() => { setMode(null); setError(""); }}>Hủy</button><button className={button} disabled={busy}>{busy ? "Đang lưu..." : "Lưu chỉ số"}</button></div>
      </form></section></div>}
  </div>;
}
