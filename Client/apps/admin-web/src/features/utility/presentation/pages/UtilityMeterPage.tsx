import { WorkspaceHeading, DetailList } from "../../../../shared/ui/WorkspaceUi";
import { useEffect, useMemo, useRef, useState } from "react";
import { Link } from "react-router-dom";
import { useAuth } from "../../../auth";
import { CHARGE_STATUS_LABELS, utilityBillApi, type RoomCharge } from "../../../billing";
import { createUtilityApi } from "../../data/datasources/utilityApi";
import { UTILITY_TEXT, validateElectricity, type MeterReadingItem, type ReadingHouse, type ReadingRoom, type TransferStay, type UtilityKind } from "../../domain/entities/utility";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";
import { formatMoney, formatPeriod } from "../../../../shared/lib/format";
import { t } from "../../../../shared/i18n/language";

const todayPeriod = () => new Date().toLocaleDateString("sv-SE").slice(0, 7);
const kindLabels = { Periodic: t("Chốt định kỳ"), Starting: t("Nhận phòng"), Closing: t("Bàn giao phòng cũ") };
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
  const [selectedReadingId, setSelectedReadingId] = useState<string>();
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
  // Meter replaced in this period: the opening index is the first index of the new meter (Review 3).
  const [replaced, setReplaced] = useState(false);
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
    } catch (e) { if (ticket === generation.current) setError(e instanceof Error ? e.message : t("Không tải được dữ liệu.")); }
    finally { if (ticket === generation.current) setLoading(false); }
  }
  useEffect(() => { void reload(); return () => { generation.current++; }; }, [api, period]);
  const visibleRooms = rooms.filter(r => !house || r.miniHouseId === house);
  const visible = readings.filter(r => r.utilityType === type && (history || r.periodMonth === period)
    && (!roomFilter || r.roomId === roomFilter) && visibleRooms.some(room => room.id === r.roomId));
  const page = usePagination(visible, 15);
  const selected = page.items.find(reading => reading.id === selectedReadingId) ?? page.items[0];
  const roomName = (id: string) => {
    const room = rooms.find(r => r.id === id);
    return room ? `${houses.find(h => h.id === room.miniHouseId)?.name ?? ""} · ${room.roomCode}` : t("Phòng không còn hoạt động");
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
    setError(""); setNotice(""); setMode(kind); setEditing(row ?? null); setStayId(""); setStarting(""); setNote(row?.note ?? ""); setPhoto(row?.photoUrl ?? ""); setReplaced(false);
    setRoomId(row?.roomId ?? ""); setPrevious(row?.previousIndex.toString() ?? ""); setCurrent(row?.currentIndex.toString() ?? "");
  }
  async function save(event: React.FormEvent) {
    event.preventDefault(); setError(""); setBusy(true);
    try {
      if (mode === "transfer") {
        if (!stayId || !previous.trim() || !current.trim() || !starting.trim()) throw new Error(t("Chọn lượt chuyển phòng và nhập đủ các chỉ số."));
        const source = stays.find(s => s.id === stays.find(row2 => row2.id === stayId)?.transferredFromId);
        const problem = validateElectricity({ roomId: source?.roomId ?? "", periodMonth: period, previousIndex: Number(previous), currentIndex: Number(current) });
        if (problem) throw new Error(problem);
        await api.transfer({ destinationOccupancyId: stayId, sourcePreviousIndex: Number(previous), sourceClosingIndex: Number(current), destinationStartingIndex: Number(starting), note }, type);
      } else {
        if (!previous.trim() || !current.trim()) throw new Error(t("Nhập đủ chỉ số đầu và cuối."));
        if (replaced && !note.trim()) throw new Error(t("Khi thay công tơ, hãy ghi chỉ số chốt của công tơ cũ và ngày thay vào ô Ghi chú."));
        const input = { roomId, periodMonth: editing?.periodMonth ?? period, previousIndex: Number(previous), currentIndex: Number(current), note, photoUrl: photo, ...(replaced ? { meterReplaced: true } : {}) };
        const problem = validateElectricity(input);
        if (problem) throw new Error(problem);
        if (editing) await api.update(editing.id, input, type); else await api.record(input, type);
      }
      setMode(null); setNotice(mode === "transfer" ? t("Đã lưu chỉ số {0} bàn giao.", text.name) : editing ? t("Đã cập nhật chỉ số {0}.", text.name) : t("Đã ghi chỉ số {0}.", text.name)); await reload();
    } catch (e) { setError(e instanceof Error ? e.message : t("Không lưu được chỉ số.")); }
    finally { setBusy(false); }
  }
  return <div className="space-y-5">
    <WorkspaceHeading title={t("Chỉ số điện nước")} description={t("Ghi chỉ số từng phòng và kiểm tra mức tiêu thụ trước khi lập hóa đơn.")} actions={<div className="flex flex-wrap gap-2"><Link className="rounded-xl border p-2 text-sm" to="/billing">{t("Đơn giá & hóa đơn")}</Link><button className={button} disabled={loading || !!error} onClick={() => open("transfer")}>{t("Ghi bàn giao")}</button><button className={button} disabled={loading || !!error} onClick={() => open("record")}>{t("Ghi chỉ số mới")}</button></div>} />
    <div role="tablist" aria-label={t("Loại chỉ số")} className="flex gap-1 rounded-2xl border bg-white p-1.5">
      {(["Electricity", "Water"] as const).map(row3 => <button key={row3} type="button" role="tab" aria-selected={type === row3} onClick={() => { setType(row3); setNotice(""); }}
        className={`rounded-xl px-4 py-2 text-sm font-semibold ${type === row3 ? "bg-brand-600 text-white" : "text-slate-600 hover:bg-slate-50"}`}>{t("Chỉ số")} {UTILITY_TEXT[row3].name}</button>)}
    </div>
    {error && <div role="alert" className="rounded-xl bg-red-50 p-3 text-red-700">{error} <button className="underline" onClick={() => void reload()}>{t("Tải lại")}</button></div>}
    {notice && <p role="status" className="rounded-xl bg-emerald-50 p-3 text-emerald-800">{notice}</p>}
    <section className="flex flex-wrap items-end gap-3 rounded-2xl border bg-white p-4">
      <label>{t("Kỳ ghi chỉ số")}<input aria-label={t("Kỳ ghi chỉ số")} className={control} type="month" max={todayPeriod()} value={period} onChange={e => setPeriod(e.target.value)} /></label>
      <label>{t("Nhà trọ")}<select className={control} value={house} onChange={e => { setHouse(e.target.value); setRoomFilter(""); }}><option value="">{t("Tất cả nhà trọ")}</option>{houses.map(h => <option key={h.id} value={h.id}>{h.name}</option>)}</select></label>
      <label>{t("Phòng")}<select className={control} value={roomFilter} onChange={e => setRoomFilter(e.target.value)}><option value="">{t("Tất cả phòng")}</option>{visibleRooms.map(r => <option key={r.id} value={r.id}>{roomName(r.id)}</option>)}</select></label>
      <label className="p-2"><input type="checkbox" checked={history} onChange={e => setHistory(e.target.checked)} /> {t("Xem lịch sử tất cả kỳ")}</label>
    </section>
    {loading ? <p role="status">{t("Đang tải dữ liệu...")}</p> : <>
      <div className="rounded-xl bg-sky-50 px-4 py-3 text-sm text-blue-900">{t("Tổng")} {text.name} {t("tiêu thụ")} {history ? t("các kỳ đang xem") : formatPeriod(period)}: <strong>{visible.reduce((sum, r) => sum + r.consumption, 0).toLocaleString("vi-VN")} {text.unit}</strong></div>
      <div className="grid items-start gap-4 xl:grid-cols-[minmax(0,1.8fr)_minmax(245px,1fr)]">
      <section className="overflow-hidden rounded-2xl border bg-white"><h2 className="border-b px-4 py-3 text-lg font-semibold">{t("Sổ")} {text.name} {t("theo phòng")}</h2><div className="overflow-x-auto"><table className="w-full min-w-[580px] text-left text-sm"><thead className="bg-slate-50"><tr>{[t("Phòng"), t("Kỳ"), t("Loại"), t("Số cũ → mới"), t("Tiêu thụ"), t("Trạng thái"), t("Thao tác")].map(x => <th className="p-3" key={x}>{x}</th>)}</tr></thead>
        <tbody>{page.items.map(r => <tr key={r.id} className="border-t"><td className="p-3"><button type="button" aria-pressed={selected?.id === r.id} className="text-left font-semibold text-blue-700 hover:underline" onClick={() => setSelectedReadingId(r.id)}>{roomName(r.roomId)}</button></td><td className="p-3">{formatPeriod(r.periodMonth)}</td><td className="p-3">{kindLabels[r.readingKind]}</td><td className="p-3">{r.previousIndex} → {r.currentIndex}</td><td className="p-3">{r.consumption.toLocaleString("vi-VN")} {text.unit}</td><td className="p-3">{r.isBilled ? t("Đã lập hóa đơn · Khóa sửa") : t("Chưa lập hóa đơn")}</td><td className="p-3"><button className="text-brand-700 underline disabled:text-slate-400" disabled={r.isBilled} onClick={() => open("record", r)}>{t("Sửa")}</button></td></tr>)}</tbody></table></div>
        {!visible.length && <p className="p-6 text-center text-slate-500">{t("Chưa có chỉ số")} {text.name} {t("theo bộ lọc này.")}</p>}<Pagination state={page} unit={t("chỉ số")} />
      </section>
      {selected && <aside className="rounded-2xl border border-sky-200 bg-sky-50 p-4">
        <p className="text-xs font-semibold text-blue-700">{t("Kỳ")} {formatPeriod(selected.periodMonth)}</p>
        <h2 className="mt-2 text-lg font-semibold">{roomName(selected.roomId)}</h2>
        <DetailList rows={[
          [t("Loại chỉ số"), kindLabels[selected.readingKind]], [t("Số cũ"), `${selected.previousIndex.toLocaleString("vi-VN")} ${text.unit}`],
          [t("Số mới"), `${selected.currentIndex.toLocaleString("vi-VN")} ${text.unit}`],
          [t("Mức sử dụng"), `${selected.consumption.toLocaleString("vi-VN")} ${text.unit}`],
          [t("Trạng thái"), selected.isBilled ? t("Đã lập hóa đơn") : t("Chưa lập hóa đơn")],
        ]} />
        {!selected.isBilled && <button type="button" className={button} onClick={() => open("record", selected)}>{t("Sửa chỉ số")}</button>}
      </aside>}</div>
      <section className="rounded-2xl border bg-white p-4"><h2 className="font-bold">{t("Tiền điện nước kỳ")} {formatPeriod(period)}</h2><p className="mb-3 text-sm text-slate-500">{t("Theo chỉ số tiêu thụ và đơn giá áp dụng trong kỳ.")}</p>
        {charges.filter(c => (!house || c.miniHouseId === house) && (!roomFilter || c.roomId === roomFilter)).map(c => <div key={c.roomId} className="border-t py-2 text-sm">
          <span>{roomName(c.roomId)} · {CHARGE_STATUS_LABELS[c.status]}</span>
          {c.status === "Ready" && <span> · {formatMoney(c.totalAmount)}</span>}
          {c.status === "Billed" && <Link className="ml-2 text-brand-700 underline" to="/billing">{t("Xem hóa đơn")}</Link>}
          {c.reason && <p className="text-slate-500">{c.reason}</p>}
        </div>)}
        <Link className="text-brand-700 underline" to="/billing">{t("Quản lý hóa đơn →")}</Link>
      </section>
    </>}
    {mode && <div className="fixed inset-0 z-50 flex items-center justify-center overflow-y-auto bg-black/40 p-4"><section role="dialog" aria-modal="true" aria-labelledby="reading-title" className="my-auto w-full max-w-xl rounded-2xl bg-white p-6 shadow-xl"><h2 id="reading-title" className="text-xl font-bold">{mode === "transfer" ? t("Ghi chỉ số {0} bàn giao chuyển phòng", text.name) : editing ? t("Sửa chỉ số {0}", text.name) : t("Ghi chỉ số {0} mới", text.name)}</h2>
      <p className="my-2 text-sm text-slate-500">{t("Kỳ")} {formatPeriod(editing?.periodMonth ?? period)}{t(". Chỉ số đã lập hóa đơn không được sửa.")}</p>
      {error && <p role="alert" className="text-red-700">{error}</p>}
      <form onSubmit={save} className="space-y-3">
        {mode === "transfer" ? <><label className="block">{t("Lượt chuyển phòng đã ghi nhận ở mục lưu trú")}<select required className={control} value={stayId} onChange={e => { const target = stays.find(s => s.id === e.target.value); const source = stays.find(s => s.id === target?.transferredFromId); setStayId(e.target.value); setPrevious(source ? baseline(source.roomId)?.toString() ?? "" : ""); }}><option value="">{t("Chọn lượt chuyển phòng")}</option>{transferStays.map(s => <option key={s.id} value={s.id}>{s.residentName}: {stays.find(o => o.id === s.transferredFromId)?.roomCode ?? t("Phòng cũ")} → {s.roomCode} · {s.checkInDate}</option>)}</select></label>
          {!transferStays.length && <p className="text-sm text-amber-700">{t("Chưa có lượt chuyển phòng trong kỳ này. Thực hiện chuyển phòng ở mục lưu trú trước.")}</p>}
          <p className="text-sm text-slate-500">{t("Nhập chỉ số")} {text.meter} {t("tại thời điểm bàn giao cho từng phòng.")}</p></> :
          <label className="block">{t("Phòng")}<select required disabled={!!editing} className={control} value={roomId} onChange={e => selectRoom(e.target.value)}><option value="">{t("Chọn phòng")}</option>{visibleRooms.map(r => <option key={r.id} value={r.id}>{roomName(r.id)}</option>)}</select></label>}
        <label className="block">{mode === "transfer" ? t("Chỉ số đầu kỳ phòng cũ") : t("Chỉ số đầu kỳ")}<input required className={control} type="number" min="0" max="9999999999.99" step="0.01" value={previous} onChange={e => setPrevious(e.target.value)} /></label>
        <label className="block">{mode === "transfer" ? t("Chỉ số chốt phòng cũ") : t("Chỉ số cuối kỳ")}<input required className={control} type="number" min="0" max="9999999999.99" step="0.01" value={current} onChange={e => setCurrent(e.target.value)} /></label>
        {mode === "transfer" && <label className="block">{t("Chỉ số bắt đầu phòng mới")}<input required className={control} type="number" min="0" max="9999999999.99" step="0.01" value={starting} onChange={e => setStarting(e.target.value)} /></label>}
        {mode === "record" && <label className="block">{t("Liên kết ảnh")} {text.meter} {t("(không bắt buộc)")}<input className={control} type="url" maxLength={500} value={photo} onChange={e => setPhoto(e.target.value)} /></label>}
        {mode === "record" && <label className="flex items-start gap-2"><input type="checkbox" className="mt-1" checked={replaced} onChange={e => setReplaced(e.target.checked)} /><span>{t("Đã thay công tơ trong kỳ này")}<span className="block text-xs text-slate-500">{t("Chỉ số đầu kỳ là số bắt đầu của công tơ mới. Ghi chỉ số chốt công tơ cũ và ngày thay vào ô Ghi chú.")}</span></span></label>}
        <label className="block">{t("Ghi chú")}{replaced ? " *" : ""}<textarea className={control} maxLength={300} required={replaced} value={note} onChange={e => setNote(e.target.value)} /></label>
        <div className="flex justify-end gap-2"><button type="button" disabled={busy} className="rounded-xl border px-4 py-2" onClick={() => { setMode(null); setError(""); }}>{t("Hủy")}</button><button className={button} disabled={busy}>{busy ? t("Đang lưu...") : t("Lưu chỉ số")}</button></div>
      </form></section></div>}
  </div>;
}
