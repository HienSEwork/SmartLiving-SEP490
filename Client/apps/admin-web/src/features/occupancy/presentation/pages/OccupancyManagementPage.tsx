import { useEffect, useState } from "react";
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
      miniHouseName: "Nhà trọ Hải Châu Đà Nẵng",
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
                roomConditionNote: `${o.checklist.roomConditionNote} | Trả phòng: Điện cuối ${coFinalElec}, Nước cuối ${coFinalWater}. Trừ cọc: ${coDeduction.toLocaleString()}đ (${coDeductionReason || "Không"}).`,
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
      {/* Top Banner */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Quản lý Bàn giao & Lưu trú</span>
            <span>•</span>
            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[#126B57]">FE-06</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Nghiệp vụ Nhận phòng & Trả phòng
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Kiểm soát biên bản bàn giao chìa khóa, chốt chỉ số công tơ điện/nước ban đầu và thủ tục thanh lý hoàn cọc.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            to="/rooms"
            className="inline-flex items-center gap-2 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
          >
            <svg className="h-4 w-4 text-[#126B57]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16m14 0h2m-2 0h-5m-9 0H3m2 0h5M9 7h1m-1 4h1m4-4h1m-1 4h1m-5 10v-5a1 1 0 011-1h2a1 1 0 011 1v5m-4 0h4" />
            </svg>
            Sơ đồ Phòng (FE-04)
          </Link>
          <button
            type="button"
            onClick={() => setIsCheckInModalOpen(true)}
            className="inline-flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
            </svg>
            Nhận phòng mới
          </button>
        </div>
      </div>

      {/* KPI Statistic Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Đang lưu trú</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#126B57]">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M3 12l2-2m0 0l7-7 7 7M5 10v10a1 1 0 001 1h3m10-11l2 2m-2-2v10a1 1 0 01-1 1h-3m-6 0a1 1 0 001-1v-4a1 1 0 011-1h2a1 1 0 011 1v4a1 1 0 001 1m-6 0h6" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-[#102A43]">{activeRecords.length} phòng</div>
          <div className="mt-1 text-xs text-[#60758A]">Có cư dân đang ở thực tế</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Biên bản bàn giao</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12h6m-6 4h6m2 5H7a2 2 0 01-2-2V5a2 2 0 012-2h5.586a1 1 0 01.707.293l5.414 5.414a1 1 0 01.293.707V19a2 2 0 01-2 2z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-blue-700">100%</div>
          <div className="mt-1 text-xs text-[#60758A]">Đầy đủ số điện/nước đầu kỳ</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Đã thanh lý & hoàn cọc</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-purple-50 text-purple-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-purple-700">{completedRecords.length} hồ sơ</div>
          <div className="mt-1 text-xs text-[#60758A]">Trả phòng, quyết toán minh bạch</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tỷ lệ đại diện phòng</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-amber-50 text-amber-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M16 7a4 4 0 11-8 0 4 4 0 018 0zM12 14a7 7 0 00-7 7h14a7 7 0 00-7-7z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-amber-700">100%</div>
          <div className="mt-1 text-xs text-[#60758A]">Mỗi phòng có 1 người đại diện</div>
        </div>
      </div>

      {/* Navigation Tabs & Search */}
      <div className="flex flex-col gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm sm:flex-row sm:items-center sm:justify-between">
        <div className="flex items-center gap-2">
          <button
            type="button"
            onClick={() => setActiveTab("ACTIVE")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              activeTab === "ACTIVE"
                ? "bg-[#18B878] text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Đang lưu trú ({activeRecords.length})
          </button>
          <button
            type="button"
            onClick={() => setActiveTab("COMPLETED")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              activeTab === "COMPLETED"
                ? "bg-[#18B878] text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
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
            className="w-full rounded-xl border border-[#D5E5DD] py-2 pl-9 pr-3 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
          />
          <svg className="absolute left-3 top-2.5 h-4 w-4 text-[#8C9BA8]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
        </div>
      </div>

      {/* Records Table */}
      <div className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-sm">
        {loading ? (
          <div className="p-8 text-center text-sm text-[#60758A]">Đang tải dữ liệu lưu trú...</div>
        ) : displayedRecords.length === 0 ? (
          <div className="p-12 text-center">
            <p className="text-sm font-semibold text-[#102A43]">Không có biên bản nào</p>
            <p className="mt-1 text-xs text-[#60758A]">Chưa có dữ liệu cho mục này hoặc bộ lọc không khớp.</p>
          </div>
        ) : (
          <>
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-[11px] font-bold uppercase tracking-wider text-[#60758A]">
                  <th className="py-3.5 px-4">Phòng & Tòa nhà</th>
                  <th className="py-3.5 px-4">Người lưu trú / Đại diện</th>
                  <th className="py-3.5 px-4">Ngày nhận phòng</th>
                  {activeTab === "COMPLETED" && <th className="py-3.5 px-4">Ngày trả phòng</th>}
                  <th className="py-3.5 px-4">Biên bản bàn giao</th>
                  <th className="py-3.5 px-4">Trạng thái</th>
                  <th className="py-3.5 px-4 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#E1E9E6]">
                {recordPage.items.map((r) => (
                  <tr key={r.id} className="transition-colors hover:bg-[#F4F8F6]/60">
                    <td className="py-3 px-4">
                      <div className="font-bold text-[#102A43]">Phòng {r.roomCode}</div>
                      <div className="text-[11px] text-[#60758A]">{r.miniHouseName}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="flex items-center gap-1.5 font-bold text-[#102A43]">
                        <span>{r.residentName}</span>
                        {r.isRepresentative && (
                          <span className="rounded bg-[#DDF5EA] px-1.5 py-0.5 text-[10px] font-bold text-[#126B57]">
                            Đại diện
                          </span>
                        )}
                      </div>
                      <div className="text-[11px] text-[#60758A]">SĐT: {r.residentPhone}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-semibold text-[#102A43]">{r.checkInDate}</div>
                      <div className="text-[11px] text-emerald-600 font-medium">Bàn giao hợp lệ</div>
                    </td>

                    {activeTab === "COMPLETED" && (
                      <td className="py-3 px-4">
                        <div className="font-semibold text-[#102A43]">{r.checkOutDate || "Đã thanh lý"}</div>
                        <div className="text-[11px] text-purple-600 font-medium">Đã thanh toán cọc</div>
                      </td>
                    )}

                    <td className="py-3 px-4">
                      {r.checklist ? (
                        <div className="space-y-0.5 text-[11px]">
                          <div className="text-[#102A43]">
                            ⚡ Điện đầu: <span className="font-mono font-bold">{r.checklist.meterElectricityInitial} kWh</span>
                          </div>
                          <div className="text-[#102A43]">
                            💧 Nước đầu: <span className="font-mono font-bold">{r.checklist.meterWaterInitial} m³</span>
                          </div>
                          <div className="text-[#60758A]">
                            🔑 {r.checklist.keysDelivered} Chìa cơ • 🪪 {r.checklist.smartCardsDelivered} Thẻ từ
                          </div>
                        </div>
                      ) : (
                        <span className="text-[#8C9BA8]">Chưa cập nhật biên bản</span>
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
                          className="rounded-lg border border-[#D5E5DD] bg-white px-2.5 py-1.5 text-[11px] font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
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
          <div className="w-full max-w-lg rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in">
            <div className="flex items-start justify-between border-b border-[#E1E9E6] pb-4">
              <div>
                <h3 className="text-lg font-bold text-[#102A43]">Biên bản Bàn giao Phòng {selectedRecordForDetail.roomCode}</h3>
                <p className="text-xs text-[#60758A]">{selectedRecordForDetail.miniHouseName}</p>
              </div>
              <button
                type="button"
                onClick={() => setSelectedRecordForDetail(null)}
                className="rounded-full p-1.5 text-[#60758A] hover:bg-[#F4F8F6]"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <div className="mt-4 space-y-3 text-xs">
              <div className="grid grid-cols-2 gap-3">
                <div className="rounded-xl bg-[#F8FAF9] p-3 border border-[#E1E9E6]">
                  <span className="text-[11px] font-bold uppercase text-[#60758A]">Cư dân đại diện</span>
                  <p className="mt-1 font-bold text-[#102A43]">{selectedRecordForDetail.residentName}</p>
                  <p className="text-[#60758A]">{selectedRecordForDetail.residentPhone}</p>
                </div>
                <div className="rounded-xl bg-[#F8FAF9] p-3 border border-[#E1E9E6]">
                  <span className="text-[11px] font-bold uppercase text-[#60758A]">Ngày nhận phòng</span>
                  <p className="mt-1 font-bold text-[#102A43]">{selectedRecordForDetail.checkInDate}</p>
                  <p className="text-emerald-600 font-semibold">Tình trạng: {selectedRecordForDetail.status}</p>
                </div>
              </div>

              {selectedRecordForDetail.checklist && (
                <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4 space-y-2">
                  <div className="text-xs font-bold uppercase tracking-wider text-[#126B57]">
                    Danh mục thiết bị & Công tơ đã chốt
                  </div>
                  <div className="grid grid-cols-2 gap-2 text-xs">
                    <div className="flex justify-between py-1 border-b border-slate-100">
                      <span className="text-[#60758A]">Chỉ số điện ban đầu:</span>
                      <span className="font-mono font-bold text-[#102A43]">
                        {selectedRecordForDetail.checklist.meterElectricityInitial} kWh
                      </span>
                    </div>
                    <div className="flex justify-between py-1 border-b border-slate-100">
                      <span className="text-[#60758A]">Chỉ số nước ban đầu:</span>
                      <span className="font-mono font-bold text-[#102A43]">
                        {selectedRecordForDetail.checklist.meterWaterInitial} m³
                      </span>
                    </div>
                    <div className="flex justify-between py-1 border-b border-slate-100">
                      <span className="text-[#60758A]">Số chìa khóa cơ:</span>
                      <span className="font-bold text-[#102A43]">
                        {selectedRecordForDetail.checklist.keysDelivered} chìa
                      </span>
                    </div>
                    <div className="flex justify-between py-1 border-b border-slate-100">
                      <span className="text-[#60758A]">Thẻ từ thang máy:</span>
                      <span className="font-bold text-[#102A43]">
                        {selectedRecordForDetail.checklist.smartCardsDelivered} thẻ
                      </span>
                    </div>
                  </div>

                  <div className="mt-2 rounded-xl bg-[#F4F8F6] p-3 text-[11px]">
                    <span className="font-bold text-[#102A43]">Ghi chú tình trạng: </span>
                    <span className="text-[#60758A]">{selectedRecordForDetail.checklist.roomConditionNote}</span>
                  </div>
                </div>
              )}
            </div>

            <div className="mt-5 flex justify-end">
              <button
                type="button"
                onClick={() => setSelectedRecordForDetail(null)}
                className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
              >
                Đã hiểu
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Check-In Modal */}
      {isCheckInModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-xl rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in max-h-[90vh] overflow-y-auto">
            <div className="flex items-start justify-between border-b border-[#E1E9E6] pb-4">
              <div>
                <h3 className="text-lg font-bold text-[#102A43]">Nhận phòng & bàn giao</h3>
                <p className="text-xs text-[#60758A]">Chốt chỉ số điện nước ban đầu và lập biên bản giao nhận</p>
              </div>
              <button
                type="button"
                onClick={() => setIsCheckInModalOpen(false)}
                className="rounded-full p-1.5 text-[#60758A] hover:bg-[#F4F8F6]"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handlePerformCheckIn} className="mt-4 space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Tên cư dân *</label>
                  <input
                    type="text"
                    required
                    value={ciName}
                    onChange={(e) => setCiName(e.target.value)}
                    placeholder="VD: Hoàng Tuấn Anh"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số điện thoại *</label>
                  <input
                    type="tel"
                    required
                    value={ciPhone}
                    onChange={(e) => setCiPhone(e.target.value)}
                    placeholder="VD: 0905123999"
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Chọn phòng bàn giao *</label>
                  <select
                    value={ciRoom}
                    onChange={(e) => setCiRoom(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  >
                    <option value="103">Phòng 103 (Trống - 60m²)</option>
                    <option value="203">Phòng 203 (Trống - 60m²)</option>
                    <option value="302">Phòng 302 (Trống - 75m²)</option>
                  </select>
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Ngày nhận phòng</label>
                  <input
                    type="date"
                    value={ciDate}
                    onChange={(e) => setCiDate(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              {/* Meter readings */}
              <div className="rounded-2xl border border-emerald-200 bg-[#EEF7F2] p-4">
                <h4 className="text-xs font-bold uppercase tracking-wider text-[#126B57]">
                  Chốt chỉ số đồng hồ ban đầu
                </h4>
                <div className="mt-3 grid grid-cols-2 gap-3">
                  <div>
                    <label className="text-xs font-bold text-[#102A43]">Chỉ số điện (kWh) *</label>
                    <input
                      type="number"
                      required
                      value={ciElecMeter}
                      onChange={(e) => setCiElecMeter(Number(e.target.value))}
                      className="mt-1 w-full rounded-xl border border-[#D5E5DD] bg-white p-2.5 text-xs font-mono font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                    />
                  </div>
                  <div>
                    <label className="text-xs font-bold text-[#102A43]">Chỉ số nước (m³) *</label>
                    <input
                      type="number"
                      required
                      value={ciWaterMeter}
                      onChange={(e) => setCiWaterMeter(Number(e.target.value))}
                      className="mt-1 w-full rounded-xl border border-[#D5E5DD] bg-white p-2.5 text-xs font-mono font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                    />
                  </div>
                </div>
              </div>

              {/* Keys & accessories */}
              <div className="grid grid-cols-3 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số chìa khóa cơ</label>
                  <input
                    type="number"
                    value={ciKeys}
                    onChange={(e) => setCiKeys(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số thẻ từ thang máy</label>
                  <input
                    type="number"
                    value={ciCards}
                    onChange={(e) => setCiCards(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
                <div className="flex items-center pt-5">
                  <label className="flex items-center gap-2 cursor-pointer text-xs font-bold text-[#102A43]">
                    <input
                      type="checkbox"
                      checked={ciAcRemote}
                      onChange={(e) => setCiAcRemote(e.target.checked)}
                      className="h-4 w-4 rounded text-[#18B878] focus:ring-[#18B878]"
                    />
                    Remote Điều hòa
                  </label>
                </div>
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Ghi chú tình trạng phòng</label>
                <textarea
                  rows={2}
                  value={ciNote}
                  onChange={(e) => setCiNote(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="flex justify-end gap-3 pt-3 border-t border-[#E1E9E6]">
                <button
                  type="button"
                  onClick={() => setIsCheckInModalOpen(false)}
                  className="rounded-xl border border-[#D5E5DD] px-4 py-2.5 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-[#15a26a]"
                >
                  Ký nhận & hoàn tất nhận phòng
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* Check-Out & Deposit Settlement Modal */}
      {checkOutTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-lg rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in">
            <div className="flex items-start justify-between border-b border-[#E1E9E6] pb-4">
              <div>
                <h3 className="text-lg font-bold text-[#102A43]">
                  Thủ tục Trả phòng & Quyết toán Cọc
                </h3>
                <p className="text-xs text-[#60758A]">
                  Phòng {checkOutTarget.roomCode} • Cư dân: {checkOutTarget.residentName}
                </p>
              </div>
              <button
                type="button"
                onClick={() => setCheckOutTarget(null)}
                className="rounded-full p-1.5 text-[#60758A] hover:bg-[#F4F8F6]"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handlePerformCheckOut} className="mt-4 space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Chỉ số điện chốt cuối (kWh) *</label>
                  <input
                    type="number"
                    required
                    value={coFinalElec}
                    onChange={(e) => setCoFinalElec(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs font-mono font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                  <span className="text-[10px] text-[#60758A]">
                    Đầu kỳ: {checkOutTarget.checklist?.meterElectricityInitial || 0} kWh
                  </span>
                </div>

                <div>
                  <label className="text-xs font-bold text-[#102A43]">Chỉ số nước chốt cuối (m³) *</label>
                  <input
                    type="number"
                    required
                    value={coFinalWater}
                    onChange={(e) => setCoFinalWater(Number(e.target.value))}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs font-mono font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                  <span className="text-[10px] text-[#60758A]">
                    Đầu kỳ: {checkOutTarget.checklist?.meterWaterInitial || 0} m³
                  </span>
                </div>
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Khấu trừ hư hỏng / vệ sinh (VNĐ)</label>
                <input
                  type="number"
                  value={coDeduction}
                  onChange={(e) => setCoDeduction(Number(e.target.value))}
                  placeholder="0"
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Lý do khấu trừ (nếu có)</label>
                <input
                  type="text"
                  value={coDeductionReason}
                  onChange={(e) => setCoDeductionReason(e.target.value)}
                  placeholder="VD: Phí sơn vá tường, vệ sinh nệm sofa"
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="rounded-2xl border border-purple-200 bg-purple-50/70 p-4">
                <div className="text-xs font-bold text-purple-900">Xác nhận hoàn trả tiền cọc</div>
                <div className="mt-1 text-xs text-purple-700">
                  Sau khi trừ chi phí sửa chữa và chốt số điện nước, hệ thống sẽ giải tỏa trạng thái phòng về <b>BẢO TRÌ/TRỐNG</b>.
                </div>
              </div>

              <div className="flex justify-end gap-3 pt-3 border-t border-[#E1E9E6]">
                <button
                  type="button"
                  onClick={() => setCheckOutTarget(null)}
                  className="rounded-xl border border-[#D5E5DD] px-4 py-2.5 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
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
