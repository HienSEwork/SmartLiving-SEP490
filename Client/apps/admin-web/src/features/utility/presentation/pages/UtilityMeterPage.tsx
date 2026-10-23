import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { MeterReadingItem } from "../../domain/entities/utility";
import { fetchMeterReadings } from "../../data/datasources/utilityApi";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

export function UtilityMeterPage() {
  const [readings, setReadings] = useState<MeterReadingItem[]>([]);
  const readingPage = usePagination(readings, 20);
  const [loading, setLoading] = useState(true);
  const [selectedPeriod, setSelectedPeriod] = useState("2026-10");
  const [selectedProperty, setSelectedProperty] = useState("Nhà trọ Hải Châu Đà Nẵng");
  const [isRecordModalOpen, setIsRecordModalOpen] = useState(false);

  // Edit / Input state for quick modal
  const [targetRoom, setTargetRoom] = useState("103");
  const [targetElec, setTargetElec] = useState(1450);
  const [targetWater, setTargetWater] = useState(55);

  useEffect(() => {
    fetchMeterReadings().then((data) => {
      setReadings(data);
      setLoading(false);
    });
  }, []);

  const totalElecKwh = readings.reduce((sum, r) => sum + r.consumptionElectricity, 0);
  const totalElecCost = readings.reduce((sum, r) => sum + r.electricityCost, 0);
  const totalWaterM3 = readings.reduce((sum, r) => sum + r.consumptionWater, 0);
  const totalWaterCost = readings.reduce((sum, r) => sum + r.waterCost, 0);
  const anomalies = readings.filter((r) => r.anomalyDetected);

  const handleSaveReading = (e: React.FormEvent) => {
    e.preventDefault();
    const ELEC_RATE = 3500;
    const WATER_RATE = 15000;

    const newReading: MeterReadingItem = {
      id: `mr-${Date.now()}`,
      roomId: `r-${targetRoom}`,
      roomCode: targetRoom,
      residentName: "Cư dân phòng " + targetRoom,
      periodMonth: selectedPeriod,
      previousElectricity: 1300,
      currentElectricity: targetElec,
      consumptionElectricity: Math.max(0, targetElec - 1300),
      electricityCost: Math.max(0, targetElec - 1300) * ELEC_RATE,
      previousWater: 45,
      currentWater: targetWater,
      consumptionWater: Math.max(0, targetWater - 45),
      waterCost: Math.max(0, targetWater - 45) * WATER_RATE,
      isBilled: false,
      anomalyDetected: targetElec - 1300 > 300,
      anomalyReason: targetElec - 1300 > 300 ? "Tiêu thụ điện vượt ngưỡng cảnh báo 300kWh" : undefined,
      recordedAt: new Date().toISOString().split("T")[0],
    };

    setReadings([newReading, ...readings]);
    setIsRecordModalOpen(false);
  };

  return (
    <div className="space-y-6">
      {/* Top Banner */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Điện nước & Năng lượng</span>
            <span>•</span>
            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[#126B57]">FE-07 / FE-08</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Ghi Chỉ số Đồng hồ Điện & Nước
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Chốt chỉ số công tơ điện (kWh) và đồng hồ nước (m³) định kỳ hàng tháng, tự động tính toán điện năng tiêu thụ.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            to="/billing"
            className="inline-flex items-center gap-2 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
          >
            <svg className="h-4 w-4 text-[#126B57]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 14l6-6m-5.5.5h.01m4.99 5h.01M19 21V5a2 2 0 00-2-2H7a2 2 0 00-2 2v16l4-2 4 2 4-2 4 2z" />
            </svg>
            Lập Hóa đơn (FE-09)
          </Link>
          <button
            type="button"
            onClick={() => setIsRecordModalOpen(true)}
            className="inline-flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            </svg>
            Ghi chỉ số mới
          </button>
        </div>
      </div>

      {/* Anomaly AI Alert Banner */}
      {anomalies.length > 0 && (
        <div className="flex items-center justify-between rounded-2xl border border-amber-200 bg-amber-50/80 p-4">
          <div className="flex items-center gap-3">
            <div className="flex h-10 w-10 items-center justify-center rounded-xl bg-amber-500 text-white">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
              </svg>
            </div>
            <div>
              <div className="text-xs font-bold text-amber-900">
                AI Cảnh báo Tiêu thụ Năng lượng Bất thường ({anomalies.length} phòng)
              </div>
              <p className="text-xs text-amber-700">
                {anomalies.map((a) => `Phòng ${a.roomCode}: ${a.anomalyReason}`).join(" | ")}
              </p>
            </div>
          </div>
          <Link
            to="/ai"
            className="rounded-xl bg-white px-3 py-1.5 text-xs font-bold text-amber-900 border border-amber-200 hover:bg-amber-100"
          >
            Chi tiết AI Chẩn đoán →
          </Link>
        </div>
      )}

      {/* KPI Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tổng điện tiêu thụ</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-amber-50 text-amber-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 10V3L4 14h7v7l9-11h-7z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-[#102A43]">{totalElecKwh.toLocaleString()} kWh</div>
          <div className="mt-1 text-xs text-[#60758A]">
            Ước tính: <b className="text-amber-700">{totalElecCost.toLocaleString()} đ</b> (3.500đ/kWh)
          </div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tổng nước tiêu thụ</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M20 7l-8-4-8 4m16 0l-8 4m8-4v10l-8 4m0-10L4 7m8 4v10M4 7v10l8 4" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-[#102A43]">{totalWaterM3} m³</div>
          <div className="mt-1 text-xs text-[#60758A]">
            Ước tính: <b className="text-blue-700">{totalWaterCost.toLocaleString()} đ</b> (15.000đ/m³)
          </div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tiến độ chốt số</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#126B57]">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-[#126B57]">{readings.length} / {readings.length} phòng</div>
          <div className="mt-1 text-xs text-[#60758A]">100% phòng có chỉ số kỳ này</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tổng tiền tiện ích kỳ này</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-purple-50 text-purple-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8c-1.657 0-3 .895-3 2s1.343 2 3 2 3 .895 3 2-1.343 2-3 2m0-8c1.11 0 2.08.402 2.599 1M12 8V7m0 1v8m0 0v1m0-1c-1.11 0-2.08-.402-2.599-1M21 12a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-purple-700">
            {(totalElecCost + totalWaterCost).toLocaleString()} đ
          </div>
          <div className="mt-1 text-xs text-[#60758A]">Sẵn sàng chuyển sang hóa đơn</div>
        </div>
      </div>

      {/* Period & Filter Selector */}
      <div className="flex flex-col gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-center gap-3">
          <div>
            <label className="text-[11px] font-bold uppercase tracking-wider text-[#60758A]">Kỳ ghi chỉ số</label>
            <select
              value={selectedPeriod}
              onChange={(e) => setSelectedPeriod(e.target.value)}
              className="mt-1 block rounded-xl border border-[#D5E5DD] py-2 px-3 text-xs font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
            >
              <option value="2026-10">Tháng 10 / 2026 (Kỳ hiện tại)</option>
              <option value="2026-09">Tháng 09 / 2026</option>
              <option value="2026-08">Tháng 08 / 2026</option>
            </select>
          </div>

          <div>
            <label className="text-[11px] font-bold uppercase tracking-wider text-[#60758A]">Tòa nhà</label>
            <select
              value={selectedProperty}
              onChange={(e) => setSelectedProperty(e.target.value)}
              className="mt-1 block rounded-xl border border-[#D5E5DD] py-2 px-3 text-xs font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
            >
              <option value="Nhà trọ Hải Châu Đà Nẵng">Nhà trọ Hải Châu Đà Nẵng (10 phòng)</option>
              <option value="Nhà trọ Bình Thạnh Sài Gòn">Nhà trọ Bình Thạnh Sài Gòn (12 phòng)</option>
            </select>
          </div>
        </div>

        <div className="flex items-center gap-2">
          <Link
            to="/billing"
            className="rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-[#15a26a]"
          >
            Khóa sổ & Lập Hóa đơn Hàng loạt →
          </Link>
        </div>
      </div>

      {/* Meter Readings Table */}
      <div className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-sm">
        {loading ? (
          <div className="p-8 text-center text-sm text-[#60758A]">Đang tải dữ liệu chỉ số...</div>
        ) : (
          <>
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-[11px] font-bold uppercase tracking-wider text-[#60758A]">
                  <th className="py-3.5 px-4">Phòng & Cư dân</th>
                  <th className="py-3.5 px-4">⚡ Số điện cũ → mới</th>
                  <th className="py-3.5 px-4">Tiêu thụ điện (kWh)</th>
                  <th className="py-3.5 px-4">💧 Số nước cũ → mới</th>
                  <th className="py-3.5 px-4">Tiêu thụ nước (m³)</th>
                  <th className="py-3.5 px-4">Tổng tiền tiện ích</th>
                  <th className="py-3.5 px-4">Tình trạng</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#E1E9E6]">
                {readingPage.items.map((r) => (
                  <tr key={r.id} className="transition-colors hover:bg-[#F4F8F6]/60">
                    <td className="py-3 px-4">
                      <div className="flex items-center gap-2">
                        <span className="font-bold text-[#102A43]">Phòng {r.roomCode}</span>
                        {r.anomalyDetected && (
                          <span className="rounded bg-amber-100 px-1.5 py-0.5 text-[10px] font-bold text-amber-800">
                            Cảnh báo
                          </span>
                        )}
                      </div>
                      <div className="text-[11px] text-[#60758A]">{r.residentName}</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-mono text-xs">
                        <span className="text-[#60758A]">{r.previousElectricity}</span>
                        <span className="mx-1 text-slate-400">→</span>
                        <span className="font-bold text-[#102A43]">{r.currentElectricity}</span>
                      </div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-mono font-bold text-amber-700">{r.consumptionElectricity} kWh</div>
                      <div className="text-[11px] text-[#60758A]">{r.electricityCost.toLocaleString()} đ</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-mono text-xs">
                        <span className="text-[#60758A]">{r.previousWater}</span>
                        <span className="mx-1 text-slate-400">→</span>
                        <span className="font-bold text-[#102A43]">{r.currentWater}</span>
                      </div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-mono font-bold text-blue-700">{r.consumptionWater} m³</div>
                      <div className="text-[11px] text-[#60758A]">{r.waterCost.toLocaleString()} đ</div>
                    </td>

                    <td className="py-3 px-4">
                      <div className="font-bold text-[#102A43]">
                        {(r.electricityCost + r.waterCost).toLocaleString()} đ
                      </div>
                    </td>

                    <td className="py-3 px-4">
                      {r.isBilled ? (
                        <span className="inline-flex rounded-md bg-slate-100 px-2 py-0.5 text-[11px] font-semibold text-slate-700">
                          Đã lập HĐ
                        </span>
                      ) : (
                        <span className="inline-flex rounded-md bg-[#DDF5EA] px-2 py-0.5 text-[11px] font-bold text-[#126B57]">
                          Đã chốt số
                        </span>
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination state={readingPage} unit="chỉ số" />
          </>
        )}
      </div>

      {/* Quick Record Modal */}
      {isRecordModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in">
            <h3 className="text-lg font-bold text-[#102A43]">Ghi chỉ số Điện & Nước</h3>
            <p className="mt-1 text-xs text-[#60758A]">Kỳ {selectedPeriod} • {selectedProperty}</p>

            <form onSubmit={handleSaveReading} className="mt-4 space-y-4">
              <div>
                <label className="text-xs font-bold text-[#102A43]">Chọn phòng</label>
                <select
                  value={targetRoom}
                  onChange={(e) => setTargetRoom(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                >
                  <option value="103">Phòng 103 (Trước đó: Điện 1300, Nước 45)</option>
                  <option value="203">Phòng 203 (Trước đó: Điện 1800, Nước 60)</option>
                  <option value="302">Phòng 302 (Trước đó: Điện 2200, Nước 80)</option>
                </select>
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Chỉ số Điện mới (kWh) *</label>
                <input
                  type="number"
                  required
                  value={targetElec}
                  onChange={(e) => setTargetElec(Number(e.target.value))}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs font-mono font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Chỉ số Nước mới (m³) *</label>
                <input
                  type="number"
                  required
                  value={targetWater}
                  onChange={(e) => setTargetWater(Number(e.target.value))}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs font-mono font-bold text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="flex justify-end gap-3 pt-3 border-t border-[#E1E9E6]">
                <button
                  type="button"
                  onClick={() => setIsRecordModalOpen(false)}
                  className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
                >
                  Lưu chỉ số
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
