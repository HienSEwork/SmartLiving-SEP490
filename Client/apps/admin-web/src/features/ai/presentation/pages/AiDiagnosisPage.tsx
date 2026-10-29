import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { AiDiagnosisItem, AiTriageScenario } from "../../domain/entities/ai";
import { fetchAiDiagnoses, SAMPLE_SCENARIOS } from "../../data/datasources/aiApi";
import { Pagination, usePagination } from "../../../../shared/ui/Pagination";

export function AiDiagnosisPage() {
  const [logs, setLogs] = useState<AiDiagnosisItem[]>([]);
  const logPage = usePagination(logs, 10);
  const [loading, setLoading] = useState(true);
  const [selectedScenario, setSelectedScenario] = useState<AiTriageScenario>(SAMPLE_SCENARIOS[0]);
  const [customSymptom, setCustomSymptom] = useState("");
  const [isAnalyzing, setIsAnalyzing] = useState(false);
  const [currentResult, setCurrentResult] = useState<AiTriageScenario | null>(SAMPLE_SCENARIOS[0]);

  useEffect(() => {
    fetchAiDiagnoses().then((data) => {
      setLogs(data);
      setLoading(false);
    });
  }, []);

  const handleRunAnalysis = () => {
    setIsAnalyzing(true);
    setTimeout(() => {
      setIsAnalyzing(false);
      setCurrentResult(selectedScenario);
    }, 600);
  };

  return (
    <div className="space-y-6">
      {/* Top Banner */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Trí tuệ nhân tạo & IoT</span>
            <span>•</span>
            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[#126B57]">FE-21</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Trung tâm AI Chẩn đoán Sự cố & Tiết kiệm Năng lượng
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Hệ thống thị giác máy tính và mô hình LLM phân tích mã lỗi thiết bị, phát hiện rò rỉ điện nước và tự động gợi ý linh kiện thay thế.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            to="/maintenance"
            className="inline-flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
            </svg>
            Xem Phiếu Bảo trì (FE-10)
          </Link>
        </div>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tổng ca AI phân tích</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#126B57]">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 10V3L4 14h7v7l9-11h-7z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-[#102A43]">48 ca</div>
          <div className="mt-1 text-xs text-[#60758A]">Hỗ trợ kỹ thuật viên 24/7</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Độ chính xác chẩn đoán</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-blue-50 text-blue-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-blue-700">96.4%</div>
          <div className="mt-1 text-xs text-[#60758A]">Được kiểm chứng bởi kỹ sư trưởng</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Giảm thời gian xử lý (MTTR)</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-purple-50 text-purple-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-purple-700">- 45%</div>
          <div className="mt-1 text-xs text-[#60758A]">Mang đúng linh kiện ngay lần đầu</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Cảnh báo bất thường</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-amber-50 text-amber-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-amber-700">1 phòng</div>
          <div className="mt-1 text-xs text-[#60758A]">Phòng 201: Điện tăng vọt +85%</div>
        </div>
      </div>

      {/* Interactive AI Diagnostic Sandbox */}
      <div className="grid grid-cols-1 gap-6 lg:grid-cols-12">
        {/* Input Panel */}
        <div className="lg:col-span-5 rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-sm space-y-4">
          <div>
            <div className="flex items-center gap-2">
              <span className="flex h-6 w-6 items-center justify-center rounded-full bg-[#18B878] text-xs font-bold text-white">
                1
              </span>
              <h2 className="text-base font-bold text-[#102A43]">Chọn Tình huống Sự cố hoặc Nhập mô tả</h2>
            </div>
            <p className="mt-1 text-xs text-[#60758A]">
              Mô phỏng chẩn đoán thực tế trên các thiết bị trong nhà trọ
            </p>
          </div>

          <div className="space-y-2">
            <label className="text-xs font-bold text-[#102A43]">Kịch bản kiểm thử mẫu</label>
            <div className="space-y-2">
              {SAMPLE_SCENARIOS.map((sc) => (
                <button
                  key={sc.id}
                  type="button"
                  onClick={() => {
                    setSelectedScenario(sc);
                    setCurrentResult(sc);
                  }}
                  className={`w-full rounded-2xl border p-3 text-left transition-all ${
                    selectedScenario.id === sc.id
                      ? "border-[#18B878] bg-[#EEF7F2]"
                      : "border-[#E1E9E6] bg-white hover:bg-[#F8FAF9]"
                  }`}
                >
                  <div className="flex items-center justify-between">
                    <span className="font-bold text-xs text-[#102A43]">{sc.name}</span>
                    {sc.severity === "CRITICAL" ? (
                      <span className="rounded bg-rose-100 px-1.5 py-0.5 text-[10px] font-bold text-rose-800">
                        Nguy hiểm
                      </span>
                    ) : (
                      <span className="rounded bg-amber-100 px-1.5 py-0.5 text-[10px] font-bold text-amber-800">
                        Cảnh báo
                      </span>
                    )}
                  </div>
                  <div className="text-[11px] text-[#60758A] mt-1 line-clamp-1">{sc.equipment}</div>
                </button>
              ))}
            </div>
          </div>

          <div>
            <label className="text-xs font-bold text-[#102A43]">Triệu chứng ghi nhận</label>
            <p className="mt-1 rounded-xl bg-[#F8FAF9] p-3 text-xs text-[#102A43] border border-[#E1E9E6]">
              {selectedScenario.symptom}
            </p>
          </div>

          <button
            type="button"
            disabled={isAnalyzing}
            onClick={handleRunAnalysis}
            className="w-full flex items-center justify-center gap-2 rounded-xl bg-[#18B878] py-3 text-xs font-bold text-white shadow-sm hover:bg-[#15a26a] disabled:opacity-50"
          >
            {isAnalyzing ? (
              <>
                <svg className="h-4 w-4 animate-spin" viewBox="0 0 24 24" fill="none">
                  <circle className="opacity-25" cx="12" cy="12" r="10" stroke="currentColor" strokeWidth="4" />
                  <path className="opacity-75" fill="currentColor" d="M4 12a8 8 0 018-8v8H4z" />
                </svg>
                <span>AI đang phân tích sơ đồ & mã lỗi...</span>
              </>
            ) : (
              <>
                <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 10V3L4 14h7v7l9-11h-7z" />
                </svg>
                <span>Chạy Phân Tích AI Vision & Sơ đồ Vi Mạch</span>
              </>
            )}
          </button>
        </div>

        {/* AI Output Result Panel */}
        <div className="lg:col-span-7 rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-sm space-y-5">
          <div className="flex items-center justify-between border-b border-[#E1E9E6] pb-4">
            <div className="flex items-center gap-2">
              <span className="flex h-6 w-6 items-center justify-center rounded-full bg-[#126B57] text-xs font-bold text-white">
                2
              </span>
              <h2 className="text-base font-bold text-[#102A43]">Kết quả Chẩn đoán & Hướng dẫn Kỹ thuật</h2>
            </div>

            {currentResult && (
              <div className="flex items-center gap-2">
                <span className="text-xs text-[#60758A]">Độ tin cậy:</span>
                <span className="rounded-full bg-[#DDF5EA] px-2.5 py-1 text-xs font-extrabold text-[#126B57]">
                  {Math.round(currentResult.confidence * 100)}%
                </span>
              </div>
            )}
          </div>

          {currentResult ? (
            <div className="space-y-4">
              {/* Fault label banner */}
              <div className="rounded-2xl border border-emerald-200 bg-[#EEF7F2] p-4">
                <span className="text-[10px] font-bold uppercase tracking-wider text-[#126B57]">
                  KẾT LUẬN SỰ CỐ TỪ MÔ HÌNH AI
                </span>
                <h3 className="mt-1 text-base font-bold text-[#102A43]">{currentResult.faultLabel}</h3>
                <p className="mt-2 text-xs leading-relaxed text-[#60758A]">
                  <b>Nguyên nhân gốc rễ: </b>
                  {currentResult.rootCause}
                </p>
              </div>

              {/* Step-by-step guidance */}
              <div className="rounded-2xl border border-[#E1E9E6] bg-white p-4">
                <h4 className="text-xs font-bold uppercase tracking-wider text-[#102A43]">
                  Quy trình xử lý từng bước cho Kỹ thuật viên
                </h4>
                <div className="mt-2 space-y-1.5 text-xs text-[#102A43]">
                  {currentResult.guidance.split("\n").map((step, idx) => (
                    <div key={idx} className="flex items-start gap-2">
                      <span className="mt-0.5 flex h-4 w-4 shrink-0 items-center justify-center rounded-full bg-[#DDF5EA] text-[10px] font-bold text-[#126B57]">
                        ✓
                      </span>
                      <span>{step}</span>
                    </div>
                  ))}
                </div>
              </div>

              {/* Spare parts */}
              <div className="rounded-2xl border border-[#E1E9E6] bg-[#F8FAF9] p-4">
                <h4 className="text-xs font-bold uppercase tracking-wider text-[#60758A]">
                  Linh kiện & Vật tư đề xuất cần chuẩn bị
                </h4>
                <div className="mt-2 flex flex-wrap gap-2">
                  {currentResult.spareParts.map((part, idx) => (
                    <span
                      key={idx}
                      className="inline-flex items-center gap-1.5 rounded-xl border border-[#D5E5DD] bg-white px-3 py-1.5 text-xs font-semibold text-[#102A43] shadow-sm"
                    >
                      <svg className="h-3.5 w-3.5 text-[#18B878]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                        <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M5 13l4 4L19 7" />
                      </svg>
                      {part}
                    </span>
                  ))}
                </div>
              </div>

              <div className="flex justify-end pt-2">
                <Link
                  to="/maintenance"
                  className="rounded-xl bg-[#18B878] px-5 py-2.5 text-xs font-bold text-white shadow-sm hover:bg-[#15a26a]"
                >
                  Tạo Phiếu Điều Phối Kỹ Thuật Viên với Kết quả này →
                </Link>
              </div>
            </div>
          ) : (
            <div className="p-8 text-center text-sm text-[#60758A]">
              Vui lòng chọn kịch bản và nhấn nút phân tích.
            </div>
          )}
        </div>
      </div>

      {/* Historical AI Logs */}
      <div className="rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-sm">
        <h3 className="text-base font-bold text-[#102A43]">Nhật ký Phân tích AI gần đây</h3>
        <p className="text-xs text-[#60758A] mt-0.5">Lịch sử các lần chẩn đoán và tự động đề xuất phương án sửa chữa</p>

        <div className="mt-4 overflow-x-auto">
          <table className="w-full text-left border-collapse text-xs">
            <thead>
              <tr className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-[11px] font-bold uppercase text-[#60758A]">
                <th className="py-3 px-4">Thời gian</th>
                <th className="py-3 px-4">Phòng & Cư dân</th>
                <th className="py-3 px-4">Thiết bị</th>
                <th className="py-3 px-4">Kết luận chẩn đoán</th>
                <th className="py-3 px-4">Độ tin cậy</th>
                <th className="py-3 px-4">Vật tư gợi ý</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-[#E1E9E6]">
              {logPage.items.map((log) => (
                <tr key={log.id} className="transition-colors hover:bg-[#F4F8F6]/60">
                  <td className="py-3 px-4 text-[#60758A] font-mono">{log.createdAt}</td>
                  <td className="py-3 px-4">
                    <span className="font-bold text-[#102A43]">Phòng {log.roomCode}</span>
                    <div className="text-[10px] text-[#60758A]">{log.residentName}</div>
                  </td>
                  <td className="py-3 px-4 font-semibold text-[#102A43]">{log.equipmentType}</td>
                  <td className="py-3 px-4 text-[#102A43] font-medium">{log.faultLabel}</td>
                  <td className="py-3 px-4">
                    <span className="rounded bg-[#DDF5EA] px-2 py-0.5 font-bold text-[#126B57]">
                      {Math.round(log.confidence * 100)}%
                    </span>
                  </td>
                  <td className="py-3 px-4 text-[#60758A]">{log.spareParts.join(", ")}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
        <Pagination state={logPage} unit="lượt chẩn đoán" />
      </div>
    </div>
  );
}
