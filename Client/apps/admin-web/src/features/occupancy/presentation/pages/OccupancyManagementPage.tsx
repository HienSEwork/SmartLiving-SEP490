import { DetailList, WorkspaceHeading } from "../../../../shared/ui/WorkspaceUi";
import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import type { CheckInPayload, OccupancyRecord, OccupancyStatus } from "../../domain/entities/occupancy";
import { fetchOccupancies } from "../../data/datasources/occupancyApi";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

export function OccupancyManagementPage() {
  const [occupancies, setOccupancies] = useState<OccupancyRecord[]>([]);
  const [loading, setLoading] = useState(true);
  const [activeTab, setActiveTab] = useState<"ACTIVE" | "COMPLETED">("ACTIVE");
  const [searchQuery, setSearchQuery] = useState("");

  // Modals
  const [isCheckInModalOpen, setIsCheckInModalOpen] = useState(false);
  const [checkInStep, setCheckInStep] = useState(0);
  const stepHeading = useRef<HTMLHeadingElement>(null);
  useEffect(() => { if (isCheckInModalOpen) stepHeading.current?.focus(); }, [isCheckInModalOpen, checkInStep]);
  const [selectedRecordForDetail, setSelectedRecordForDetail] = useState<OccupancyRecord | null>(null);
  const [checkOutTarget, setCheckOutTarget] = useState<OccupancyRecord | null>(null);

  // Check-in form state
  const [ciName, setCiName] = useState("");
  const [ciPhone, setCiPhone] = useState("");
  const [ciRoom, setCiRoom] = useState("103");
  const [ciDate, setCiDate] = useState(new Date().toISOString().split("T")[0]);
  const [ciKeys, setCiKeys] = useState(2);
  const [ciCards, setCiCards] = useState(1);
  const [ciAcRemote, setCiAcRemote] = useState(true);
  const [ciElecMeter, setCiElecMeter] = useState(1500);
  const [ciWaterMeter, setCiWaterMeter] = useState(60);
  const [ciNote, setCiNote] = useState("Phòng sạch sẽ, thiết bị hoạt động tốt.");

  // Check-out form state
  const [coFinalElec, setCoFinalElec] = useState(1650);
  const [coFinalWater, setCoFinalWater] = useState(68);
  const [coDeduction, setCoDeduction] = useState(0);
  const [coDeductionReason, setCoDeductionReason] = useState("");

  useEffect(() => {
    fetchOccupancies().then((data) => {
      setOccupancies(data);
      setLoading(false);
    });
  }, []);

  const activeRecords = occupancies.filter((o) => o.status === "ACTIVE");
  const completedRecords = occupancies.filter((o) => o.status === "COMPLETED");

  const displayedRecords = (activeTab === "ACTIVE" ? activeRecords : completedRecords).filter((o) => {
    return (
      o.residentName.toLowerCase().includes(searchQuery.toLowerCase()) ||
      o.roomCode.toLowerCase().includes(searchQuery.toLowerCase()) ||
      o.residentPhone.includes(searchQuery)
    );
  });
  const recordPage = usePagination(displayedRecords, 20);

  const handlePerformCheckIn = (e: React.FormEvent) => {
    e.preventDefault();
    if (!ciName || !ciPhone || !ciRoom) return;

    const newRecord: OccupancyRecord = {
      id: `occ-${Date.now()}`,
      roomId: `r-${ciRoom}`,
      roomCode: ciRoom,
      miniHouseId: "mh-001",
      miniHouseName: "Nhà trọ Ninh Kiều",
      residentId: `res-${Date.now()}`,
      residentName: ciName,
      residentPhone: ciPhone,
      checkInDate: ciDate,
      isRepresentative: true,
      status: "ACTIVE",
      checklist: {
        keysDelivered: ciKeys,
        smartCardsDelivered: ciCards,
        acRemoteDelivered: ciAcRemote,
        meterElectricityInitial: ciElecMeter,
        meterWaterInitial: ciWaterMeter,
        roomConditionNote: ciNote,
      },
    };

    setOccupancies([newRecord, ...occupancies]);
    setIsCheckInModalOpen(false);
    // Reset
    setCiName("");
    setCiPhone("");
  };

  const handlePerformCheckOut = (e: React.FormEvent) => {
    e.preventDefault();
    if (!checkOutTarget) return;

    const updated = occupancies.map((o) => {
      if (o.id === checkOutTarget.id) {
        return {
          ...o,
          status: "COMPLETED" as OccupancyStatus,
          checkOutDate: new Date().toISOString().split("T")[0],
          checklist: o.checklist
            ? {
                ...o.checklist,
                roomConditionNote: `${o.checklist.roomConditionNote} | Trả phòng: Điện cuối ${coFinalElec}, Nước cuối ${coFinalWater}. Trừ cọc: ${coDeduction.toLocaleString("vi-VN")}đ (${coDeductionReason || "Không"}).`,
              }
            : undefined,
        };
      }
      return o;
    });

    setOccupancies(updated);
    setCheckOutTarget(null);
  };

  return (
    <div className="space-y-6">
      <WorkspaceHeading title="Lưu trú" description="Theo dõi người ở từng phòng và các lần bàn giao." actions={
        <div className="flex flex-wrap items-center gap-3">
          <Link
            to="/rooms"
            className="inline-flex items-center gap-2 rounded-xl border border-slate-300 bg-white px-4 py-2.5 text-xs font-bold text-slate-900 transition-all hover:bg-slate-50"
          >
            <svg className="h-4 w-4 text-brand-700" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
            </svg>
            Danh sách phòng
          </Link>
          <button
            type="button"
            onClick={() => { setCheckInStep(0); setIsCheckInModalOpen(true); }}
            className="inline-flex items-center gap-2 rounded-xl bg-brand-600 px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-brand-700"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
            Nhận phòng mới
          </button>
        </div>
      } />
      {!isCheckInModalOpen && <>
      <div className="grid gap-3 sm:grid-cols-3">
        {[
          ["Phòng đang ở", new Set(activeRecords.map(item => item.roomId)).size], ["Biên bản bàn giao", occupancies.filter(item => item.checklist).length],
          ["Hồ sơ đã trả phòng", completedRecords.length],
        ].map(([label, value]) => <div key={label} className="rounded-xl border border-slate-200 bg-white p-4"><p className="text-sm text-slate-600">{label}</p><strong className="mt-2 block text-2xl text-brand-700">{loading ? "—" : value}</strong></div>)}
      </div>

      {/* Navigation Tabs & Search */}
      <div className="flex flex-col gap-3 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-2">
          <button
            type="button"
            onClick={() => setActiveTab("ACTIVE")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              activeTab === "ACTIVE"
                ? "bg-brand-600 text-white shadow-sm"
                : "border border-slate-300 bg-white text-slate-500 hover:bg-slate-50"
            }`}
          >
            Đang lưu trú ({activeRecords.length})
          </button>
          <button
            type="button"
            onClick={() => setActiveTab("COMPLETED")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              activeTab === "COMPLETED"
                ? "bg-brand-600 text-white shadow-sm"
                : "border border-slate-300 bg-white text-slate-500 hover:bg-slate-50"
            }`}
          >
            Lịch sử trả phòng ({completedRecords.length})
          </button>
        </div>

        <div className="relative w-full sm:w-72">
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Tìm theo số phòng, tên cư dân..."
            className="w-full rounded-xl border border-slate-300 py-2 pl-9 pr-3 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
          />
          <svg className="absolute left-3 top-2.5 h-4 w-4 text-slate-500" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
        </div>
      </div>

      {/* Records Table */}
      <div className="overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-sm">
        {loading ? (
          <div className="p-8 text-center text-sm text-slate-500">Đang tải dữ liệu lưu trú...</div>
        ) : displayedRecords.length === 0 ? (
          <div className="p-12 text-center">
            <p className="text-sm font-semibold text-slate-900">Không có biên bản nào</p>
            <p className="mt-1 text-xs text-slate-500">Chưa có dữ liệu cho mục này hoặc bộ lọc không khớp.</p>
          </div>
        ) : (
          <>
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-slate-200 bg-slate-50 text-[11px] font-bold uppercase tracking-wider text-slate-500">
                  <th className="py-3.5 px-4">Phòng & Tòa nhà</th>
                  <th className="py-3.5 px-4">Người lưu trú / Đại diện</th>
                  <th className="py-3.5 px-4">Ngày nhận phòng</th>
                  {activeTab === "COMPLETED" && <th className="py-3.5 px-4">Ngày trả phòng</th>}
                  <th className="py-3.5 px-4">Biên bản bàn giao</th>
                  <th className="py-3.5 px-4">Trạng thái</th>
                  <th className="py-3.5 px-4 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-slate-200">
                {recordPage.items.map((r) => (
                  <tr key={r.id} className="transition-colors hover:bg-slate-50/60">
                    <td className="py-3 px-4">
                      <div className="font-bold text-slate-900">Phòng {r.roomCode}</div>
                      <div className="text-[11px] text-slate-500">{r.miniHouseName}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="flex items-center gap-1.5 font-bold text-slate-900">
                        <span>{r.residentName}</span>
                        {r.isRepresentative && (
                          <span className="rounded bg-brand-100 px-1.5 py-0.5 text-[10px] font-bold text-brand-700">
                            Đại diện
                          </span>
                        )}
                      </div>
                      <div className="text-[11px] text-slate-500">SĐT: {r.residentPhone}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-semibold text-slate-900">{r.checkInDate}</div>
                      <div className="text-[11px] text-emerald-600 font-medium">Bàn giao hợp lệ</div>
                    </td>

                    {activeTab === "COMPLETED" && (
                      <td className="py-3 px-4">
                        <div className="font-semibold text-slate-900">{r.checkOutDate || "Đã thanh lý"}</div>
                        <div className="text-[11px] text-purple-600 font-medium">Đã thanh toán cọc</div>
                      </td>
                    )}

                    <td className="py-3 px-4">
                      {r.checklist ? (
                        <div className="space-y-0.5 text-[11px]">
                          <div className="text-slate-900">
                            ⚡ Điện đầu: <span className="font-mono font-bold">{r.checklist.meterElectricityInitial} kWh</span>
                          </div>
                          <div className="text-slate-900">
                            💧 Nước đầu: <span className="font-mono font-bold">{r.checklist.meterWaterInitial} m³</span>
                          </div>
                          <div className="text-slate-500">
                            🔑 {r.checklist.keysDelivered} Chìa cơ • 🪪 {r.checklist.smartCardsDelivered} Thẻ từ
                          </div>
                        </div>
                      ) : (
                        <span className="text-slate-500">Chưa cập nhật biên bản</span>
                      )}
                    </td>

                    <td className="py-3 px-4">
                      {r.status === "ACTIVE" ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2.5 py-1 text-[11px] font-semibold text-emerald-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-emerald-500"></span>
                          Đang lưu trú
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 rounded-full bg-purple-50 px-2.5 py-1 text-[11px] font-semibold text-purple-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-purple-500"></span>
                          Đã trả phòng
                        </span>
                      )}
                    </td>

                    <td className="py-3 px-4 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        <button
                          type="button"
                          onClick={() => setSelectedRecordForDetail(r)}
                          className="rounded-lg border border-slate-300 bg-white px-2.5 py-1.5 text-[11px] font-bold text-slate-900 transition-all hover:bg-slate-50"
                        >
                          Biên bản
                        </button>
                        {r.status === "ACTIVE" && (
                          <button
                            type="button"
                            onClick={() => {
                              setCheckOutTarget(r);
                              setCoFinalElec((r.checklist?.meterElectricityInitial || 1500) + 120);
                              setCoFinalWater((r.checklist?.meterWaterInitial || 50) + 12);
                            }}
                            className="rounded-lg bg-rose-50 px-2.5 py-1.5 text-[11px] font-bold text-rose-700 transition-all hover:bg-rose-100"
                          >
                            Trả phòng
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination state={recordPage} unit="lượt lưu trú" />
          </>
        )}
      </div>

      {/* Handover Details Modal */}
      {selectedRecordForDetail && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-lg rounded-3xl border border-slate-200 bg-white p-6 shadow-2xl animate-fade-in">
            <div className="flex items-start justify-between border-b border-slate-200 pb-4">
              <div>
                <h3 className="text-lg font-bold text-slate-900">Biên bản Bàn giao Phòng {selectedRecordForDetail.roomCode}</h3>
                <p className="text-xs text-slate-500">{selectedRecordForDetail.miniHouseName}</p>
              </div>
              <button
                type="button"
                onClick={() => setSelectedRecordForDetail(null)}
                className="rounded-full p-1.5 text-slate-500 hover:bg-slate-50"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <div className="mt-4 space-y-3 text-xs">
              <div className="grid grid-cols-2 gap-3">
                <div className="rounded-xl bg-slate-50 p-3 border border-slate-200">
                  <span className="text-[11px] font-bold uppercase text-slate-500">Cư dân đại diện</span>
                  <p className="mt-1 font-bold text-slate-900">{selectedRecordForDetail.residentName}</p>
                  <p className="text-slate-500">{selectedRecordForDetail.residentPhone}</p>
                </div>
                <div className="rounded-xl bg-slate-50 p-3 border border-slate-200">
                  <span className="text-[11px] font-bold uppercase text-slate-500">Ngày nhận phòng</span>
                  <p className="mt-1 font-bold text-slate-900">{selectedRecordForDetail.checkInDate}</p>
                  <p className="text-emerald-600 font-semibold">Tình trạng: {selectedRecordForDetail.status}</p>
                </div>
              </div>

              {selectedRecordForDetail.checklist && (
                <div className="rounded-2xl border border-slate-200 bg-white p-4 space-y-2">
                  <div className="text-xs font-bold uppercase tracking-wider text-brand-700">
                    Danh mục thiết bị & Công tơ đã chốt
                  </div>
                  <div className="grid grid-cols-2 gap-2 text-xs">
                    <div className="flex justify-between py-1 border-b border-slate-100">
                      <span className="text-slate-500">Chỉ số điện ban đầu:</span>
                      <span className="font-mono font-bold text-slate-900">
                        {selectedRecordForDetail.checklist.meterElectricityInitial} kWh
                      </span>
                    </div>
                    <div className="flex justify-between py-1 border-b border-slate-100">
                      <span className="text-slate-500">Chỉ số nước ban đầu:</span>
                      <span className="font-mono font-bold text-slate-900">
                        {selectedRecordForDetail.checklist.meterWaterInitial} m³
                      </span>
                    </div>
                    <div className="flex justify-between py-1 border-b border-slate-100">
                      <span className="text-slate-500">Số chìa khóa cơ:</span>
                      <span className="font-bold text-slate-900">
                        {selectedRecordForDetail.checklist.keysDelivered} chìa
                      </span>
                    </div>
                    <div className="flex justify-between py-1 border-b border-slate-100">
                      <span className="text-slate-500">Thẻ từ thang máy:</span>
                      <span className="font-bold text-slate-900">
                        {selectedRecordForDetail.checklist.smartCardsDelivered} thẻ
                      </span>
                    </div>
                  </div>

                  <div className="mt-2 rounded-xl bg-slate-50 p-3 text-[11px]">
                    <span className="font-bold text-slate-900">Ghi chú tình trạng: </span>
                    <span className="text-slate-500">{selectedRecordForDetail.checklist.roomConditionNote}</span>
                  </div>
                </div>
              )}
            </div>

            <div className="mt-5 flex justify-end">
              <button
                type="button"
                onClick={() => setSelectedRecordForDetail(null)}
                className="rounded-xl bg-brand-600 px-5 py-2 text-xs font-bold text-white hover:bg-brand-700"
              >
                Đã hiểu
              </button>
            </div>
          </div>
        </div>
      )}

      </>}

      {/* Check-In Modal */}
      {isCheckInModalOpen && (
        <div className="grid items-start gap-5 xl:grid-cols-[minmax(0,1.6fr)_minmax(245px,1fr)]">
          <section className="rounded-2xl border border-slate-200 bg-white p-4 sm:p-6">
            <div className="flex items-start justify-between border-b border-slate-200 pb-4">
              <div>
                <h2 ref={stepHeading} tabIndex={-1} className="text-xl font-semibold text-slate-900">Nhận phòng · {["Chọn phòng", "Thông tin người ở", "Bàn giao"][checkInStep]}</h2>
                <p className="text-xs text-slate-500">Bước {checkInStep + 1} / 3</p>
              </div>
              <button
                type="button"
                aria-label="Đóng biểu mẫu nhận phòng"
                onClick={() => setIsCheckInModalOpen(false)}
                className="rounded-full p-1.5 text-slate-500 hover:bg-slate-50"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={event => {
              if (checkInStep < 2) { event.preventDefault(); setCheckInStep(step => step + 1); }
              else handlePerformCheckIn(event);
            }} className="mt-5 space-y-4">
              {checkInStep === 0 && <div className="grid gap-3 sm:grid-cols-2">
                <div>
                  <label htmlFor="check-in-ciRoom" className="text-xs font-bold text-slate-900">Chọn phòng bàn giao *</label>
                  <select id="check-in-ciRoom"
                    value={ciRoom}
                    onChange={(e) => setCiRoom(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
                  >
                    <option value="103">Phòng 103 (Trống - 60m²)</option>
                    <option value="203">Phòng 203 (Trống - 60m²)</option>
                    <option value="302">Phòng 302 (Trống - 75m²)</option>
                  </select>
                </div>
                <div>
                  <label htmlFor="check-in-ciDate" className="text-xs font-bold text-slate-900">Ngày nhận phòng</label>
                  <input id="check-in-ciDate"
                    type="date"
                    value={ciDate}
                    onChange={(e) => setCiDate(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
                  />
                </div>
              </div>}
              {checkInStep === 1 && <div className="grid gap-3 sm:grid-cols-2">
                <div>
                  <label htmlFor="check-in-ciName" className="text-xs font-bold text-slate-900">Tên cư dân *</label>
                  <input id="check-in-ciName"
                    type="text"
                    required
                    value={ciName}
                    onChange={(e) => setCiName(e.target.value)}
                    placeholder="VD: Hoàng Tuấn Anh"
                    className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
                  />
                </div>
                <div>
                  <label htmlFor="check-in-ciPhone" className="text-xs font-bold text-slate-900">Số điện thoại *</label>
                  <input id="check-in-ciPhone"
                    type="tel"
                    required
                    value={ciPhone}
                    onChange={(e) => setCiPhone(e.target.value)}
                    placeholder="VD: 0905123999"
                    className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
                  />
                </div>
              </div>}
              {checkInStep === 2 && <>
              {/* Meter readings */}
              <div className="rounded-2xl border border-emerald-200 bg-brand-50 p-4">
                <h4 className="text-xs font-bold uppercase tracking-wider text-brand-700">
                  Chốt chỉ số đồng hồ ban đầu
                </h4>
                <div className="mt-3 grid gap-3 sm:grid-cols-2">
                  <div>
                    <label htmlFor="check-in-ciElecMeter" className="text-xs font-bold text-slate-900">Chỉ số điện (kWh) *</label>
                    <input id="check-in-ciElecMeter"
                      type="number"
                      required
                      value={ciElecMeter}
                      onChange={(e) => setCiElecMeter(Number(e.target.value))}
                      className="mt-1 w-full rounded-xl border border-slate-300 bg-white p-2.5 text-xs font-mono font-bold text-slate-900 focus:border-brand-600 focus:outline-none"
                    />
                  </div>
                  <div>
                    <label htmlFor="check-in-ciWaterMeter" className="text-xs font-bold text-slate-900">Chỉ số nước (m³) *</label>
                    <input id="check-in-ciWaterMeter"
                      type="number"
                      required
                      value={ciWaterMeter}
                      onChange={(e) => setCiWaterMeter(Number(e.target.value))}
                      className="mt-1 w-full rounded-xl border border-slate-300 bg-white p-2.5 text-xs font-mono font-bold text-slate-900 focus:border-brand-600 focus:outline-none"
                    />
                  </div>
                </div>
              </div>

              {/* Keys & accessories */}
              <div className="grid gap-3 sm:grid-cols-3">
                <div>
                  <label htmlFor="check-in-ciKeys" className="text-xs font-bold text-slate-900">Số chìa khóa cơ</label>
                  <input id="check-in-ciKeys"
                    type="number"
                    value={ciKeys}
                    onChange={(e) => setCiKeys(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
                  />
                </div>
                <div>
                  <label htmlFor="check-in-ciCards" className="text-xs font-bold text-slate-900">Số thẻ từ thang máy</label>
                  <input id="check-in-ciCards"
                    type="number"
                    value={ciCards}
                    onChange={(e) => setCiCards(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
                  />
                </div>
                <div className="flex items-center pt-5">
                  <label className="flex items-center gap-2 cursor-pointer text-xs font-bold text-slate-900">
                    <input
                      type="checkbox"
                      checked={ciAcRemote}
                      onChange={(e) => setCiAcRemote(e.target.checked)}
                      className="h-4 w-4 rounded text-brand-600 focus:ring-brand-600"
                    />
                    Remote Điều hòa
                  </label>
                </div>
              </div>

              <div>
                <label htmlFor="check-in-ciNote" className="text-xs font-bold text-slate-900">Ghi chú tình trạng phòng</label>
                <textarea id="check-in-ciNote"
                  rows={2}
                  value={ciNote}
                  onChange={(e) => setCiNote(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
                />
              </div>

              </>}
              <div className="flex flex-wrap justify-end gap-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => checkInStep ? setCheckInStep(step => step - 1) : setIsCheckInModalOpen(false)}
                  className="rounded-xl border border-slate-300 px-4 py-2.5 text-xs font-bold text-slate-900 hover:bg-slate-50"
                >
                  {checkInStep ? "Quay lại" : "Hủy"}
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-brand-600 px-5 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-brand-700"
                >
                  {["Tiếp tục chọn người ở", "Tiếp tục bàn giao", "Hoàn tất nhận phòng"][checkInStep]}
                </button>
              </div>
            </form>
          </section>
          <aside className="rounded-2xl border border-sky-200 bg-sky-50 p-5">
            <p className="text-xs font-semibold text-brand-700">Thông tin bàn giao</p>
            <h2 className="mt-2 text-xl font-semibold">Phòng {ciRoom}</h2>
            <DetailList rows={[["Ngày nhận", ciDate || "Chưa chọn"], ["Người ở", ciName || "Chưa nhập"], ["Điện thoại", ciPhone || "Chưa nhập"]]} />
            <p className="text-xs text-slate-600">Biên bản nhập ở đây chỉ được giữ trong phiên đang mở.</p>
          </aside>
        </div>
      )}

      {/* Check-Out & Deposit Settlement Modal */}
      {checkOutTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-lg rounded-3xl border border-slate-200 bg-white p-6 shadow-2xl animate-fade-in">
            <div className="flex items-start justify-between border-b border-slate-200 pb-4">
              <div>
                <h3 className="text-lg font-bold text-slate-900">
                  Thủ tục Trả phòng & Quyết toán Cọc
                </h3>
                <p className="text-xs text-slate-500">
                  Phòng {checkOutTarget.roomCode} • Cư dân: {checkOutTarget.residentName}
                </p>
              </div>
              <button
                type="button"
                onClick={() => setCheckOutTarget(null)}
                className="rounded-full p-1.5 text-slate-500 hover:bg-slate-50"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handlePerformCheckOut} className="mt-4 space-y-4">
              <p className="text-xs text-slate-600">Biên bản trả phòng chỉ được giữ trong phiên đang mở.</p>
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs font-bold text-slate-900">Chỉ số điện chốt cuối (kWh) *</label>
                  <input
                    type="number"
                    required
                    value={coFinalElec}
                    onChange={(e) => setCoFinalElec(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs font-mono font-bold text-slate-900 focus:border-brand-600 focus:outline-none"
                  />
                  <span className="text-[10px] text-slate-500">
                    Đầu kỳ: {checkOutTarget.checklist?.meterElectricityInitial || 0} kWh
                  </span>
                </div>

                <div>
                  <label className="text-xs font-bold text-slate-900">Chỉ số nước chốt cuối (m³) *</label>
                  <input
                    type="number"
                    required
                    value={coFinalWater}
                    onChange={(e) => setCoFinalWater(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs font-mono font-bold text-slate-900 focus:border-brand-600 focus:outline-none"
                  />
                  <span className="text-[10px] text-slate-500">
                    Đầu kỳ: {checkOutTarget.checklist?.meterWaterInitial || 0} m³
                  </span>
                </div>
              </div>

              <div>
                <label className="text-xs font-bold text-slate-900">Khấu trừ hư hỏng / vệ sinh (VNĐ)</label>
                <input
                  type="number"
                  value={coDeduction}
                  onChange={(e) => setCoDeduction(Number(e.target.value))}
                  placeholder="0"
                  className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-slate-900">Lý do khấu trừ (nếu có)</label>
                <input
                  type="text"
                  value={coDeductionReason}
                  onChange={(e) => setCoDeductionReason(e.target.value)}
                  placeholder="VD: Phí sơn vá tường, vệ sinh nệm sofa"
                  className="mt-1 w-full rounded-xl border border-slate-300 p-2.5 text-xs text-slate-900 focus:border-brand-600 focus:outline-none"
                />
              </div>

              <div className="rounded-2xl border border-purple-200 bg-purple-50/70 p-4">
                <div className="text-xs font-bold text-purple-900">Xác nhận hoàn trả tiền cọc</div>
                <div className="mt-1 text-xs text-purple-700">
                  Sau khi trừ chi phí sửa chữa và chốt số điện nước, hệ thống sẽ giải tỏa trạng thái phòng về <b>BẢO TRÌ/TRỐNG</b>.
                </div>
              </div>

              <div className="flex justify-end gap-3 pt-3 border-t border-slate-200">
                <button
                  type="button"
                  onClick={() => setCheckOutTarget(null)}
                  className="rounded-xl border border-slate-300 px-4 py-2.5 text-xs font-bold text-slate-900 hover:bg-slate-50"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-purple-600 px-5 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-purple-700"
                >
                  Xác nhận Trả phòng & Hoàn cọc
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
