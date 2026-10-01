import { useState } from "react";
import { Link } from "react-router-dom";

export type RoomStatus = "AVAILABLE" | "OCCUPIED" | "MAINTENANCE" | "RESERVED";

export interface RoomItem {
  id: string;
  miniHouseId: string;
  miniHouseName: string;
  roomCode: string;
  floor: number;
  area: number;
  monthlyPrice: number;
  capacity: number;
  status: RoomStatus;
  currentResident?: string;
  leaseEndDate?: string;
}

const INITIAL_ROOMS: RoomItem[] = [
  // Floor 1
  { id: "r101", miniHouseId: "mh-001", miniHouseName: "SmartLiving Oasis Da Nang", roomCode: "101", floor: 1, area: 28, monthlyPrice: 310, capacity: 1, status: "OCCUPIED", currentResident: "Nguyen Van A", leaseEndDate: "2026-12-31" },
  { id: "r102", miniHouseId: "mh-001", miniHouseName: "SmartLiving Oasis Da Nang", roomCode: "102", floor: 1, area: 30, monthlyPrice: 330, capacity: 2, status: "OCCUPIED", currentResident: "Tran Thi B", leaseEndDate: "2027-02-15" },
  { id: "r103", miniHouseId: "mh-001", miniHouseName: "SmartLiving Oasis Da Nang", roomCode: "103", floor: 1, area: 60, monthlyPrice: 450, capacity: 2, status: "AVAILABLE" },
  { id: "r104", miniHouseId: "mh-001", miniHouseName: "SmartLiving Oasis Da Nang", roomCode: "104", floor: 1, area: 25, monthlyPrice: 280, capacity: 1, status: "MAINTENANCE" },

  // Floor 2
  { id: "r201", miniHouseId: "mh-001", miniHouseName: "SmartLiving Oasis Da Nang", roomCode: "201", floor: 2, area: 28, monthlyPrice: 320, capacity: 1, status: "OCCUPIED", currentResident: "Le Hoang C", leaseEndDate: "2026-11-20" },
  { id: "r202", miniHouseId: "mh-001", miniHouseName: "SmartLiving Oasis Da Nang", roomCode: "202", floor: 2, area: 32, monthlyPrice: 350, capacity: 2, status: "RESERVED", currentResident: "Pham Thu D (Deposit pending)" },
  { id: "r203", miniHouseId: "mh-001", miniHouseName: "SmartLiving Oasis Da Nang", roomCode: "203", floor: 2, area: 60, monthlyPrice: 460, capacity: 2, status: "AVAILABLE" },
  { id: "r204", miniHouseId: "mh-001", miniHouseName: "SmartLiving Oasis Da Nang", roomCode: "204", floor: 2, area: 25, monthlyPrice: 290, capacity: 1, status: "OCCUPIED", currentResident: "Doan Quoc E", leaseEndDate: "2027-01-10" },

  // Floor 3
  { id: "r301", miniHouseId: "mh-001", miniHouseName: "SmartLiving Oasis Da Nang", roomCode: "301", floor: 3, area: 75, monthlyPrice: 520, capacity: 3, status: "OCCUPIED", currentResident: "Bui Minh F", leaseEndDate: "2026-10-31" },
  { id: "r302", miniHouseId: "mh-001", miniHouseName: "SmartLiving Oasis Da Nang", roomCode: "302", floor: 3, area: 75, monthlyPrice: 520, capacity: 3, status: "AVAILABLE" },
];

