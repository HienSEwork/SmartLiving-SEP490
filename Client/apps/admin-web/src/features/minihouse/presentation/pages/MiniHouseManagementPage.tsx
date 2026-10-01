import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import { fetchMiniHouses } from "../../data/datasources/minihouseApi";
import type { MiniHouse } from "../../domain/entities/minihouse";

export function MiniHouseManagementPage() {
  const [miniHouses, setMiniHouses] = useState<MiniHouse[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchTerm, setSearchTerm] = useState("");
  const [cityFilter, setCityFilter] = useState("all");
  const [modalOpen, setModalOpen] = useState(false);

  // New Mini-House form state
  const [name, setName] = useState("");
  const [address, setAddress] = useState("");
  const [city, setCity] = useState("Da Nang");
  const [district, setDistrict] = useState("");
  const [roomCount, setRoomCount] = useState("10");
  const [priceFrom, setPriceFrom] = useState("300");
  const [description, setDescription] = useState("");

  useEffect(() => {
    fetchMiniHouses().then((data) => {
      setMiniHouses(data);
      setLoading(false);
    });
  }, []);

  const handleCreateMiniHouse = (e: React.FormEvent) => {
    e.preventDefault();
    const newHouse: MiniHouse = {
      id: `mh-${Date.now()}`,
      name,
      address,
      district,
      city,
      verificationStatus: "VERIFIED",
      roomCount: parseInt(roomCount, 10) || 10,
      occupiedRooms: 0,
      image: "/assets/properties/garden-mini-house.jpg",
      priceFrom: parseInt(priceFrom, 10) || 300,
      tags: ["Eco-Living", "New Listing"],
      description,
      amenities: ["Air Conditioning", "High-speed Wifi", "Solar Water"],
    };

    setMiniHouses((prev) => [newHouse, ...prev]);
    setModalOpen(false);
    // Reset form
    setName("");
    setAddress("");
    setDistrict("");
    setDescription("");
  };

  const filteredHouses = miniHouses.filter((h) => {
    if (searchTerm.trim()) {
      const q = searchTerm.toLowerCase();
      const matchName = h.name.toLowerCase().includes(q);
      const matchAddr = h.address.toLowerCase().includes(q);
      if (!matchName && !matchAddr) return false;
    }
    if (cityFilter !== "all" && h.city?.toLowerCase() !== cityFilter.toLowerCase()) {
      return false;
    }
    return true;
  });

  // Calculate overview metrics
  const totalBuildings = miniHouses.length;
  const totalRooms = miniHouses.reduce((acc, h) => acc + h.roomCount, 0);
  const totalOccupied = miniHouses.reduce((acc, h) => acc + h.occupiedRooms, 0);
  const occupancyRate = totalRooms > 0 ? Math.round((totalOccupied / totalRooms) * 100) : 0;

  return (
    <div className="space-y-6">
      {/* ━━━━━━━━━━━━━━━━━━━━
          PAGE HEADER & BREADCRUMBS
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="flex flex-col sm:flex-row sm:items-center justify-between gap-4 rounded-3xl border border-[#E1E9E6] bg-white p-6 sm:p-8 shadow-card">
        <div>
          <nav className="flex items-center gap-2 text-xs text-[#8F9CA9] mb-2" aria-label="Breadcrumb">
            <Link to="/dashboard" className="hover:text-[#123B35]">Dashboard</Link>
            <span>›</span>
            <span className="font-semibold text-[#126B57]">Property Management</span>
            <span>›</span>
            <span className="text-[#123B35] font-bold">Mini-Houses</span>
          </nav>
          <div className="flex items-center gap-2.5">
            <span className="text-xs font-bold uppercase tracking-wider text-[#126B57] bg-emerald-50 px-2.5 py-0.5 rounded-full">
              FE-03
            </span>
            <h1 className="text-2xl sm:text-3xl font-extrabold text-[#123B35]">
              Mini-House Properties
            </h1>
          </div>
          <p className="mt-1.5 text-xs text-[#60758A]">
            Manage your buildings, verification documents, unit capacity and occupancy across cities.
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
          <span>Add New Mini-House</span>
        </button>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          METRIC KPI TILES
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="grid grid-cols-2 gap-4 sm:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Total Properties</span>
          <div className="mt-2 text-2xl font-extrabold text-[#123B35]">{totalBuildings} Buildings</div>
          <span className="text-[11px] text-emerald-600 font-semibold">100% active</span>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Total Room Capacity</span>
          <div className="mt-2 text-2xl font-extrabold text-[#123B35]">{totalRooms} Units</div>
          <span className="text-[11px] text-[#60758A]">Across all floors</span>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Occupied Units</span>
          <div className="mt-2 text-2xl font-extrabold text-[#2563EB]">{totalOccupied} Rented</div>
          <span className="text-[11px] text-[#60758A]">{totalRooms - totalOccupied} available</span>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-xs">
          <span className="text-[11px] font-bold uppercase tracking-wider text-[#8F9CA9]">Occupancy Rate</span>
          <div className="mt-2 text-2xl font-extrabold text-[#126B57]">{occupancyRate}%</div>
          <div className="mt-1.5 h-1.5 w-full rounded-full bg-slate-100 overflow-hidden">
            <div className="h-full bg-[#126B57] rounded-full" style={{ width: `${occupancyRate}%` }} />
          </div>
        </div>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          SEARCH & FILTER TOOLBAR
          ━━━━━━━━━━━━━━━━━━━━ */}
      <div className="flex flex-col sm:flex-row items-center justify-between gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-xs">
        <div className="flex items-center gap-2.5 w-full sm:w-80 rounded-xl border border-slate-200 px-3.5 py-2">
          <svg className="h-4 w-4 text-[#126B57]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
            <circle cx="11" cy="11" r="8" />
            <line x1="21" y1="21" x2="16.65" y2="16.65" />
          </svg>
          <input
            type="text"
            value={searchTerm}
            onChange={(e) => setSearchTerm(e.target.value)}
            placeholder="Search property name or address..."
            className="w-full border-0 bg-transparent p-0 text-xs font-semibold text-[#123B35] placeholder-slate-400 focus:outline-none"
          />
        </div>

        <div className="flex items-center gap-3 w-full sm:w-auto">
          <label className="text-xs font-bold text-[#60758A]">City:</label>
          <select
            value={cityFilter}
            onChange={(e) => setCityFilter(e.target.value)}
            className="rounded-xl border border-slate-200 bg-white px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:outline-none cursor-pointer"
          >
            <option value="all">All Cities</option>
            <option value="da nang">Da Nang</option>
            <option value="ho chi minh city">Ho Chi Minh City</option>
            <option value="hanoi">Hanoi</option>
          </select>
        </div>
      </div>

      {/* ━━━━━━━━━━━━━━━━━━━━
          PROPERTY CARDS LIST
          ━━━━━━━━━━━━━━━━━━━━ */}
      {loading ? (
        <div className="p-12 text-center text-xs text-[#8F9CA9]">Loading properties...</div>
      ) : filteredHouses.length === 0 ? (
        <div className="rounded-2xl border border-dashed border-slate-300 bg-white p-12 text-center">
          <p className="text-sm font-bold text-[#123B35]">No mini-houses match your filter</p>
        </div>
      ) : (
        <div className="grid grid-cols-1 gap-6 md:grid-cols-2">
          {filteredHouses.map((house) => {
            const occPct = house.roomCount > 0 ? Math.round((house.occupiedRooms / house.roomCount) * 100) : 0;
            return (
              <div
                key={house.id}
                className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-soft transition-all hover:border-[#126B57]/30 hover:shadow-card"
              >
                <div className="relative aspect-[16/8] w-full overflow-hidden bg-slate-100">
                  <img
                    src={house.image || "/assets/properties/garden-mini-house.jpg"}
                    alt={house.name}
                    className="h-full w-full object-cover"
                  />
                  <div className="absolute top-3 left-3">
                    <span className="inline-flex items-center gap-1 rounded-full bg-emerald-900/90 px-3 py-1 text-[11px] font-bold text-white shadow-sm backdrop-blur-xs">
                      ✓ {house.verificationStatus}
                    </span>
                  </div>
                  <div className="absolute top-3 right-3">
                    <span className="inline-flex items-center gap-1 rounded-full bg-white/95 px-3 py-1 text-xs font-extrabold text-[#126B57] shadow-sm">
                      From ${house.priceFrom ?? 300}/mo
                    </span>
                  </div>
                </div>

                <div className="p-6">
                  <div className="flex items-start justify-between gap-2">
                    <div>
                      <h3 className="text-lg font-bold text-[#123B35]">{house.name}</h3>
                      <p className="text-xs text-[#60758A] mt-1 flex items-center gap-1">
                        <svg className="h-3.5 w-3.5 text-[#126B57]" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth={2}>
                          <path d="M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0118 0z" />
                          <circle cx="12" cy="10" r="3" />
                        </svg>
                        <span>{house.address}, {house.district}, {house.city}</span>
                      </p>
                    </div>
                  </div>

                  {/* Occupancy Bar */}
                  <div className="mt-5 rounded-xl bg-[#F8FBF9] p-3.5 border border-slate-100">
                    <div className="flex items-center justify-between text-xs font-bold text-[#123B35] mb-1.5">
                      <span>Occupancy: {house.occupiedRooms} / {house.roomCount} Rooms</span>
                      <span className="text-[#126B57]">{occPct}%</span>
                    </div>
                    <div className="h-2 w-full rounded-full bg-slate-200 overflow-hidden">
                      <div
                        className={`h-full rounded-full transition-all ${
                          occPct > 85 ? "bg-emerald-600" : occPct > 50 ? "bg-blue-600" : "bg-amber-500"
                        }`}
                        style={{ width: `${occPct}%` }}
                      />
                    </div>
                  </div>

                  {/* Actions */}
                  <div className="mt-5 flex items-center justify-between pt-4 border-t border-[#E1E9E6]">
                    <div className="flex flex-wrap gap-1.5">
                      {house.tags?.map((t) => (
                        <span key={t} className="rounded-md bg-slate-100 px-2 py-0.5 text-[10px] font-semibold text-slate-600">
                          {t}
                        </span>
                      ))}
                    </div>

                    <div className="flex items-center gap-2">
                      <Link
                        to="/rooms"
                        className="rounded-full bg-[#126B57] px-4 py-2 text-xs font-bold text-white shadow-xs hover:bg-[#0E5A49]"
                      >
                        Manage Rooms →
                      </Link>
                    </div>
                  </div>
                </div>
              </div>
            );
          })}
        </div>
      )}

      {/* ━━━━━━━━━━━━━━━━━━━━
          ADD MINI-HOUSE MODAL
          ━━━━━━━━━━━━━━━━━━━━ */}
      {modalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/50 backdrop-blur-xs p-4 overflow-y-auto">
          <div className="relative w-full max-w-xl rounded-3xl bg-white p-6 sm:p-8 shadow-2xl animate-in fade-in zoom-in-95">
            <h3 className="text-xl font-bold text-[#123B35]">Register New Mini-House</h3>
            <p className="text-xs text-[#60758A] mt-1">
              Add your building details to start listing rooms and assigning residents.
            </p>

            <form onSubmit={handleCreateMiniHouse} className="mt-6 space-y-4">
              <div>
                <label className="block text-xs font-bold text-[#123B35] mb-1">Building Name</label>
                <input
                  required
                  type="text"
                  value={name}
                  onChange={(e) => setName(e.target.value)}
                  placeholder="e.g. SmartLiving Lotus Residence"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                />
              </div>

              <div>
                <label className="block text-xs font-bold text-[#123B35] mb-1">Street Address</label>
                <input
                  required
                  type="text"
                  value={address}
                  onChange={(e) => setAddress(e.target.value)}
                  placeholder="e.g. 56 Nguyen Thi Minh Khai"
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">District</label>
                  <input
                    required
                    type="text"
                    value={district}
                    onChange={(e) => setDistrict(e.target.value)}
                    placeholder="e.g. Hai Chau"
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">City</label>
                  <select
                    value={city}
                    onChange={(e) => setCity(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  >
                    <option value="Da Nang">Da Nang</option>
                    <option value="Ho Chi Minh City">Ho Chi Minh City</option>
                    <option value="Hanoi">Hanoi</option>
                  </select>
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Total Rooms</label>
                  <input
                    required
                    type="number"
                    min="1"
                    value={roomCount}
                    onChange={(e) => setRoomCount(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="block text-xs font-bold text-[#123B35] mb-1">Starting Price ($/mo)</label>
                  <input
                    required
                    type="number"
                    min="50"
                    value={priceFrom}
                    onChange={(e) => setPriceFrom(e.target.value)}
                    className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold text-[#123B35] mb-1">Short Description</label>
                <textarea
                  rows={3}
                  value={description}
                  onChange={(e) => setDescription(e.target.value)}
                  placeholder="Highlight key amenities, solar power, security features..."
                  className="w-full rounded-xl border border-slate-300 px-3.5 py-2 text-xs font-semibold text-[#123B35] focus:border-[#126B57] focus:outline-none"
                />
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
                  Save Mini-House
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
