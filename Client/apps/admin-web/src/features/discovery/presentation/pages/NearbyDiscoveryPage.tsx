import { useState, useEffect, useMemo } from "react";
import { useAuth } from "../../../auth";
import { discoveryApi, PROPERTIES } from "../../data/discoveryApi";
import type { PropertyLocation, NearbyAmenity, AmenityCategory } from "../../domain/discovery";

const CATEGORIES: { key: AmenityCategory | "ALL"; label: string; icon: string; color: string }[] = [
  { key: "ALL", label: "Tất cả địa điểm", icon: "M4 6h16M4 12h16M4 18h7", color: "bg-slate-100 text-slate-800" },
  { key: "BUS_METRO", label: "Giao thông & Metro", icon: "M8 7h8m-8 5h8m-4 5v2m-6 0h12a2 2 0 002-2V6a2 2 0 00-2-2H6a2 2 0 00-2 2v11a2 2 0 002 2z", color: "bg-blue-100 text-blue-800" },
  { key: "MART", label: "Siêu thị & Chợ", icon: "M16 11V7a4 4 0 00-8 0v4M5 9h14l1 12H4L5 9z", color: "bg-emerald-100 text-emerald-800" },
  { key: "HOSPITAL", label: "Y tế & Cấp cứu", icon: "M12 4v16m8-8H4", color: "bg-rose-100 text-rose-800" },
  { key: "COFFEE_WORK", label: "Cà phê & Coworking", icon: "M18 8h1a4 4 0 010 8h-1M2 8h16v9a4 4 0 01-4 4H6a4 4 0 01-4-4V8z", color: "bg-amber-100 text-amber-800" },
  { key: "LAUNDRY", label: "Tiệm giặt sấy", icon: "M19 11a7 7 0 01-7 7m0 0a7 7 0 01-7-7m7 7v4m0 0H8m4 0h4m-4-8a3 3 0 100-6 3 3 0 000 6z", color: "bg-cyan-100 text-cyan-800" },
  { key: "EDUCATION", label: "Trường học & Đại học", icon: "M12 14l9-5-9-5-9 5 9 5zm0 0l6.16-3.422a12.083 12.083 0 01.665 6.479A11.952 11.952 0 0012 20.055a11.952 11.952 0 00-6.824-2.998 12.078 12.078 0 01.665-6.479L12 14zm-4 6v-7.5l4-2.222", color: "bg-purple-100 text-purple-800" },
  { key: "BANK", label: "Ngân hàng & ATM", icon: "M3 10h18M7 15h1m4 0h1m-7 4h12a3 3 0 003-3V8a3 3 0 00-3-3H6a3 3 0 00-3 3v8a3 3 0 003 3z", color: "bg-indigo-100 text-indigo-800" },
  { key: "OTHER", label: "Khác & Bãi xe", icon: "M17.657 16.657L13.414 20.9a1.998 1.998 0 01-2.827 0l-4.244-4.243a8 8 0 1111.314 0z", color: "bg-teal-100 text-teal-800" },
];

