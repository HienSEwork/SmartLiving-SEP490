import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import type { MaintenanceCategory, MaintenancePriority, MaintenanceRequestItem, MaintenanceStatus } from "../../domain/entities/maintenance";
import { fetchMaintenanceRequests } from "../../data/datasources/maintenanceApi";

export function MaintenanceManagementPage() {
  const [requests, setRequests] = useState<MaintenanceRequestItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [statusFilter, setStatusFilter] = useState<"ALL" | MaintenanceStatus>("ALL");
  const [searchQuery, setSearchQuery] = useState("");

  // Modals
  const [isCreateModalOpen, setIsCreateModalOpen] = useState(false);
  const [assignTarget, setAssignTarget] = useState<MaintenanceRequestItem | null>(null);
  const [selectedTech, setSelectedTech] = useState("Trần Văn Bình (Điện Lạnh)");
  const [selectedTime, setSelectedTime] = useState("Hôm nay - 15:00");

  // Create form state
  const [newRoom, setNewRoom] = useState("103");
  const [newName, setNewName] = useState("Hoàng Tuấn Anh");
  const [newPhone, setNewPhone] = useState("0905123999");
  const [newCategory, setNewCategory] = useState<MaintenanceCategory>("HVAC");
  const [newPriority, setNewPriority] = useState<MaintenancePriority>("HIGH");
  const [newTitle, setNewTitle] = useState("");
  const [newDesc, setNewDesc] = useState("");

  useEffect(() => {
    fetchMaintenanceRequests().then((data) => {
      setRequests(data);
      setLoading(false);
    });
  }, []);

  const totalReq = requests.length;
  const emergencyReq = requests.filter((r) => r.priority === "EMERGENCY" || r.priority === "HIGH").length;
  const inProgressReq = requests.filter((r) => r.status === "IN_PROGRESS" || r.status === "ASSIGNED").length;
  const completedReq = requests.filter((r) => r.status === "COMPLETED").length;

  const filteredRequests = requests.filter((r) => {
    const matchesSearch =
      r.requestNo.toLowerCase().includes(searchQuery.toLowerCase()) ||
      r.roomCode.toLowerCase().includes(searchQuery.toLowerCase()) ||
      r.residentName.toLowerCase().includes(searchQuery.toLowerCase()) ||
      r.title.toLowerCase().includes(searchQuery.toLowerCase());

    const matchesStatus = statusFilter === "ALL" || r.status === statusFilter;
    return matchesSearch && matchesStatus;
  });

  const handleAssign = () => {
    if (!assignTarget) return;
    const updated = requests.map((r) => {
      if (r.id === assignTarget.id) {
        return {
          ...r,
          status: "ASSIGNED" as MaintenanceStatus,
          assignedTechnicianName: selectedTech,
          scheduledTime: selectedTime,
        };
      }
      return r;
    });
    setRequests(updated);
    setAssignTarget(null);
  };

  const handleMarkComplete = (id: string) => {
    const updated = requests.map((r) => {
      if (r.id === id) {
        return {
          ...r,
          status: "COMPLETED" as MaintenanceStatus,
          completedAt: new Date().toISOString().replace("T", " ").slice(0, 19),
        };
      }
      return r;
    });
    setRequests(updated);
  };

  const handleCreateRequest = (e: React.FormEvent) => {
    e.preventDefault();
    if (!newTitle) return;

    const newReq: MaintenanceRequestItem = {
      id: `req-${Date.now()}`,
      requestNo: `MR-202610-${Math.floor(100 + Math.random() * 900)}`,
      roomId: `r-${newRoom}`,
      roomCode: newRoom,
      miniHouseName: "SmartLiving Oasis Da Nang",
      residentName: newName,
      residentPhone: newPhone,
      category: newCategory,
      title: newTitle,
      description: newDesc || "Yêu cầu kiểm tra sự cố từ cư dân.",
      priority: newPriority,
      status: "SUBMITTED",
      createdAt: new Date().toISOString().replace("T", " ").slice(0, 19),
      aiDiagnosis: {
        faultLabel: `Phân tích AI cho ${newCategory}: Yêu cầu đã được phân loại tự động`,
        confidence: 0.95,
        suggestedFix: "Kiểm tra hiện trường và mang theo linh kiện dự phòng theo danh mục.",
      },
    };

    setRequests([newReq, ...requests]);
    setIsCreateModalOpen(false);
    setNewTitle("");
    setNewDesc("");
  };

  return (
    <div className="space-y-6">
      {/* Top Banner */}
      <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div>
          <div className="flex items-center gap-2 text-xs font-semibold uppercase tracking-wider text-[#18B878]">
            <span>Vận hành & Kỹ thuật</span>
            <span>•</span>
            <span className="rounded bg-[#DDF5EA] px-2 py-0.5 text-[#126B57]">FE-10 … FE-13</span>
          </div>
          <h1 className="mt-1 text-2xl font-bold tracking-tight text-[#102A43] sm:text-3xl">
            Tiếp nhận & Điều phối Bảo trì
          </h1>
          <p className="mt-1 text-sm text-[#60758A]">
            Quản lý phiếu báo hỏng hóc, tích hợp AI chẩn đoán nguyên nhân và điều phối kỹ thuật viên xử lý theo cam kết SLA.
          </p>
        </div>

        <div className="flex items-center gap-3">
          <Link
            to="/ai"
            className="inline-flex items-center gap-2 rounded-xl border border-[#D5E5DD] bg-white px-4 py-2.5 text-xs font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
          >
            <svg className="h-4 w-4 text-[#126B57]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 10V3L4 14h7v7l9-11h-7z" />
            </svg>
            Trung tâm AI Chẩn đoán (FE-21)
          </Link>
          <button
            type="button"
            onClick={() => setIsCreateModalOpen(true)}
            className="inline-flex items-center gap-2 rounded-xl bg-[#18B878] px-4 py-2.5 text-xs font-bold text-white shadow-sm transition-all hover:bg-[#15a26a]"
          >
            <svg className="h-4 w-4" fill="none" viewBox="0 0 24 24" stroke="currentColor">
              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 4v16m8-8H4" />
            </svg>
            Tạo Phiếu Yêu cầu Mới
          </button>
        </div>
      </div>

      {/* KPI Cards */}
      <div className="grid grid-cols-1 gap-4 sm:grid-cols-2 lg:grid-cols-4">
        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tổng phiếu báo hỏng</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-[#DDF5EA] text-[#126B57]">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M10.325 4.317c.426-1.756 2.924-1.756 3.35 0a1.724 1.724 0 002.573 1.066c1.543-.94 3.31.826 2.37 2.37a1.724 1.724 0 001.065 2.572c1.756.426 1.756 2.924 0 3.35a1.724 1.724 0 00-1.066 2.573c.94 1.543-.826 3.31-2.37 2.37a1.724 1.724 0 00-2.572 1.065c-.426 1.756-2.924 1.756-3.35 0a1.724 1.724 0 00-2.573-1.066c-1.543.94-3.31-.826-2.37-2.37a1.724 1.724 0 00-1.065-2.572c-1.756-.426-1.756-2.924 0-3.35a1.724 1.724 0 001.066-2.573c-.94-1.543.826-3.31 2.37-2.37.996.608 2.296.07 2.572-1.065z" />
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M15 12a3 3 0 11-6 0 3 3 0 016 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-[#102A43]">{totalReq}</div>
          <div className="mt-1 text-xs text-[#60758A]">Ghi nhận từ app cư dân & kiểm tra phòng</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Ưu tiên Khẩn cấp (High)</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-rose-50 text-rose-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 9v2m0 4h.01m-6.938 4h13.856c1.54 0 2.502-1.667 1.732-3L13.732 4c-.77-1.333-2.694-1.333-3.464 0L3.34 16c-.77 1.333.192 3 1.732 3z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-rose-700">{emergencyReq}</div>
          <div className="mt-1 text-xs text-[#60758A]">SLA phản hồi ≤ 2 giờ</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Đang sửa chữa</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-amber-50 text-amber-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M12 8v4l3 3m6-3a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-amber-700">{inProgressReq}</div>
          <div className="mt-1 text-xs text-[#60758A]">Kỹ thuật viên đang có mặt tại phòng</div>
        </div>

        <div className="rounded-2xl border border-[#E1E9E6] bg-white p-5 shadow-sm">
          <div className="flex items-center justify-between">
            <span className="text-xs font-bold uppercase tracking-wider text-[#60758A]">Tỷ lệ hoàn thành đúng SLA</span>
            <div className="flex h-9 w-9 items-center justify-center rounded-xl bg-emerald-50 text-emerald-600">
              <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M9 12l2 2 4-4m6 2a9 9 0 11-18 0 9 9 0 0118 0z" />
              </svg>
            </div>
          </div>
          <div className="mt-3 text-3xl font-extrabold text-emerald-700">96.8%</div>
          <div className="mt-1 text-xs text-[#60758A]">{completedReq} yêu cầu đã giải quyết xong</div>
        </div>
      </div>

      {/* Filter Tabs & Search */}
      <div className="flex flex-col gap-3 rounded-2xl border border-[#E1E9E6] bg-white p-4 shadow-sm sm:flex-row sm:items-center sm:justify-between">
        <div className="flex flex-wrap items-center gap-2">
          <button
            type="button"
            onClick={() => setStatusFilter("ALL")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "ALL"
                ? "bg-[#18B878] text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Tất cả ({requests.length})
          </button>
          <button
            type="button"
            onClick={() => setStatusFilter("SUBMITTED")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "SUBMITTED"
                ? "bg-blue-600 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Chờ phân công
          </button>
          <button
            type="button"
            onClick={() => setStatusFilter("ASSIGNED")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "ASSIGNED"
                ? "bg-amber-500 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Đã phân công
          </button>
          <button
            type="button"
            onClick={() => setStatusFilter("IN_PROGRESS")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "IN_PROGRESS"
                ? "bg-purple-600 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Đang sửa chữa
          </button>
          <button
            type="button"
            onClick={() => setStatusFilter("COMPLETED")}
            className={`rounded-xl px-4 py-2 text-xs font-bold transition-all ${
              statusFilter === "COMPLETED"
                ? "bg-emerald-600 text-white shadow-sm"
                : "border border-[#D5E5DD] bg-white text-[#60758A] hover:bg-[#F4F8F6]"
            }`}
          >
            Đã hoàn thành
          </button>
        </div>

        <div className="relative w-full sm:w-72">
          <input
            type="text"
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            placeholder="Tìm theo số phiếu, phòng, tiêu đề..."
            className="w-full rounded-xl border border-[#D5E5DD] py-2 pl-9 pr-3 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
          />
          <svg className="absolute left-3 top-2.5 h-4 w-4 text-[#8C9BA8]" fill="none" viewBox="0 0 24 24" stroke="currentColor">
            <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M21 21l-6-6m2-5a7 7 0 11-14 0 7 7 0 0114 0z" />
          </svg>
        </div>
      </div>

      {/* Requests Table */}
      <div className="overflow-hidden rounded-2xl border border-[#E1E9E6] bg-white shadow-sm">
        {loading ? (
          <div className="p-8 text-center text-sm text-[#60758A]">Đang tải danh sách bảo trì...</div>
        ) : filteredRequests.length === 0 ? (
          <div className="p-12 text-center">
            <p className="text-sm font-semibold text-[#102A43]">Không có yêu cầu bảo trì nào</p>
          </div>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-left border-collapse text-xs">
              <thead>
                <tr className="border-b border-[#E1E9E6] bg-[#F8FAF9] text-[11px] font-bold uppercase tracking-wider text-[#60758A]">
                  <th className="py-3.5 px-4">Mã số & Vị trí</th>
                  <th className="py-3.5 px-4">Nội dung sự cố</th>
                  <th className="py-3.5 px-4">AI Chẩn đoán sơ bộ</th>
                  <th className="py-3.5 px-4">Mức ưu tiên</th>
                  <th className="py-3.5 px-4">Kỹ thuật viên phụ trách</th>
                  <th className="py-3.5 px-4">Trạng thái</th>
                  <th className="py-3.5 px-4 text-right">Thao tác</th>
                </tr>
              </thead>
              <tbody className="divide-y divide-[#E1E9E6]">
                {filteredRequests.map((r) => (
                  <tr key={r.id} className="transition-colors hover:bg-[#F4F8F6]/60">
                    <td className="py-3 px-4">
                      <div className="font-mono font-bold text-[#102A43]">{r.requestNo}</div>
                      <div className="font-semibold text-[#126B57]">Phòng {r.roomCode}</div>
                      <div className="text-[10px] text-[#60758A]">{r.residentName}</div>
                    </td>

                    <td className="py-3 px-4 max-w-xs">
                      <div className="font-bold text-[#102A43]">{r.title}</div>
                      <p className="text-[11px] text-[#60758A] line-clamp-2 mt-0.5">{r.description}</p>
                    </td>

                    <td className="py-3 px-4 max-w-xs">
                      {r.aiDiagnosis ? (
                        <div className="rounded-xl border border-emerald-100 bg-[#EEF7F2] p-2 text-[11px]">
                          <div className="flex items-center gap-1 font-bold text-[#126B57]">
                            <svg className="h-3.5 w-3.5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                              <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M13 10V3L4 14h7v7l9-11h-7z" />
                            </svg>
                            <span>{r.aiDiagnosis.faultLabel}</span>
                          </div>
                          <div className="text-[10px] text-[#60758A] mt-0.5">
                            Độ tin cậy: <b>{Math.round(r.aiDiagnosis.confidence * 100)}%</b>
                          </div>
                        </div>
                      ) : (
                        <span className="text-[#8C9BA8]">Chưa chạy chẩn đoán</span>
                      )}
                    </td>

                    <td className="py-3 px-4">
                      {r.priority === "HIGH" || r.priority === "EMERGENCY" ? (
                        <span className="inline-flex rounded-md bg-rose-100 px-2 py-0.5 text-[11px] font-bold text-rose-800">
                          Khẩn cấp
                        </span>
                      ) : r.priority === "MEDIUM" ? (
                        <span className="inline-flex rounded-md bg-amber-100 px-2 py-0.5 text-[11px] font-bold text-amber-800">
                          Trung bình
                        </span>
                      ) : (
                        <span className="inline-flex rounded-md bg-slate-100 px-2 py-0.5 text-[11px] font-semibold text-slate-700">
                          Bình thường
                        </span>
                      )}
                    </td>

                    <td className="py-3 px-4">
                      {r.assignedTechnicianName ? (
                        <div>
                          <div className="font-semibold text-[#102A43]">{r.assignedTechnicianName}</div>
                          {r.scheduledTime && (
                            <div className="text-[10px] text-[#126B57]">Lịch hẹn: {r.scheduledTime}</div>
                          )}
                        </div>
                      ) : (
                        <span className="text-[#8C9BA8] italic">Chưa phân công</span>
                      )}
                    </td>

                    <td className="py-3 px-4">
                      {r.status === "COMPLETED" ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-emerald-50 px-2.5 py-1 text-[11px] font-semibold text-emerald-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-emerald-500"></span>
                          Đã hoàn thành
                        </span>
                      ) : r.status === "IN_PROGRESS" ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-purple-50 px-2.5 py-1 text-[11px] font-semibold text-purple-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-purple-500"></span>
                          Đang sửa
                        </span>
                      ) : r.status === "ASSIGNED" ? (
                        <span className="inline-flex items-center gap-1 rounded-full bg-amber-50 px-2.5 py-1 text-[11px] font-semibold text-amber-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-amber-500"></span>
                          Đã phân công
                        </span>
                      ) : (
                        <span className="inline-flex items-center gap-1 rounded-full bg-blue-50 px-2.5 py-1 text-[11px] font-semibold text-blue-700">
                          <span className="h-1.5 w-1.5 rounded-full bg-blue-500"></span>
                          Mới tiếp nhận
                        </span>
                      )}
                    </td>

                    <td className="py-3 px-4 text-right">
                      <div className="inline-flex items-center gap-1.5">
                        {r.status !== "COMPLETED" && (
                          <button
                            type="button"
                            onClick={() => setAssignTarget(r)}
                            className="rounded-lg border border-[#D5E5DD] bg-white px-2.5 py-1.5 text-[11px] font-bold text-[#102A43] transition-all hover:bg-[#F4F8F6]"
                          >
                            Phân công
                          </button>
                        )}
                        {r.status !== "COMPLETED" && (
                          <button
                            type="button"
                            onClick={() => handleMarkComplete(r.id)}
                            className="rounded-lg bg-[#18B878] px-2.5 py-1.5 text-[11px] font-bold text-white transition-all hover:bg-[#15a26a]"
                          >
                            Hoàn tất
                          </button>
                        )}
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>

      {/* Assign Modal */}
      {assignTarget && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in">
            <h3 className="text-lg font-bold text-[#102A43]">Điều phối Kỹ thuật viên</h3>
            <p className="mt-1 text-xs text-[#60758A]">
              Phiếu {assignTarget.requestNo} • Phòng {assignTarget.roomCode} ({assignTarget.title})
            </p>

            <div className="mt-4 space-y-3 text-xs">
              <div>
                <label className="text-xs font-bold text-[#102A43]">Chọn Kỹ thuật viên tiếp nhận *</label>
                <select
                  value={selectedTech}
                  onChange={(e) => setSelectedTech(e.target.value)}
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                >
                  <option value="Trần Văn Bình (Điện Lạnh)">Trần Văn Bình (Chuyên gia Điều hòa & Lạnh - ⭐ 4.9)</option>
                  <option value="Nguyễn Hữu Dũng (Cơ Điện & Nước)">Nguyễn Hữu Dũng (Cơ điện & Nước - ⭐ 4.8)</option>
                  <option value="Phạm Quốc Huy (Smart Lock & An Ninh)">Phạm Quốc Huy (Smart Lock & Vân tay - ⭐ 5.0)</option>
                </select>
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Thời gian hẹn có mặt</label>
                <input
                  type="text"
                  value={selectedTime}
                  onChange={(e) => setSelectedTime(e.target.value)}
                  placeholder="VD: Hôm nay - 15:30"
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              {assignTarget.aiDiagnosis && (
                <div className="rounded-2xl border border-emerald-200 bg-[#EEF7F2] p-3 text-[11px]">
                  <span className="font-bold text-[#126B57]">Gợi ý xử lý từ AI: </span>
                  <span className="text-[#60758A]">{assignTarget.aiDiagnosis.suggestedFix}</span>
                </div>
              )}
            </div>

            <div className="mt-5 flex justify-end gap-3">
              <button
                type="button"
                onClick={() => setAssignTarget(null)}
                className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
              >
                Hủy
              </button>
              <button
                type="button"
                onClick={handleAssign}
                className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
              >
                Giao việc ngay
              </button>
            </div>
          </div>
        </div>
      )}

      {/* Create Request Modal */}
      {isCreateModalOpen && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/40 p-4 backdrop-blur-sm">
          <div className="w-full max-w-lg rounded-3xl border border-[#E1E9E6] bg-white p-6 shadow-2xl animate-fade-in max-h-[90vh] overflow-y-auto">
            <div className="flex items-start justify-between border-b border-[#E1E9E6] pb-4">
              <div>
                <h3 className="text-lg font-bold text-[#102A43]">Tạo Phiếu Báo Hỏng Hóc</h3>
                <p className="text-xs text-[#60758A]">Ghi nhận sự cố kỹ thuật và kích hoạt phân loại AI</p>
              </div>
              <button
                type="button"
                onClick={() => setIsCreateModalOpen(false)}
                className="rounded-full p-1.5 text-[#60758A] hover:bg-[#F4F8F6]"
              >
                <svg className="h-5 w-5" fill="none" viewBox="0 0 24 24" stroke="currentColor">
                  <path strokeLinecap="round" strokeLinejoin="round" strokeWidth={2} d="M6 18L18 6M6 6l12 12" />
                </svg>
              </button>
            </div>

            <form onSubmit={handleCreateRequest} className="mt-4 space-y-4">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Số phòng *</label>
                  <select
                    value={newRoom}
                    onChange={(e) => setNewRoom(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  >
                    <option value="101">Phòng 101</option>
                    <option value="102">Phòng 102</option>
                    <option value="103">Phòng 103</option>
                    <option value="201">Phòng 201</option>
                    <option value="204">Phòng 204</option>
                    <option value="301">Phòng 301</option>
                  </select>
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Tên cư dân báo</label>
                  <input
                    type="text"
                    value={newName}
                    onChange={(e) => setNewName(e.target.value)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  />
                </div>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Danh mục thiết bị</label>
                  <select
                    value={newCategory}
                    onChange={(e) => setNewCategory(e.target.value as any)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  >
                    <option value="HVAC">Điều hòa không khí / HVAC</option>
                    <option value="PLUMBING">Hệ thống cấp thoát nước</option>
                    <option value="ELECTRICAL">Hệ thống điện & Chiếu sáng</option>
                    <option value="SMART_LOCK">Khóa thông minh & Thẻ từ</option>
                    <option value="FURNITURE">Nội thất & Cửa gỗ</option>
                  </select>
                </div>
                <div>
                  <label className="text-xs font-bold text-[#102A43]">Mức ưu tiên</label>
                  <select
                    value={newPriority}
                    onChange={(e) => setNewPriority(e.target.value as any)}
                    className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                  >
                    <option value="HIGH">Khẩn cấp (SLA ≤ 2h)</option>
                    <option value="MEDIUM">Trung bình (SLA ≤ 12h)</option>
                    <option value="LOW">Bình thường (SLA ≤ 24h)</option>
                  </select>
                </div>
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Tiêu đề sự cố *</label>
                <input
                  type="text"
                  required
                  value={newTitle}
                  onChange={(e) => setNewTitle(e.target.value)}
                  placeholder="VD: Quạt trần kêu to hoặc rò rỉ nước lavabo"
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div>
                <label className="text-xs font-bold text-[#102A43]">Mô tả chi tiết triệu chứng</label>
                <textarea
                  rows={3}
                  value={newDesc}
                  onChange={(e) => setNewDesc(e.target.value)}
                  placeholder="Mô tả cụ thể biểu hiện bất thường, tiếng kêu, hoặc hiện tượng..."
                  className="mt-1 w-full rounded-xl border border-[#D5E5DD] p-2.5 text-xs text-[#102A43] focus:border-[#18B878] focus:outline-none"
                />
              </div>

              <div className="flex justify-end gap-3 pt-3 border-t border-[#E1E9E6]">
                <button
                  type="button"
                  onClick={() => setIsCreateModalOpen(false)}
                  className="rounded-xl border border-[#D5E5DD] px-4 py-2 text-xs font-bold text-[#102A43] hover:bg-[#F4F8F6]"
                >
                  Hủy
                </button>
                <button
                  type="submit"
                  className="rounded-xl bg-[#18B878] px-5 py-2 text-xs font-bold text-white hover:bg-[#15a26a]"
                >
                  Gửi Yêu Cầu & Chạy AI
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