export function RoomManagementPage() {
  const [rooms, setRooms] = useState<RoomItem[]>(INITIAL_ROOMS);
  const [statusFilter, setStatusFilter] = useState<"all" | RoomStatus>("all");
  const [searchCode, setSearchCode] = useState("");
  const [modalOpen, setModalOpen] = useState(false);

  // New room modal state
  const [roomCode, setRoomCode] = useState("");
  const [floor, setFloor] = useState("1");
  const [area, setArea] = useState("30");
  const [price, setPrice] = useState("320");
  const [capacity, setCapacity] = useState("2");
  const [status, setStatus] = useState<RoomStatus>("AVAILABLE");

  const handleCreateRoom = (e: React.FormEvent) => {
    e.preventDefault();
    const newRoom: RoomItem = {
      id: `r-${Date.now()}`,
      miniHouseId: "mh-001",
      miniHouseName: "SmartLiving Oasis Da Nang",
      roomCode,
      floor: parseInt(floor, 10) || 1,
      area: parseFloat(area) || 30,
      monthlyPrice: parseFloat(price) || 300,
      capacity: parseInt(capacity, 10) || 1,
      status,
    };
    setRooms((prev) => [newRoom, ...prev]);
    setModalOpen(false);
    setRoomCode("");
  };

  const handleStatusChange = (roomId: string, newStatus: RoomStatus) => {
    setRooms((prev) =>
      prev.map((r) => (r.id === roomId ? { ...r, status: newStatus } : r))
    );
  };

  const filteredRooms = rooms.filter((r) => {
    if (searchCode.trim() && !r.roomCode.toLowerCase().includes(searchCode.toLowerCase())) {
      return false;
    }
    if (statusFilter !== "all" && r.status !== statusFilter) {
      return false;
    }
    return true;
  });

  // Group by floor
  const floors = Array.from(new Set(filteredRooms.map((r) => r.floor))).sort((a, b) => a - b);

  // Metrics
  const totalRooms = rooms.length;
  const availableCount = rooms.filter((r) => r.status === "AVAILABLE").length;
  const occupiedCount = rooms.filter((r) => r.status === "OCCUPIED").length;
  const maintenanceCount = rooms.filter((r) => r.status === "MAINTENANCE").length;

  return (
    <div className="space-y-6">
      {/* ━━━━━━━━━━━━━━━━━━━━
          HEADER & BREADCRUMBS
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 rounded-3xl border border-[#E1E9E6] bg-white p-6 sm:p-8 shadow-card">
        <div>
          <nav className="flex items-center gap-2 text-xs text-[#8F9CA9] mb-2" aria-label="Breadcrumb">
            <Link to="/dashboard" className="hover:text-[#123B35]">Dashboard</Link>
            <span>›</span>
            <span className="font-semibold text-[#126B57]">Property Management</span>
            <span>›</span>
            <span className="text-[#123B35] font-bold">Rooms</span>
          </nav>
          <div className="flex items-center gap-2.5">
            <span className="text-xs font-bold uppercase tracking-wider text-[#126B57] bg-emerald-50 px-2.5 py-0.5 rounded-full">
              FE-04
            </span>
            <h1 className="text-2xl sm:text-3xl font-extrabold text-[#123B35]">
              Room & Unit Management
            </h1>
          </div>
          <p className="mt-1.5 text-xs text-[#60758A]">
            Visual floor matrix, capacity, price settings and live occupancy status per room.
          </p>
        </div>

        <button
          type="button"
          onClick={() => setModalOpen(true)}
          className="inline-flex items-center justify-center gap-2 rounded-full bg-[#126B57] px-6 py-3 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#0E5A49] active:scale-95 shrink-0"
        >
          <svg className="h-4 w-4" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2.5}>
            <line x1="12" y1="5" x2="12" y2="19" />
            <line x1="5" y1="12" x2="19" y2="12" />
          </svg>
          <span>Add New Room</span>
        </button>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          ROOM STATUS KPI STATS
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="grid grid-cols-2 gap-4 sm:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Total Units</span>
          <div className="mt-2 text-2xl font-extrabold text-[#123B35]">{totalRooms}</div>
          <span className="text-[11px] text-[#60758A]">In active operation</span>
        </div>

        <div className="rounded-2xl border border-emerald-100 bg-emerald-50/40 p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-emerald-800">Available (Vacant)</span>
          <div className="mt-2 text-2xl font-extrabold text-emerald-700">{availableCount}</div>
          <span className="text-[11px] text-emerald-600 font-semibold">Ready for move-in</span>
        </div>

        <div className="rounded-2xl border border-blue-100 bg-blue-50/40 p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-blue-800">Occupied (Rented)</span>
          <div className="mt-2 text-2xl font-extrabold text-blue-700">{occupiedCount}</div>
          <span className="text-[11px] text-blue-600 font-semibold">Active leases</span>
        </div>

        <div className="rounded-2xl border border-amber-100 bg-amber-50/40 p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-amber-800">Under Maintenance</span>
          <div className="mt-2 text-2xl font-extrabold text-amber-700">{maintenanceCount}</div>
          <span className="text-[11px] text-amber-600 font-semibold">Inspection / repairs</span>
        </div>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          FILTER BAR
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="flex flex-col sm:flex-row items-center justify-between gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-xs">
        <div className="flex items-center gap-2.5 w-full sm:w-64 rounded-xl border border-slate-200 px-3.5 py-2">
          <svg className="h-4 w-4 text-[#126B57]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
            <circle cx="11" cy="11" r="8" />
            <line x1="21" y1="21" x2="16.65" y2="16.65" />
          </svg>
          <input
            type="text"
            value={searchCode}
            onChange={(e) => setSearchCode(e.target.value)}
            placeholder="Search room code..."
            className="w-full border-0 bg-transparent p-0 text-xs font-semibold text-[#123B35] placeholder-slate-400 focus:outline-none"
          />
        </div>

        {/* Status Filter Chips */}
        <div className="flex flex-wrap items-center gap-1.5 w-full sm:w-auto">
          {(["all", "AVAILABLE", "OCCUPIED", "MAINTENANCE", "RESERVED"] as const).map((st) => (
            <button
              key={st}
              type="button"
              onClick={() => setStatusFilter(st)}
              className={`rounded-full px-3.5 py-1.5 text-xs font-bold transition-all ${
                statusFilter === st
                  ? "bg-[#126B57] text-white shadow-xs"
                  : "bg-slate-100 text-[#4B6358] hover:bg-slate-200"
              }`}
            >
              {st === "all" ? "All Statuses" : st}
            </button>
          ))}
        </div>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          VISUAL FLOOR MATRIX
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="space-y-6">
        {floors.map((fl) => {
          const floorRooms = filteredRooms.filter((r) => r.floor === fl);
          return (
            <div key={fl} className="rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-soft">
              <div className="flex items-center justify-between border-b border-slate-100 pb-3 mb-4">
                <h3 className="text-base font-extrabold text-[#123B35]">Floor {fl}</h3>
                <span className="text-xs font-bold text-[#8F9CA9]">{floorRooms.length} Rooms</span>
              </div>

              <div className="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                {floorRooms.map((room) => {
                  const isAvailable = room.status === "AVAILABLE";
                  const isOccupied = room.status === "OCCUPIED";
                  const isMaint = room.status === "MAINTENANCE";

                  return (
                    <div
                      key={room.id}
                      className={`rounded-2xl border p-4 transition-all hover:shadow-md ${
                        isAvailable
                          ? "border-emerald-200 bg-emerald-50/20"
                          : isOccupied
                          ? "border-blue-200 bg-blue-50/20"
                          : isMaint
                          ? "border-amber-200 bg-amber-50/20"
                          : "border-purple-200 bg-purple-50/20"
                      }`}
                    >
                      <div className="flex items-start justify-between">
                        <div>
                          <span className="text-xl font-black text-[#123B35]">Room {room.roomCode}</span>
                          <p className="text-[11px] text-[#60758A] mt-0.5">{room.area} m² • Max {room.capacity} guests</p>
                        </div>

                        {/* Status Chip with dropdown */}
                        <select
                          value={room.status}
                          onChange={(e) => handleStatusChange(room.id, e.target.value as RoomStatus)}
                          className={`rounded-full border px-2.5 py-1 text-[10px] font-extrabold uppercase tracking-wide cursor-pointer focus:outline-none ${
                            isAvailable
                              ? "bg-emerald-100 border-emerald-300 text-emerald-800"
                              : isOccupied
                              ? "bg-blue-100 border-blue-300 text-blue-800"
                              : isMaint
                              ? "bg-amber-100 border-amber-300 text-amber-800"
                              : "bg-purple-100 border-purple-300 text-purple-800"
                          }`}
                        >
                          <option value="AVAILABLE">AVAILABLE</option>
                          <option value="OCCUPIED">OCCUPIED</option>
                          <option value="MAINTENANCE">MAINTENANCE</option>
                          <option value="RESERVED">RESERVED</option>
                        </select>
                      </div>

                      {/* Resident Info or Vacant Indicator */}
                      <div className="mt-4 pt-3 border-t border-slate-200/60">
                        {room.currentResident ? (
                          <div className="text-xs">
                            <span className="text-[#8F9CA9] text-[10px] uppercase font-bold block">Current Tenant</span>
                            <span className="font-bold text-[#123B35]">{room.currentResident}</span>
                            {room.leaseEndDate && (
                              <span className="text-[11px] text-[#60758A] block">Lease until: {room.leaseEndDate}</span>
                            )}
                          </div>
                        ) : (
                          <div className="text-xs text-emerald-700 font-semibold py-1">
                            ✓ Ready for new resident
                          </div>
                        )}
                      </div>

                      {/* Pricing Footer */}
                      <div className="mt-4 flex items-center justify-between pt-2 border-t border-slate-200/60">
                        <span className="text-base font-extrabold text-[#126B57]">
                          ${room.monthlyPrice}
                          <span className="text-[10px] text-[#8F9CA9] font-normal"> /mo</span>
                        </span>

                        <div className="flex gap-1.5">
                          <Link
                            to="/utility"
                            className="rounded-lg bg-white border border-slate-200 p-1.5 text-slate-500 hover:text-[#126B57] hover:border-[#126B57]"
                            title="Meter reading"
                          >
                            <svg className="h-3.5 w-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                              <path d="M13 2L3 14h9l-1 8 10-12h-9l1-8z" />
                            </svg>
                          </Link>
                          <Link
                            to="/occupancy"
                            className="rounded-lg bg-white border border-slate-200 p-1.5 text-slate-500 hover:text-blue-600 hover:border-blue-600"
                            title="Occupancy & Key handoff"
                          >
                            <svg className="h-3.5 w-3.5" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                              <path d="M17 21v-2a4 4 0 00-4-4H5a4 4 0 00-4 4v2" />
                              <circle cx="9" cy="7" r="4" />
                            </svg>
                          </Link>
                        </div>
                      </div>
                    </div>
                  );
                })}
              </div>
            </div>
          );
        })}
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          ADD ROOM MODAL
          ━━━━━━━━━━━━━━━━━━━━ */}
      {modalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-xs p-4 overflow-y-auto">
          <div className="relative w-full max-w-lg rounded-3xl bg-white p-6 sm:p-8 shadow-2xl animate-in fade-in zoom-in-95">
            <h3 className="text-xl font-bold text-[#123B35]">Add New Room Unit</h3>
            <p className="text-xs text-[#60758A] mt-1">Configure room specs, floor assignment and monthly tariff.</p>

            <form onSubmit={handleCreateRoom} className="mt-6 space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Room Code</label>
                  <input
                    required
                    type="text"
                    value={roomCode}
                    onChange={(e) => setRoomCode(e.target.value)}
                    placeholder="e.g. 105 or A201"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Floor</label>
                  <input
                    required
                    type="number"
                    min="1"
                    value={floor}
                    onChange={(e) => setFloor(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Floor Area (m²)</label>
                  <input
                    required
                    type="number"
                    value={area}
                    onChange={(e) => setArea(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Monthly Price ($)</label>
                  <input
                    required
                    type="number"
                    value={price}
                    onChange={(e) => setPrice(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Max Guests</label>
                  <input
                    required
                    type="number"
                    min="1"
                    value={capacity}
                    onChange={(e) => setCapacity(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Initial Status</label>
                  <select
                    value={status}
                    onChange={(e) => setStatus(e.target.value as RoomStatus)}
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  >
                    <option value="AVAILABLE">AVAILABLE</option>
                    <option value="OCCUPIED">OCCUPIED</option>
                    <option value="MAINTENANCE">MAINTENANCE</option>
                    <option value="RESERVED">RESERVED</option>
                  </select>
                </div>
              </div>

              <div className="flex justify-end gap-3 pt-3">
                <button
                  type="button"
                  onClick={() => setModalOpen(false)}
                  className="rounded-full border border-slate-300 px-5 py-2 text-xs font-bold text-slate-700 hover:bg-slate-50"
                >
                  Cancel
                </button>
                <button
                  type="submit"
                  className="rounded-full bg-[#126B57] px-6 py-2 text-xs font-bold text-white shadow-sm hover:bg-[#0E5A49]"
                >
                  Create Room Unit
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