export function NearbyDiscoveryPage() {
  const { getAccessToken } = useAuth();
  const [selectedProperty, setSelectedProperty] = useState<PropertyLocation>(PROPERTIES[0]);
  const [radiusMeters, setRadiusMeters] = useState<number>(1000);
  const [selectedCategory, setSelectedCategory] = useState<AmenityCategory | "ALL">("ALL");
  const [searchQuery, setSearchQuery] = useState("");
  const [amenities, setAmenities] = useState<NearbyAmenity[]>([]);
  const [loading, setLoading] = useState(true);
  const [activePin, setActivePin] = useState<NearbyAmenity | null>(null);

  // Add landmark modal
  const [isAddLandmarkOpen, setIsAddLandmarkOpen] = useState(false);
  const [newLandmark, setNewLandmark] = useState({
    name: "",
    category: "OTHER" as AmenityCategory,
    address: "",
    distanceMeters: 250,
    notes: "",
  });

  const [toastMessage, setToastMessage] = useState<string | null>(null);
  const showToast = (msg: string) => {
    setToastMessage(msg);
    setTimeout(() => setToastMessage(null), 3000);
  };

  useEffect(() => {
    async function loadNearby() {
      setLoading(true);
      try {
        const token = await getAccessToken();
        const data = await discoveryApi.searchNearby(
          {
            latitude: selectedProperty.latitude,
            longitude: selectedProperty.longitude,
            radiusMeters,
            category: selectedCategory,
          },
          token
        );
        setAmenities(data);
      } catch (err) {
        console.error("Failed to load nearby amenities", err);
      } finally {
        setLoading(false);
      }
    }
    loadNearby();
  }, [selectedProperty, radiusMeters, selectedCategory, getAccessToken]);

  const filteredAmenities = useMemo(() => {
    return amenities.filter((a) => {
      const matchSearch =
        a.name.toLowerCase().includes(searchQuery.toLowerCase()) ||
        a.address.toLowerCase().includes(searchQuery.toLowerCase());
      return matchSearch;
    });
  }, [amenities, searchQuery]);

  const handleAddLandmark = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!newLandmark.name || !newLandmark.address) return;
    const added = await discoveryApi.addCustomLandmark(selectedProperty.id, {
      name: newLandmark.name,
      category: newLandmark.category,
      address: newLandmark.address,
      latitude: selectedProperty.latitude + 0.001,
      longitude: selectedProperty.longitude + 0.001,
      distanceMeters: Number(newLandmark.distanceMeters),
      source: "SmartLivingVerified",
      isOpenNow: true,
      notes: newLandmark.notes,
    });
    setAmenities((prev) => [added, ...prev]);
    setIsAddLandmarkOpen(false);
    setNewLandmark({ name: "", category: "OTHER", address: "", distanceMeters: 250, notes: "" });
    showToast(`Đã ghi nhận địa điểm lân cận: ${added.name}`);
  };

  // Convert amenity to circular radar coordinates (normalized 0-100% on SVG radar)
  const getRadarPosition = (amenity: NearbyAmenity, idx: number) => {
    // Generate deterministic angles based on index or coordinate offset
    const angle = (idx * (360 / Math.max(amenities.length, 1)) * Math.PI) / 180;
    // Normalize distance relative to selected radius (max radius = 85% of SVG radius to stay inside bounds)
    const normDist = Math.min((amenity.distanceMeters / radiusMeters) * 85, 90);
    // Center is (150, 150) in a 300x300 SVG viewBox
    const x = 150 + Math.cos(angle) * (normDist * 1.3);
    const y = 150 + Math.sin(angle) * (normDist * 1.3);
    return { x, y };
  };

  return (
    <div className="space-y-6">
      {/* Toast */}
      {toastMessage && (
        <div className="fixed bottom-6 right-6 z-50 flex items-center gap-3 rounded-2xl bg-[#123B35] px-5 py-3.5 text-white shadow-2xl">
          <svg className="h-5 w-5 text-[#20B982]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
          </svg>
          <span className="text-sm font-semibold">{toastMessage}</span>
        </div>
      )}

      {/* Header */}
      <div className="flex flex-col justify-between gap-4 sm:flex-row sm:items-center">
        <div>
          <div className="flex items-center gap-2 text-xs font-bold uppercase tracking-wider text-[#126B57]">
            <span>KHÁM PHÁ TIỆN ÍCH NGOẠI KHU (FE-15 & FE-16)</span>
            <span>•</span>
            <span>GPS RADAR & LOCAL MAP ENGINE</span>
          </div>
          <h1 className="mt-1 text-2xl font-black text-[#102A43] sm:text-3xl">
            Tiện ích Lân cận & Bản đồ Định vị
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Khảo sát mạng lưới trạm Metro, siêu thị, bệnh viện, trường học và địa điểm thiết yếu xung quanh tòa nhà Mini-House.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <button
            onClick={() => setIsAddLandmarkOpen(true)}
            className="flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-sm font-bold text-white shadow-sm transition-all hover:bg-[#15a26a] hover:shadow"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            </svg>
            Ghim tiện ích mới
          </button>
        </div>
      </div>

      {/* Property Selector Bar */}
      <div className="rounded-3xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
        <div className="flex flex-col gap-4 lg:flex-row lg:items-center lg:justify-between">
          <div className="flex items-center gap-4">
            <div className="flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl bg-[#DDF5EA] text-[#126B57]">
              <svg className="h-6 w-6" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
              </svg>
            </div>
            <div>
              <div className="text-xs font-bold uppercase text-[#60758A]">Tòa nhà đang chọn</div>
              <div className="flex items-center gap-2">
                <select
                  value={selectedProperty.id}
                  onChange={(e) => {
                    const found = PROPERTIES.find((p) => p.id === e.target.value);
                    if (found) setSelectedProperty(found);
                  }}
                  className="mt-0.5 rounded-lg border-none bg-transparent p-0 text-lg font-black text-[#102A43] focus:outline-none focus:ring-0 cursor-pointer hover:text-[#126B57]"
                >
                  {PROPERTIES.map((p) => (
                    <option key={p.id} value={p.id}>
                      {p.name} ({p.code})
                    </option>
                  ))}
                </select>
              </div>
              <p className="mt-0.5 text-xs text-[#60758A]">{selectedProperty.address}</p>
            </div>
          </div>

          <div className="flex flex-wrap items-center gap-3">
            <div className="flex items-center gap-1.5 rounded-xl border border-emerald-200 bg-emerald-50 px-3 py-1.5 text-xs font-semibold text-emerald-800">
              <span className="h-2 w-2 rounded-full bg-emerald-500 animate-pulse"></span>
              GPS: {selectedProperty.latitude.toFixed(4)}°N, {selectedProperty.longitude.toFixed(4)}°E
            </div>

            <div className="flex items-center gap-1 rounded-xl border border-[#E1E9E6] bg-slate-50 p-1">
              {[500, 1000, 2000, 5000].map((r) => (
                <button
                  key={r}
                  onClick={() => setRadiusMeters(r)}
                  className={`rounded-lg px-2.5 py-1 text-xs font-bold transition-all ${
                    radiusMeters === r
                      ? "bg-[#123B35] text-white shadow-sm"
                      : "text-[#60758A] hover:text-[#102A43]"
                  }`}
                >
                  {r >= 1000 ? `${r / 1000}km` : `${r}m`}
                </button>
              ))}
            </div>
          </div>
        </div>
      </div>

      {/* Main Grid: Interactive Radar Map (Left) & Amenities Listing (Right) */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        {/* Radar Map Sandbox */}
        <div className="lg:col-span-6">
          <div className="sticky top-6 overflow-hidden rounded-3xl border border-[#E1E9E6] bg-[#0E2924] p-6 text-white shadow-xl">
            <div className="flex items-center justify-between border-b border-[#1D4A41] pb-3">
              <div className="flex items-center gap-2">
                <span className="flex h-2.5 w-2.5 rounded-full bg-[#20B982] animate-ping"></span>
                <span className="font-mono text-xs font-bold uppercase tracking-wider text-[#A3E5D0]">
                  Radar Định Vị Vệ Tinh (Radius: {radiusMeters}m)
                </span>
              </div>
              <span className="rounded bg-[#163E36] px-2 py-0.5 font-mono text-[10px] text-[#A3E5D0]">
                {filteredAmenities.length} POI Pins
              </span>
            </div>

            {/* Radar Screen Visual */}
            <div className="relative my-4 flex aspect-square w-full items-center justify-center">
              <svg className="h-full w-full max-w-[420px]" viewBox="0 0 300 300">
                {/* Distance concentric circles */}
                <circle cx="150" cy="150" r="130" fill="none" stroke="#1D4A41" strokeWidth="1" strokeDasharray="4 4" />
                <circle cx="150" cy="150" r="95" fill="none" stroke="#1D4A41" strokeWidth="1" />
                <circle cx="150" cy="150" r="60" fill="none" stroke="#1D4A41" strokeWidth="1" strokeDasharray="4 4" />
                <circle cx="150" cy="150" r="25" fill="#163E36" fillOpacity="0.4" stroke="#20B982" strokeWidth="1.5" />

                {/* Radar Grid Crosshairs */}
                <line x1="150" y1="10" x2="150" y2="290" stroke="#1D4A41" strokeWidth="0.8" />
                <line x1="10" y1="150" x2="290" y2="150" stroke="#1D4A41" strokeWidth="0.8" />

                {/* Range Labels */}
                <text x="154" y="275" fill="#75A89C" fontSize="8" fontFamily="monospace">
                  {radiusMeters}m
                </text>
                <text x="154" y="240" fill="#75A89C" fontSize="8" fontFamily="monospace">
                  {Math.round(radiusMeters * 0.66)}m
                </text>
                <text x="154" y="205" fill="#75A89C" fontSize="8" fontFamily="monospace">
                  {Math.round(radiusMeters * 0.33)}m
                </text>

                {/* North Heading */}
                <text x="150" y="20" fill="#20B982" fontSize="9" fontWeight="bold" textAnchor="middle">
                  BẮC (N)
                </text>

                {/* Center Property Beacon */}
                <circle cx="150" cy="150" r="6" fill="#20B982" className="animate-pulse" />
                <circle cx="150" cy="150" r="12" fill="none" stroke="#20B982" strokeWidth="1.5" opacity="0.6" />

                {/* Amenity Pins */}
                {filteredAmenities.map((amenity, idx) => {
                  const { x, y } = getRadarPosition(amenity, idx);
                  const isSelected = activePin?.placeId === amenity.placeId;
                  return (
                    <g
                      key={amenity.placeId}
                      className="cursor-pointer transition-transform hover:scale-125"
                      onClick={() => setActivePin(amenity)}
                    >
                      <circle
                        cx={x}
                        cy={y}
                        r={isSelected ? 7 : 5}
                        fill={isSelected ? "#F59E0B" : "#38BDF8"}
                        stroke="#0E2924"
                        strokeWidth="1.5"
                      />
                      {isSelected && (
                        <circle cx={x} cy={y} r="10" fill="none" stroke="#F59E0B" strokeWidth="1" strokeDasharray="2 2" />
                      )}
                    </g>
                  );
                })}
              </svg>

              {/* Center Tooltip for Selected Property */}
              <div className="pointer-events-none absolute bottom-3 left-3 rounded-xl bg-black/60 px-3 py-1.5 backdrop-blur-md">
                <div className="text-[10px] font-bold text-[#A3E5D0]">TÂM ĐIỂM TÒA NHÀ</div>
                <div className="text-xs font-semibold text-white">{selectedProperty.name}</div>
              </div>
            </div>

            {/* Active Pin Details Drawer */}
            {activePin ? (
              <div className="rounded-2xl border border-[#20B982]/30 bg-[#163E36] p-4 text-white">
                <div className="flex items-start justify-between">
                  <div>
                    <span className="inline-block rounded-md bg-[#20B982]/20 px-2 py-0.5 text-[11px] font-bold text-[#20B982]">
                      {activePin.category}
                    </span>
                    <h4 className="mt-1 text-base font-black text-white">{activePin.name}</h4>
                    <p className="mt-0.5 text-xs text-[#A3E5D0]">{activePin.address}</p>
                  </div>
                  <button
                    onClick={() => setActivePin(null)}
                    className="text-slate-400 hover:text-white"
                  >
                    ✕
                  </button>
                </div>

                <div className="mt-3 flex items-center gap-4 text-xs font-medium text-[#D1EBE3]">
                  <div className="flex items-center gap-1.5">
                    <svg className="h-4 w-4 text-[#20B982]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 7h8m0 0v8m0-8l-8 8-4-4-6 6" />
                    </svg>
                    <span>{activePin.distanceMeters} mét</span>
                  </div>
                  <div className="flex items-center gap-1.5">
                    <svg className="h-4 w-4 text-amber-400" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                      <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
                    </svg>
                    <span>~{activePin.walkingMinutes} phút đi bộ</span>
                  </div>
                </div>

                <div className="mt-3 flex gap-2">
                  <a
                    href={`https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(
                      `${activePin.name}, ${activePin.address}`
                    )}`}
                    target="_blank"
                    rel="noreferrer"
                    className="flex flex-1 items-center justify-center gap-2 rounded-xl bg-[#20B982] py-2 text-xs font-bold text-[#0E2924] hover:bg-[#1caa76]"
                  >
                    Mở Google Maps dẫn đường
                  </a>
                </div>
              </div>
            ) : (
              <div className="rounded-2xl border border-dashed border-[#1D4A41] p-3 text-center text-xs text-[#75A89C]">
                Nhấp vào các chấm xanh radar để xem thông tin chi tiết địa điểm.
              </div>
            )}
          </div>
        </div>

        {/* POI Directory List */}
        <div className="space-y-4 lg:col-span-6">
          {/* Search & Category Pills */}
          <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm">
            <div className="relative">
              <svg
                className="absolute left-3.5 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-400"
                fill="none"
                viewBox="0 0 24 24"
                stroke="currentColor"
              >
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
              </svg>
              <input
                type="text"
                placeholder="Tìm kiếm địa điểm, trạm xe buýt, trường học..."
                value={searchQuery}
                onChange={(e) => setSearchQuery(e.target.value)}
                className="w-full rounded-xl border border-[#E1E9E6] py-2 pl-10 pr-4 text-sm text-[#102A43] placeholder-[#60758A] focus:border-[#18B878] focus:outline-none"
              />
            </div>

            {/* Category horizontal pills */}
            <div className="mt-3 flex flex-wrap gap-1.5">
              {CATEGORIES.map((cat) => (
                <button
                  key={cat.key}
                  onClick={() => setSelectedCategory(cat.key)}
                  className={`rounded-full px-3 py-1 text-xs font-bold transition-all ${
                    selectedCategory === cat.key
                      ? "bg-[#126B57] text-white shadow-sm"
                      : "bg-[#F4F8F6] text-[#60758A] hover:bg-[#E1E9E6] hover:text-[#102A43]"
                  }`}
                >
                  {cat.label}
                </button>
              ))}
            </div>
          </div>

          {/* Cards List */}
          <div className="space-y-3">
            {loading ? (
              <div className="rounded-2xl border border-[#E1E9E6] bg-white py-12 text-center text-sm text-[#60758A]">
                Đang quét tiện ích xung quanh tọa độ...
              </div>
            ) : filteredAmenities.length === 0 ? (
              <div className="rounded-2xl border border-[#E1E9E6] bg-white py-12 text-center text-sm text-[#60758A]">
                Không tìm thấy tiện ích phù hợp trong bán kính {radiusMeters}m.
              </div>
            ) : (
              filteredAmenities.map((amenity) => {
                const isSelected = activePin?.placeId === amenity.placeId;
                return (
                  <div
                    key={amenity.placeId}
                    onClick={() => setActivePin(amenity)}
                    className={`cursor-pointer rounded-2xl border bg-white p-4 shadow-sm transition-all hover:border-[#18B878] hover:shadow-md ${
                      isSelected ? "border-[#18B878] ring-2 ring-[#18B878]/20" : "border-[#E1E9E6]"
                    }`}
                  >
                    <div className="flex items-start justify-between gap-3">
                      <div className="flex-1">
                        <div className="flex items-center gap-2">
                          <h4 className="font-bold text-[#102A43]">{amenity.name}</h4>
                          {amenity.source === "SmartLivingVerified" && (
                            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[10px] font-bold text-[#126B57]">
                              Đã xác minh
                            </span>
                          )}
                        </div>
                        <p className="mt-1 text-xs text-[#60758A]">{amenity.address}</p>
                        {amenity.notes && (
                          <div className="mt-1 text-[11px] text-[#126B57] font-medium">
                            💡 {amenity.notes}
                          </div>
                        )}
                      </div>

                      <div className="text-right">
                        <div className="text-sm font-black text-[#123B35]">
                          {amenity.distanceMeters}m
                        </div>
                        <div className="text-[11px] text-[#60758A]">
                          ~{amenity.walkingMinutes} phút đi bộ
                        </div>
                      </div>
                    </div>

                    <div className="mt-3 flex items-center justify-between border-t border-[#F4F8F6] pt-3 text-xs">
                      <div className="flex items-center gap-2">
                        {amenity.rating && (
                          <span className="flex items-center gap-1 font-bold text-amber-600">
                            ★ {amenity.rating}
                          </span>
                        )}
                        <span className="text-[#60758A]">Nguồn: {amenity.source}</span>
                      </div>

                      <a
                        href={`https://www.google.com/maps/search/?api=1&query=${encodeURIComponent(
                          `${amenity.name}, ${amenity.address}`
                        )}`}
                        target="_blank"
                        rel="noreferrer"
                        onClick={(e) => e.stopPropagation()}
                        className="font-bold text-[#18B878] hover:underline"
                      >
                        Bản đồ →
                      </a>
                    </div>
                  </div>
                );
              })
            )}
          </div>
        </div>
      </div>

      {/* MODAL: Add Custom Landmark */}
      {isAddLandmarkOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-lg rounded-3xl bg-white p-6 shadow-2xl">
            <div className="flex items-center justify-between border-b border-[#E1E9E6] pb-4">
              <h3 className="text-lg font-black text-[#102A43]">Ghim tiện ích địa phương mới</h3>
              <button
                onClick={() => setIsAddLandmarkOpen(false)}
                className="rounded-full p-1 text-slate-400 hover:bg-slate-100 hover:text-slate-600"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handleAddLandmark} className="mt-4 space-y-4">
              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Tên địa điểm / tiện ích *</label>
                <input
                  type="text"
                  required
                  value={newLandmark.name}
                  onChange={(e) => setNewLandmark({ ...newLandmark, name: e.target.value })}
                  placeholder="Ví dụ: Bãi giữ xe ô tô 24/7 hẻm 48"
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-xs font-bold uppercase text-[#60758A]">Phân loại *</label>
                  <select
                    value={newLandmark.category}
                    onChange={(e) => setNewLandmark({ ...newLandmark, category: e.target.value as AmenityCategory })}
                    className="mt-1 w-full rounded-xl border border-[#E1E9E6] bg-white px-3 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  >
                    <option value="MART">Siêu thị & Chợ</option>
                    <option value="BUS_METRO">Giao thông & Metro</option>
                    <option value="HOSPITAL">Y tế & Cấp cứu</option>
                    <option value="COFFEE_WORK">Cà phê & Coworking</option>
                    <option value="LAUNDRY">Tiệm giặt sấy</option>
                    <option value="BANK">Ngân hàng & ATM</option>
                    <option value="OTHER">Bãi xe & Khác</option>
                  </select>
                </div>

                <div>
                  <label className="block text-xs font-bold uppercase text-[#60758A]">Khoảng cách (mét) *</label>
                  <input
                    type="number"
                    required
                    min={10}
                    max={5000}
                    value={newLandmark.distanceMeters}
                    onChange={(e) => setNewLandmark({ ...newLandmark, distanceMeters: Number(e.target.value) })}
                    className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Địa chỉ cụ thể *</label>
                <input
                  type="text"
                  required
                  value={newLandmark.address}
                  onChange={(e) => setNewLandmark({ ...newLandmark, address: e.target.value })}
                  placeholder="Số nhà, tên đường, phường..."
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] px-3.5 py-2 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="block text-xs font-bold uppercase text-[#60758A]">Ghi chú cho cư dân</label>
                <textarea
                  rows={2}
                  value={newLandmark.notes}
                  onChange={(e) => setNewLandmark({ ...newLandmark, notes: e.target.value })}
                  placeholder="Ví dụ: Có sạc xe điện, chủ bãi xe thân thiện..."
                  className="mt-1 w-full rounded-xl border border-[#E1E9E6] p-3 text-sm text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="mt-6 flex justify-end gap-3 border-t border-[#E1E9E6] pt-4">
                <button
                  type="button"
                  onClick={() => setIsAddLandmarkOpen(false)}
                  className="rounded-xl border border-[#E1E9E6] px-4 py-2 text-sm font-semibold text-[#102A43] hover:bg-slate-50"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2 text-sm font-bold text-white shadow transition-colors hover:bg-[#15a26a]"
                >
                  Lưu địa điểm
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
