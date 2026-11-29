import { useEffect, useMemo, useRef, useState, type FormEvent } from "react";
import { LayoutGrid, List, Plus } from "lucide-react";
import { WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { RoomFloorPlan } from "../widgets/RoomFloorPlan";
import { Link, useSearchParams } from "react-router-dom";
import { useAuth } from "../../../auth";
import { createRoomApi } from "../../data/roomApi";
import { RoomApiError, roomStatusLabels, type Room, type RoomHouse, type RoomInput, type RoomStatus } from "../../domain/room";

const money = (value: number) => new Intl.NumberFormat("vi-VN", { style: "currency", currency: "VND" }).format(value);
const date = (value: string) => new Date(value.endsWith("Z") ? value : `${value}Z`).toLocaleString("vi-VN");
const checkInDate = new Intl.DateTimeFormat("vi-VN", { dateStyle: "short", timeZone: "UTC" });
const message = (error: unknown) => error instanceof Error ? error.message : "Không thể kết nối máy chủ. Vui lòng thử lại.";
const inputClass = "mt-1 w-full rounded-xl border border-slate-300 bg-white px-3 py-2 text-sm focus:border-blue-600 focus:outline-none";
const buttonClass = "rounded-xl border border-slate-200 bg-white px-4 py-2 text-sm font-semibold disabled:cursor-not-allowed disabled:opacity-50";
const primaryClass = "rounded-xl bg-brand-600 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-700 disabled:opacity-50";
const badge: Record<RoomStatus, string> = {
  Vacant: "bg-emerald-50 text-emerald-800", Occupied: "bg-blue-50 text-blue-800",
  Maintenance: "bg-amber-50 text-amber-800", Inactive: "bg-slate-100 text-slate-700",
};
type Modal = { kind: "create" } | { kind: "edit" | "detail" | "delete"; room: Room };
type Fields = { roomCode: string; floor: string; area: string; monthlyPrice: string; capacity: string;
  electricMeterCode: string; waterMeterCode: string; description: string; status: RoomStatus };
const blank: Fields = { roomCode: "", floor: "", area: "", monthlyPrice: "", capacity: "1",
  electricMeterCode: "", waterMeterCode: "", description: "", status: "Vacant" };

export function RoomManagementPage() {
  const { user, authFetch } = useAuth();
  const allowed = user?.role === "OWNER" || user?.role === "ADMIN";
  const api = useMemo(() => createRoomApi(authFetch), [authFetch]);
  const [houses, setHouses] = useState<RoomHouse[]>([]);
  const [houseId, setHouseId] = useState("");
  // `?miniHouseId=` comes from "Xem phòng trọ" on a Mini-House card; it preselects that house once the list loads.
  const linkedHouseId = useSearchParams()[0].get("miniHouseId");
  const [rooms, setRooms] = useState<Room[]>([]);
  const [loadingHouses, setLoadingHouses] = useState(true);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [view, setView] = useState<"plan" | "list">("plan");
  const [search, setSearch] = useState("");
  const [status, setStatus] = useState("all");
  const [floor, setFloor] = useState("all");
  const [page, setPage] = useState(1);
  const [reload, setReload] = useState(0);
  const [modal, setModal] = useState<Modal | null>(null);
  const [fields, setFields] = useState<Fields>(blank);
  const [formError, setFormError] = useState("");
  const [fieldError, setFieldError] = useState<string>();
  const [busy, setBusy] = useState(false);
  const [opening, setOpening] = useState(false);
  const modalRef = useRef<HTMLDivElement>(null);
  const openGeneration = useRef(0);

  useEffect(() => {
    if (!allowed) { setLoadingHouses(false); return; }
    const controller = new AbortController();
    setLoadingHouses(true); setError(""); setModal(null); setRooms([]); setHouses([]); setHouseId("");
    api.houses(controller.signal).then((items) => {
      if (controller.signal.aborted) return;
      setHouses(items); setHouseId(items.find((h) => h.id === linkedHouseId)?.id ?? items[0]?.id ?? "");
    }).catch((e) => { if (!controller.signal.aborted) setError(message(e)); })
      .finally(() => { if (!controller.signal.aborted) setLoadingHouses(false); });
    return () => controller.abort();
  }, [api, allowed, user?.id, linkedHouseId]);

  useEffect(() => {
    if (!allowed || !houseId) { setRooms([]); return; }
    const controller = new AbortController();
    setLoading(true); setRooms([]); setError("");
    api.list(houseId, controller.signal).then((items) => {
      if (!controller.signal.aborted) setRooms(items);
    }).catch((e) => { if (!controller.signal.aborted) setError(message(e)); })
      .finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [api, allowed, houseId, reload]);

  useEffect(() => { setPage(1); }, [houseId, search, status, floor]);
  useEffect(() => {
    if (!modal) return;
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const previousOverflow = document.body.style.overflow;
    document.body.style.overflow = "hidden";
    const focusables = () => Array.from(modalRef.current?.querySelectorAll<HTMLElement>(
      'button:not([disabled]), input:not([disabled]), select:not([disabled]), textarea:not([disabled]), [tabindex="0"]') ?? []);
    focusables()[0]?.focus();
    const keydown = (event: KeyboardEvent) => {
      if (event.key === "Escape" && !busy) setModal(null);
      if (event.key === "Tab") {
        const items = focusables(); const first = items[0]; const last = items[items.length - 1];
        if (event.shiftKey && document.activeElement === first) { event.preventDefault(); last?.focus(); }
        else if (!event.shiftKey && document.activeElement === last) { event.preventDefault(); first?.focus(); }
      }
    };
    document.addEventListener("keydown", keydown);
    return () => { document.body.style.overflow = previousOverflow; document.removeEventListener("keydown", keydown); previous?.focus(); };
  }, [modal, busy]);

  const filtered = rooms.filter((room) => room.roomCode.toLowerCase().includes(search.trim().toLowerCase())
    && (status === "all" || room.status === status) && (floor === "all" || String(room.floor) === floor));
  const pages = Math.max(1, Math.ceil(filtered.length / 10));
  const currentPage = Math.min(page, pages);
  const visible = filtered.slice((currentPage - 1) * 10, currentPage * 10);
  const floors = [...new Set(rooms.map((room) => room.floor))].sort((a, b) => (a ?? -1) - (b ?? -1));
  const houseName = houses.find((house) => house.id === houseId)?.name ?? "";

  function openForm(kind: "create" | "edit", room?: Room) {
    setFormError(""); setFieldError(undefined); setNotice("");
    setFields(room ? { roomCode: room.roomCode, floor: room.floor?.toString() ?? "", area: room.area?.toString() ?? "",
      monthlyPrice: room.monthlyPrice.toString(), capacity: room.capacity.toString(),
      electricMeterCode: room.electricMeterCode ?? "", waterMeterCode: room.waterMeterCode ?? "",
      description: room.description ?? "", status: room.status } : blank);
    setModal(kind === "edit" && room ? { kind: "edit", room } : { kind: "create" });
  }

  async function openRoom(kind: "detail" | "edit" | "delete", id: string) {
    const generation = ++openGeneration.current;
    setOpening(true); setError(""); setNotice(""); setFormError(""); setFieldError(undefined);
    try {
      const room = await api.detail(id);
      if (generation !== openGeneration.current) return;
      if (kind === "edit") openForm("edit", room); else setModal({ kind, room });
    } catch (e) { if (generation === openGeneration.current) setError(message(e)); }
    finally { if (generation === openGeneration.current) setOpening(false); }
  }

  async function save(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    if (busy || !modal || (modal.kind !== "create" && modal.kind !== "edit")) return;
    setBusy(true); setFormError(""); setFieldError(undefined);
    const input: RoomInput = { roomCode: fields.roomCode.trim(), floor: fields.floor === "" ? null : Number(fields.floor),
      area: fields.area === "" ? null : Number(fields.area), monthlyPrice: Number(fields.monthlyPrice), capacity: Number(fields.capacity),
      electricMeterCode: fields.electricMeterCode.trim() || null, waterMeterCode: fields.waterMeterCode.trim() || null,
      description: fields.description.trim() || null };
    try {
      const saved = modal.kind === "create" ? await api.create(houseId, input) : await api.update(modal.room.id, input, fields.status);
      setRooms((previous) => [...previous.filter((room) => room.id !== saved.id), saved]
        .sort((a, b) => (a.floor ?? -1) - (b.floor ?? -1) || a.roomCode.localeCompare(b.roomCode, "vi")));
      setPage(1); setSearch(""); setStatus("all"); setFloor("all");
      setNotice(modal.kind === "create" ? `Đã thêm phòng ${saved.roomCode}.` : `Đã cập nhật phòng ${saved.roomCode}.`);
      setModal(null);
    } catch (e) { setFormError(message(e)); if (e instanceof RoomApiError) setFieldError(e.field); }
    finally { setBusy(false); }
  }

  async function remove() {
    if (busy || modal?.kind !== "delete") return;
    setBusy(true); setFormError("");
    try {
      await api.remove(modal.room.id);
      setRooms((previous) => previous.filter((room) => room.id !== modal.room.id));
      setNotice(`Đã xóa phòng ${modal.room.roomCode} khỏi danh sách quản lý.`); setModal(null);
    } catch (e) { setFormError(message(e)); }
    finally { setBusy(false); }
  }

  function field(name: keyof Fields, label: string, type = "text", options: { required?: boolean; min?: number; max?: number; step?: string; maxLength?: number } = {}) {
    return <label className="block text-sm font-medium text-slate-700">{label}
      <input name={name} type={type} className={inputClass} value={fields[name]} {...options} disabled={busy}
        aria-invalid={fieldError === name} aria-describedby={fieldError === name ? "room-form-error" : undefined}
        onChange={(e) => setFields((previous) => ({ ...previous, [name]: e.target.value }))} />
      {fieldError === name && <span className="mt-1 block text-xs text-red-700">{formError}</span>}
    </label>;
  }

  if (!allowed) return <section className="rounded-2xl bg-white p-8"><h1 className="text-xl font-bold">Phòng trọ</h1>
    <p className="mt-3">Chức năng này dành cho tài khoản chủ trọ hoặc quản trị viên.</p><Link to="/" className="mt-4 inline-block text-emerald-700">Về trang chủ</Link></section>;

  return <div className="space-y-5 text-slate-900">
    <WorkspaceHeading title="Phòng trọ" description="Xem tình trạng từng tầng và kiểm tra chi tiết phòng."
      actions={<button type="button" className={primaryClass} disabled={!houseId || loadingHouses || loading || opening} onClick={() => openForm("create")}>
        <Plus className="mr-1 inline" size={16} aria-hidden="true" /> Thêm phòng
      </button>} />
    {notice && <p role="status" className="rounded-xl bg-emerald-50 p-4 text-sm text-emerald-800">{notice}</p>}
    {error && <div role="alert" className="rounded-xl bg-red-50 p-4 text-sm text-red-800">{error}
      <button className="ml-3 underline" onClick={() => { if (houseId) setReload((value) => value + 1); else window.location.reload(); }}>Thử lại</button></div>}
    <div className="flex flex-wrap items-end gap-3">
      <label className="block min-w-0 text-sm font-semibold">Nhà trọ
        <select className={inputClass} value={houseId} disabled={loadingHouses || busy} onChange={(e) => {
          openGeneration.current++; setOpening(false); setHouseId(e.target.value); setModal(null); setNotice(""); setFloor("all");
        }}><option value="" disabled>{loadingHouses ? "Đang tải nhà trọ…" : "Chọn nhà trọ"}</option>
          {houses.map((house) => <option key={house.id} value={house.id}>{house.name}</option>)}</select>
      </label>
      {!loadingHouses && !error && houses.length === 0 && <p className="mt-4 text-sm text-slate-600">Bạn chưa có nhà trọ để quản lý phòng.</p>}
      {houseId && <>
          <label className="text-sm">Mã phòng<input className={inputClass} placeholder="Tìm mã phòng…" value={search} onChange={(e) => setSearch(e.target.value)} /></label>
          <label className="text-sm">Trạng thái<select className={inputClass} value={status} onChange={(e) => setStatus(e.target.value)}>
            <option value="all">Tất cả trạng thái</option>{(Object.keys(roomStatusLabels) as RoomStatus[]).map((value) => <option key={value} value={value}>{roomStatusLabels[value]} ({rooms.filter(room => room.status === value).length})</option>)}</select></label>
          <label className="text-sm">Tầng<select className={inputClass} value={floor} onChange={(e) => setFloor(e.target.value)}><option value="all">Tất cả tầng</option>
            {floors.map((value) => <option key={String(value)} value={String(value)}>{value === null ? "Chưa ghi tầng" : value === 0 ? "Tầng trệt" : `Tầng ${value}`}</option>)}</select></label>
          <button className={buttonClass} disabled={loading || opening} onClick={() => setReload((value) => value + 1)}>Làm mới</button>
      </>}
    </div>
    {houseId && <>
      <div aria-label="Cách xem phòng" className="flex flex-wrap items-center gap-2 border-b border-slate-200 pb-3 text-sm">
        {([["plan","Sơ đồ tầng",LayoutGrid],["list","Danh sách",List]] as const).map(([id,label,Icon]) =>
          <button key={id} type="button" onClick={() => setView(id)} aria-pressed={view === id} className={`inline-flex items-center gap-2 rounded-lg px-3 py-2.5 font-semibold ${view === id ? "bg-blue-50 text-blue-700" : "text-slate-600"}`}>
            <Icon size={16} aria-hidden="true"/>{label}
          </button>)}
        <span className="ml-auto text-xs text-slate-500">{loading || error ? "—" : filtered.length} phòng</span>
      </div>
      {view === "plan" && !loading && !error && (
        <RoomFloorPlan rooms={filtered} houseName={houseName} busy={opening} onDetail={id => void openRoom("detail",id)} />
      )}
      {view === "list" && <section className="overflow-hidden rounded-2xl border border-slate-200 bg-white">
        <div className="overflow-x-auto"><table className="w-full whitespace-nowrap text-left text-sm"><caption className="sr-only">Danh sách phòng của {houseName}</caption>
          <thead className="bg-slate-50 text-slate-600"><tr>{["Mã phòng", "Tầng", "Diện tích", "Giá thuê/tháng", "Sức chứa", "Trạng thái", "Thao tác"].map((heading) => <th key={heading} scope="col" className="px-4 py-3 font-semibold">{heading}</th>)}</tr></thead>
          <tbody>{!loading && !error && visible.map((room) => <tr key={room.id} className="border-t border-slate-100 hover:bg-slate-50">
            <td className="px-4 py-4"><button disabled={opening} className="font-bold text-blue-700 hover:underline" onClick={() => openRoom("detail", room.id)}>{room.roomCode}</button></td>
            <td className="px-4 py-4">{room.floor === 0 ? "Trệt" : room.floor ?? "—"}</td><td className="px-4 py-4">{room.area === null ? "—" : `${room.area} m²`}</td>
            <td className="px-4 py-4">{money(room.monthlyPrice)}</td><td className="px-4 py-4">{room.capacity} người</td>
            <td className="px-4 py-4"><span className={`rounded-full px-3 py-1 text-xs font-semibold ${badge[room.status]}`}>{roomStatusLabels[room.status]}</span></td>
            <td className="px-4 py-4"><div className="flex gap-3"><button disabled={opening} onClick={() => openRoom("detail", room.id)} aria-label={`Xem phòng ${room.roomCode}`} className="text-blue-700 hover:underline">Xem</button>
              <button disabled={opening} onClick={() => openRoom("edit", room.id)} aria-label={`Sửa phòng ${room.roomCode}`} className="text-blue-700 hover:underline">Sửa</button>
              <button disabled={opening} onClick={() => openRoom("delete", room.id)} aria-label={`Xóa phòng ${room.roomCode}`} className="text-red-700 hover:underline">Xóa</button></div></td>
          </tr>)}</tbody></table></div>
        <div className="flex flex-wrap items-center justify-between gap-3 border-t border-slate-100 p-4 text-sm text-slate-600">
          <span>{filtered.length} phòng · Trang {currentPage}/{pages}</span><div className="flex gap-2">
            <button className={buttonClass} disabled={currentPage <= 1} onClick={() => setPage(currentPage - 1)}>Trước</button>
            <button className={buttonClass} disabled={currentPage >= pages} onClick={() => setPage(currentPage + 1)}>Sau</button></div>
        </div>
      </section>}
        {loading ? <p role="status" className="p-10 text-center text-slate-500">Đang tải phòng…</p> : !error && filtered.length === 0 ?
          <p className="p-10 text-center text-slate-500">{rooms.length === 0 ? "Nhà này chưa có phòng. Chọn Thêm phòng để bắt đầu." : "Không có phòng phù hợp bộ lọc."}</p> : null}
    </>}
    {opening && <p role="status" className="text-sm text-slate-600">Đang tải chi tiết phòng…</p>}
    {modal && <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/50 p-4" onClick={(e) => { if (e.target === e.currentTarget && !busy) setModal(null); }}>
      <div ref={modalRef} role="dialog" aria-modal="true" aria-labelledby="room-dialog-title" className="max-h-[90vh] w-full max-w-2xl overflow-y-auto rounded-2xl bg-white p-6 shadow-xl">
        <div className="mb-5 flex items-start justify-between gap-4"><div><h2 id="room-dialog-title" className="text-xl font-bold">{
          modal.kind === "create" ? "Thêm phòng" : modal.kind === "edit" ? `Sửa phòng ${modal.room.roomCode}` : modal.kind === "delete" ? `Xóa phòng ${modal.room.roomCode}?` : `Chi tiết phòng ${modal.room.roomCode}`}</h2>
          <p className="mt-1 text-sm text-slate-500">{houseName}</p></div><button aria-label="Đóng" className={buttonClass} disabled={busy} onClick={() => setModal(null)}>✕</button></div>
        {formError && <p id="room-form-error" role="alert" className="mb-4 rounded-xl bg-red-50 p-3 text-sm text-red-800">{formError}</p>}
        {(modal.kind === "create" || modal.kind === "edit") && <form onSubmit={save}>
          <div className="grid gap-4 sm:grid-cols-2">
            {field("roomCode", "Mã phòng *", "text", { required: true, maxLength: 30 })}
            {field("floor", "Tầng (0 = tầng trệt)", "number", { min: 0, max: 2147483647, step: "1" })}
            {field("area", "Diện tích (m²)", "number", { min: 0.01, max: 999999.99, step: "0.01" })}
            {field("monthlyPrice", "Giá thuê/tháng (VNĐ) *", "number", { required: true, min: 0.01, step: "0.01" })}
            {field("capacity", "Sức chứa (người) *", "number", { required: true, min: 1, max: 20, step: "1" })}
            {modal.kind === "edit" ? <label className="text-sm font-medium text-slate-700">Trạng thái
              <select className={inputClass} disabled={busy || modal.room.status === "Occupied"} value={fields.status} onChange={(e) => setFields((previous) => ({ ...previous, status: e.target.value as RoomStatus }))}>
                <option value="Vacant">Trống</option><option value="Maintenance">Bảo trì</option>{modal.room.status === "Occupied" && <option value="Occupied">Đang ở</option>}
              </select><span className="mt-1 block text-xs text-slate-500">Trạng thái đang ở được cập nhật khi nhận/trả phòng.</span></label> :
              <p className="self-center text-sm text-slate-500">Phòng mới có trạng thái Trống.</p>}
            {field("electricMeterCode", "Mã công tơ điện", "text", { maxLength: 50 })}{field("waterMeterCode", "Mã công tơ nước", "text", { maxLength: 50 })}
            <label className="text-sm font-medium text-slate-700 sm:col-span-2">Tiện nghi và ghi chú<textarea className={inputClass} rows={3} maxLength={1000} disabled={busy} value={fields.description}
              placeholder="Ví dụ: 1 giường, 1 tủ quần áo, 1 máy lạnh"
              onChange={(e) => setFields((previous) => ({ ...previous, description: e.target.value }))} /></label>
          </div><div className="mt-6 flex justify-end gap-3"><button type="button" className={buttonClass} disabled={busy} onClick={() => setModal(null)}>Hủy</button>
            <button type="submit" className={primaryClass} disabled={busy}>{busy ? "Đang lưu…" : "Lưu phòng"}</button></div>
        </form>}
        {modal.kind === "detail" && <>
          <dl className="grid gap-4 sm:grid-cols-2">{[
            ["Mã phòng", modal.room.roomCode], ["Trạng thái", roomStatusLabels[modal.room.status]], ["Tầng", modal.room.floor === 0 ? "Trệt" : modal.room.floor ?? "—"],
            ["Diện tích", modal.room.area === null ? "—" : `${modal.room.area} m²`], ["Giá thuê/tháng", money(modal.room.monthlyPrice)], ["Sức chứa", `${modal.room.capacity} người`],
            ["Mã công tơ điện", modal.room.electricMeterCode ?? "—"], ["Mã công tơ nước", modal.room.waterMeterCode ?? "—"],
            ["Ngày tạo", date(modal.room.createdAt)], ["Cập nhật", date(modal.room.updatedAt)],
          ].map(([label, value]) => <div key={label}><dt className="text-xs text-slate-500">{label}</dt><dd className="mt-1 break-words text-sm font-semibold">{value}</dd></div>)}</dl>
          <section className="mt-5 rounded-xl bg-slate-50 p-4" aria-labelledby="room-amenities-title">
            <h3 id="room-amenities-title" className="font-semibold">Tiện nghi và ghi chú</h3>
            <p className="mt-2 whitespace-pre-wrap break-words text-sm text-slate-600">{modal.room.description || "Chưa ghi thông tin tiện nghi của phòng."}</p>
          </section>
          <section className="mt-5 rounded-xl border border-slate-200 p-4" aria-labelledby="room-occupants-title">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <h3 id="room-occupants-title" className="font-semibold">Cư dân đang ở</h3>
              {modal.room.occupants && <span className="text-sm text-slate-600">{modal.room.occupants.length} / {modal.room.capacity} người</span>}
            </div>
            {!modal.room.occupants ? <p className="mt-2 text-sm text-slate-600">Chưa tải được danh sách cư dân.</p>
              : modal.room.occupants.length === 0 ? <p className="mt-2 text-sm text-slate-600">Chưa có cư dân nhận phòng.</p>
              : <ul className="mt-2 divide-y divide-slate-100">
                {modal.room.occupants.map((occupant) => <li key={occupant.id} className="py-3">
                  <div className="flex flex-wrap items-center gap-2">
                    <span className="break-words font-medium">{occupant.fullName}</span>
                    {occupant.isRepresentative && <span className="rounded-full bg-emerald-50 px-2.5 py-1 text-xs font-semibold text-emerald-800">Đại diện phòng</span>}
                  </div>
                  <p className="mt-1 text-sm text-slate-600">Nhận phòng ngày {checkInDate.format(new Date(occupant.checkInDate))}</p>
                </li>)}
              </ul>}
          </section>
          <div className="mt-6 flex justify-end gap-3"><button className={`${buttonClass} text-red-700`} onClick={() => { setFormError(""); setModal({ kind: "delete", room: modal.room }); }}>Xóa phòng</button>
            <button className={primaryClass} onClick={() => openForm("edit", modal.room)}>Sửa phòng</button></div>
        </>}
        {modal.kind === "delete" && <>
          <p className="text-sm leading-6 text-slate-600">Phòng <strong>{modal.room.roomCode}</strong> sẽ được ngừng sử dụng và ẩn khỏi danh sách. Lịch sử liên quan vẫn được giữ lại.
            Không thể xóa phòng còn cư dân hoặc hợp đồng đang hiệu lực.</p>
          <div className="mt-6 flex justify-end gap-3"><button className={buttonClass} disabled={busy} onClick={() => setModal(null)}>Hủy</button>
            <button className="rounded-xl bg-red-700 px-4 py-2 text-sm font-semibold text-white disabled:opacity-50" disabled={busy} onClick={remove}>{busy ? "Đang xóa…" : "Xác nhận xóa"}</button></div>
        </>}
      </div>
    </div>}
  </div>;
}
